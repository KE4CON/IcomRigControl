using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace IcomRigControl.CivEngine;

/// <summary>A BPSK signal found in the audio: its tone, how steady it is (0 to 1), and its level.</summary>
public readonly record struct PskFound(double FrequencyHz, double Quality, double LevelDb);

/// <summary>
/// Finds every BPSK signal of one speed in the audio at once. Eight times a symbol it takes a Fourier
/// transform of the last 8 symbols, weighted with PskDecoder's own receive filter, which gives that
/// filter's output at every tone in one go. At each tone it then makes the decoder's own test: does the
/// phase step from one symbol to the next, with the data taken out by squaring, stay the same? Noise, voice
/// and other modes fail it. What is left of the step tells how far off the tone is.
/// </summary>
public sealed class PskBandFinder
{
    private const int Slots = 8;               // looks per symbol
    private const int WindowSymbols = 8;       // the length of the receive filter
    private const double Share = 1.0 / 64;     // smoothing over symbols
    // Measured on plain noise, not from a specification: see FINDINGS.md, 2026-12-29.
    public const double Threshold = 0.57;
    // A PSK signal is steady in the middle of each symbol and not in between. A plain carrier is steady all
    // the time, and so are the two tones, half a symbol rate to each side, that an idling PSK signal makes.
    private const double Swing = 0.2;
    // The edges of a signal pass the test too, one symbol rate to each side and weaker. A strong signal
    // also leaves much weaker copies a little further out, and very weak ones anywhere.
    private const double EdgeSymbolRates = 1.6, CopySymbolRates = 2.5, CopyDb = 18, FarCopyDb = 36;

    private readonly double _baud, _binHz, _samplesPerLook;
    private readonly int _firstBin, _bins, _length;
    private readonly double[] _window, _re, _im, _cos, _sin;
    private readonly Fft _fft;
    private readonly float[] _ring;
    private long _taken;
    private long _look;
    private readonly Complex[][] _previous = new Complex[Slots][];
    private readonly long[] _previousAt = new long[Slots];
    private readonly Complex[][] _steady = new Complex[Slots][];
    private readonly double[] _power;

    public PskBandFinder(double baud, double sampleRate, double lowHz, double highHz)
    {
        _baud = baud;
        double perSymbol = sampleRate / baud;
        _window = PskDecoder.MakeFilter(perSymbol);
        _length = (int)BitOperations.RoundUpToPowerOf2((uint)_window.Length);
        _binHz = sampleRate / _length;
        _samplesPerLook = perSymbol / Slots;
        _firstBin = (int)Math.Ceiling(lowHz / _binHz);
        _bins = (int)Math.Floor(highHz / _binHz) - _firstBin + 1;
        _fft = new Fft(_length);
        _re = new double[_length];
        _im = new double[_length];
        _cos = new double[_length];
        _sin = new double[_length];
        for (int i = 0; i < _length; i++) (_sin[i], _cos[i]) = Math.SinCos(2 * Math.PI * i / _length);
        _ring = new float[_window.Length];
        _power = new double[_bins];
        for (int s = 0; s < Slots; s++)
        {
            _previous[s] = new Complex[_bins];
            _steady[s] = new Complex[_bins];
        }
    }


    public void Feed(ReadOnlySpan<float> samples)
    {
        foreach (float s in samples)
        {
            _ring[_taken++ % _ring.Length] = s;
            if (_taken < _ring.Length || _taken < (long)((_look + 1) * _samplesPerLook)) continue;
            _look = (long)(_taken / _samplesPerLook);
            Look();
        }
    }

    private void Look()
    {
        int slot = (int)(_look % Slots), n = _ring.Length;
        int start = (int)(_taken % n);
        for (int i = 0; i < n; i++)
        {
            int j = start + i;
            _re[i] = _ring[j >= n ? j - n : j] * _window[i];
        }
        Array.Clear(_re, n, _length - n);
        Array.Clear(_im);
        _fft.Transform(_re, _im);

        // The window has moved on by a whole number of samples; take out the tone's own turning.
        int moved = (int)((_taken - _previousAt[slot]) % _length);
        bool first = _previousAt[slot] == 0;
        _previousAt[slot] = _taken;
        var before = _previous[slot];
        var steady = _steady[slot];
        for (int b = 0; b < _bins; b++)
        {
            int k = _firstBin + b;
            double x = _re[k], y = _im[k], px = before[b].Real, py = before[b].Imaginary;
            before[b] = new Complex(x, y);
            if (first) continue;
            double tx = x * px + y * py, ty = y * px - x * py;
            int turn = (int)((long)k * moved % _length);
            double c = _cos[turn], s = _sin[turn];
            (tx, ty) = (tx * c + ty * s, ty * c - tx * s);
            double size = tx * tx + ty * ty;
            _power[b] += (x * x + y * y - _power[b]) * (Share / Slots);
            if (size <= 0) continue;
            steady[b] += (new Complex((tx * tx - ty * ty) / size, 2 * tx * ty / size) - steady[b]) * Share;
        }
    }

    /// The signals there are now, strongest first.
    public List<PskFound> Find()
    {
        var all = new List<PskFound>();
        for (int b = 0; b < _bins; b++)
        {
            Complex best = Complex.Zero;
            double least = 1;
            for (int s = 0; s < Slots; s++)
            {
                double size = _steady[s][b].Magnitude;
                if (size > best.Magnitude) best = _steady[s][b];
                least = Math.Min(least, size);
            }
            if (best.Magnitude < Threshold || best.Magnitude - least < Swing) continue;
            double offset = best.Phase / 2 / (2 * Math.PI) * _baud;
            if (Math.Abs(offset) > _binHz) continue; // another tone lies nearer the middle of the signal
            all.Add(new PskFound((_firstBin + b) * _binHz + offset, best.Magnitude, 10 * Math.Log10(_power[b] + 1e-30)));
        }

        var kept = new List<PskFound>();
        foreach (var f in all.OrderByDescending(f => f.LevelDb))
        {
            if (!kept.Any(k => IsCopy(f.FrequencyHz, f.LevelDb, k))) kept.Add(f);
        }
        return kept;
    }

    /// True when what is heard at this tone is only the edge or a copy of the stronger signal beside it.
    public bool IsCopy(double frequencyHz, PskFound stronger) => IsCopy(frequencyHz, LevelAt(frequencyHz), stronger);

    private bool IsCopy(double frequencyHz, double levelDb, PskFound stronger)
    {
        double apart = Math.Abs(stronger.FrequencyHz - frequencyHz), weaker = stronger.LevelDb - levelDb;
        return apart < EdgeSymbolRates * _baud && weaker > 0 || weaker > (apart < CopySymbolRates * _baud ? CopyDb : FarCopyDb);
    }

    private double LevelAt(double hz) =>
        10 * Math.Log10(_power[Math.Clamp((int)Math.Round(hz / _binHz) - _firstBin, 0, _bins - 1)] + 1e-30);
}
