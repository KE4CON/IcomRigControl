using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;

namespace IcomRigControl.CivEngine;

/// <summary>
/// First stage of SSTV receive: moves the picture band down so its middle (1900 Hz, plus any
/// tuning error) sits at zero, filters away everything outside it, and keeps every second or
/// fourth sample. Filtering before measuring frequency matters: a frequency measurement made on
/// unfiltered audio is pulled off by noise the picture never uses.
/// </summary>
public sealed class SstvBaseband
{
    /// <summary>Middle of the picture band: halfway between black (1500 Hz) and white (2300 Hz).</summary>
    public const double CenterHz = 1900.0;

    private const double CutoffHz = 1000.0;     // reaches down past the 1200 Hz sync and 1100 Hz VIS tones
    private const double FilterSec = 0.0022;    // about 1.5 kHz from pass to stop with this window

    private readonly int _step;
    private readonly float[] _taps;
    private readonly List<float> _re = new();
    private readonly List<float> _im = new();
    private readonly List<float> _waitingRe = new(), _waitingIm = new();   // shifted samples not yet filtered
    private double _phase;
    private readonly double _phaseStep;

    /// <summary>Samples per second of the output.</summary>
    public double Rate { get; }
    public int Count => _re.Count;
    public float Re(int i) => _re[i];
    public float Im(int i) => _im[i];

    /// <param name="sampleRate">Rate of the audio that will be added.</param>
    /// <param name="offsetHz">How far the received signal is above where it should be.</param>
    /// <param name="minRate">Lowest acceptable output rate; samples are dropped while staying above it.</param>
    public SstvBaseband(int sampleRate, double offsetHz, double minRate)
    {
        if (sampleRate <= 0) throw new ArgumentOutOfRangeException(nameof(sampleRate));
        _step = Math.Max(1, (int)(sampleRate / minRate));
        Rate = sampleRate / (double)_step;
        _phaseStep = -2.0 * Math.PI * (CenterHz + offsetHz) / sampleRate;

        int half = Math.Max(1, (int)Math.Round(FilterSec * sampleRate / 2));
        _taps = new float[2 * half + 1];
        double sum = 0;
        var taps = new double[_taps.Length];
        for (int i = 0; i < taps.Length; i++)
        {
            double t = (i - half) / (double)sampleRate;
            double sinc = t == 0 ? 2 * CutoffHz : Math.Sin(2 * Math.PI * CutoffHz * t) / (Math.PI * t);
            double hamming = 0.54 + 0.46 * Math.Cos(Math.PI * (i - half) / (half + 1.0));
            taps[i] = sinc * hamming;
            sum += taps[i];
        }
        for (int i = 0; i < taps.Length; i++) _taps[i] = (float)(taps[i] / sum);

        // Half a filter of silence in front, so output sample i belongs to input sample i * step.
        for (int i = 0; i < half; i++) { _waitingRe.Add(0); _waitingIm.Add(0); }
    }

    public void Add(ReadOnlySpan<float> samples)
    {
        foreach (float s in samples)
        {
            var (sin, cos) = Math.SinCos(_phase);
            _waitingRe.Add((float)(s * cos));
            _waitingIm.Add((float)(s * sin));
            _phase += _phaseStep;
            if (_phase < -Math.PI) _phase += 2 * Math.PI;
        }

        ReadOnlySpan<float> allRe = CollectionsMarshal.AsSpan(_waitingRe), allIm = CollectionsMarshal.AsSpan(_waitingIm);
        int at = 0;
        for (; at + _taps.Length <= allRe.Length; at += _step)
        {
            _re.Add(Filtered(allRe.Slice(at, _taps.Length)));
            _im.Add(Filtered(allIm.Slice(at, _taps.Length)));
        }
        _waitingRe.RemoveRange(0, at);
        _waitingIm.RemoveRange(0, at);
    }

    private float Filtered(ReadOnlySpan<float> window)
    {
        ReadOnlySpan<float> taps = _taps;
        var sums = Vector<float>.Zero;
        int i = 0;
        for (; i + Vector<float>.Count <= taps.Length; i += Vector<float>.Count)
            sums += new Vector<float>(taps[i..]) * new Vector<float>(window[i..]);
        float sum = Vector.Sum(sums);
        for (; i < taps.Length; i++) sum += taps[i] * window[i];
        return sum;
    }

    /// <summary>
    /// How much of the signal in [start, start + count) is a steady tone at <paramref name="hz"/>:
    /// 1 for a clean tone there, near 0 for noise or a different tone.
    /// </summary>
    public double ToneShare(int start, int count, double hz)
    {
        int a = Math.Max(0, start), b = Math.Min(Count, start + count);
        if (b <= a) return 0;
        double step = -2.0 * Math.PI * (hz - CenterHz) / Rate;
        var (sin, cos) = Math.SinCos(step);
        double pr = 1, pi = 0, sr = 0, si = 0, energy = 0;
        for (int n = a; n < b; n++)
        {
            double re = _re[n], im = _im[n];
            sr += re * pr - im * pi;
            si += re * pi + im * pr;
            energy += re * re + im * im;
            (pr, pi) = (pr * cos - pi * sin, pr * sin + pi * cos);
        }
        return energy <= 1e-12 ? 0 : (sr * sr + si * si) / ((b - a) * energy);
    }
}
