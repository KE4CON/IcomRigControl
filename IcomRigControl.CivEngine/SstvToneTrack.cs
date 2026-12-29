using System;
using System.Collections.Generic;

namespace IcomRigControl.CivEngine;

/// <summary>
/// The strongest tone in the picture band at every moment of a stretch of signal, for reading a
/// picture through noise. Each reading looks at a window longer than a pixel and picks the peak of
/// its spectrum; the longer the window, the more noise it sees through and the softer the picture.
/// </summary>
internal sealed class SstvToneTrack
{
    private const double HalfBandHz = 400;           // 1500 to 2300 Hz
    private const double ReadingSec = 0.000136;      // about the length of the shortest pixel
    private const double RateNeeded = 5400;          // the filtered band is about 1.7 kHz wide each way

    private readonly double _first, _step;           // in signal samples
    private readonly float[] _hz;

    public SstvToneTrack(SstvBaseband signal, double windowSec, double fromSec, double toSec)
    {
        var filters = Filters.For(signal.Rate, windowSec);
        _step = ReadingSec * signal.Rate;
        _first = fromSec * signal.Rate;
        _hz = new float[Math.Max(1, (int)Math.Ceiling((toSec - fromSec) / ReadingSec))];
        var power = new double[filters.Tones];
        for (int i = 0; i < _hz.Length; i++) _hz[i] = (float)filters.PeakHz(signal, _first + i * _step, power);
    }

    /// <summary>Tone (Hz from the middle of the picture band) at a moment given in signal samples.</summary>
    public double HzAt(double sample)
    {
        double at = Math.Clamp((sample - _first) / _step, 0, _hz.Length - 1);
        int i = Math.Min((int)at, _hz.Length - 2);
        if (i < 0) return _hz[0];
        double part = at - i;
        return _hz[i] * (1 - part) + _hz[i + 1] * part;
    }

    /// <summary>One windowed tone detector every half resolution step across the band.</summary>
    private sealed class Filters
    {
        [ThreadStatic] private static Dictionary<(double, double), Filters>? _made;

        private readonly int _skip, _length;
        private readonly double _spacing;
        private readonly float[][] _cos, _sin;

        public int Tones => _cos.Length;

        public static Filters For(double rate, double windowSec)
        {
            _made ??= new();
            if (!_made.TryGetValue((rate, windowSec), out var filters))
                _made[(rate, windowSec)] = filters = new Filters(rate, windowSec);
            return filters;
        }

        private Filters(double rate, double windowSec)
        {
            _skip = Math.Max(1, (int)(rate / Math.Max(RateNeeded, 24 / windowSec)));
            _length = Math.Max(4, (int)Math.Round(windowSec * rate / _skip));
            int half = (int)Math.Ceiling(HalfBandHz * 2 * windowSec);
            _spacing = HalfBandHz / half;
            _cos = new float[2 * half + 3][];        // one extra on each side to judge a peak at the edge
            _sin = new float[2 * half + 3][];
            for (int t = 0; t < _cos.Length; t++)
            {
                _cos[t] = new float[_length];
                _sin[t] = new float[_length];
                double turn = -2 * Math.PI * (t - half - 1) * _spacing * _skip / rate;
                for (int i = 0; i < _length; i++)
                {
                    double hann = 0.5 * (1 - Math.Cos(2 * Math.PI * (i + 0.5) / _length));
                    _cos[t][i] = (float)(hann * Math.Cos(turn * i));
                    _sin[t][i] = (float)(hann * Math.Sin(turn * i));
                }
            }
        }

        public double PeakHz(SstvBaseband signal, double middle, double[] power)
        {
            int start = (int)Math.Round(middle - (_length - 1) * 0.5 * _skip);
            Span<float> re = stackalloc float[_length], im = stackalloc float[_length];
            for (int i = 0; i < _length; i++)
            {
                int n = start + i * _skip;
                if (n < 0 || n >= signal.Count) { re[i] = im[i] = 0; continue; }
                re[i] = signal.Re(n);
                im[i] = signal.Im(n);
            }

            int best = 1;
            for (int t = 0; t < power.Length; t++)
            {
                float[] cos = _cos[t], sin = _sin[t];
                float sr = 0, si = 0;
                for (int i = 0; i < cos.Length; i++)
                {
                    sr += re[i] * cos[i] - im[i] * sin[i];
                    si += re[i] * sin[i] + im[i] * cos[i];
                }
                power[t] = sr * sr + si * si + 1e-20;
                if (t > 0 && t < power.Length - 1 && power[t] > power[best]) best = t;
            }

            // The peak lies between detectors; three points on a bell curve place it.
            double low = Math.Log(power[best - 1]), top = Math.Log(power[best]), high = Math.Log(power[best + 1]);
            double curve = low - 2 * top + high;
            double shift = curve < 0 ? Math.Clamp(0.5 * (low - high) / curve, -1, 1) : 0;
            return Math.Clamp((best - (power.Length - 1) / 2 + shift) * _spacing, -HalfBandHz, HalfBandHz);
        }
    }
}
