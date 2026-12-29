using System;
using System.Collections.Generic;
using System.Numerics;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Reads the two-tone Hell kinds (FSK Hell and Hell 80): moves the middle of the two tones to zero, filters
/// to the width of the signal, and turns the speed at which the phase moves in each pixel into ink. The
/// lower tone is full ink (1), the upper one is none (0), and anything between is grey.
/// </summary>
internal sealed class HellShiftReader
{
    private readonly double _share, _step, _samplesPerPixel, _fullTurn;
    private readonly double[] _filter;
    private readonly Complex[] _line;
    private int _at, _filled;
    private double _phase, _left;
    private Complex _last, _turn;
    private double _inside, _all;

    public HellShiftReader(FeldHellProfile profile, int sampleRate)
    {
        _share = 2.0 / sampleRate; // averages over half a second
        _step = 2 * Math.PI * profile.CenterHz / sampleRate;
        _left = _samplesPerPixel = profile.SamplesPerPixel(sampleRate);
        _fullTurn = Math.PI * profile.Setting.ShiftHz / sampleRate; // half the shift, per sample

        // A letter is drawn with dots at least two pixels tall, so a smooth window two pixels long keeps
        // them apart and lets little noise in.
        _filter = new double[Math.Max(3, (int)Math.Round(2 * _samplesPerPixel))];
        double sum = 0;
        for (int i = 0; i < _filter.Length; i++) sum += _filter[i] = 0.5 - 0.5 * Math.Cos(2 * Math.PI * (i + 0.5) / _filter.Length);
        for (int i = 0; i < _filter.Length; i++) _filter[i] /= sum;
        _line = new Complex[_filter.Length];
    }

    /// Whether most of the sound is at the two tones: plain noise spreads over the whole passband.
    public bool SignalPresent => _filled >= _line.Length && _inside > 0.35 * _all;

    public IReadOnlyList<double> Feed(float[] audio)
    {
        var pixels = new List<double>();
        foreach (float sample in audio)
        {
            _phase = (_phase + _step) % (2 * Math.PI);
            _line[_at] = new Complex(sample * Math.Cos(_phase), -sample * Math.Sin(_phase));
            _at = (_at + 1) % _line.Length;
            if (_filled < _line.Length) _filled++;

            Complex value = Complex.Zero;
            for (int i = 0, j = _at; i < _filter.Length; i++)
            {
                value += _line[j] * _filter[i];
                if (++j == _line.Length) j = 0;
            }
            _turn += value * Complex.Conjugate(_last); // loud moments count for more
            _last = value;

            _inside += (2 * (value.Real * value.Real + value.Imaginary * value.Imaginary) - _inside) * _share;
            _all += (sample * (double)sample - _all) * _share;

            if (--_left > 0) continue;
            _left += _samplesPerPixel;
            double speed = _turn == Complex.Zero ? 1 : _turn.Phase / _fullTurn; // -1 = lower tone, +1 = upper
            pixels.Add(Math.Clamp(0.5 - 0.5 * speed, 0, 1));
            _turn = Complex.Zero;
        }
        return pixels;
    }
}
