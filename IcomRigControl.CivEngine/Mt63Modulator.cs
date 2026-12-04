using System;
using System.Collections.Generic;

namespace IcomRigControl.CivEngine;

/// <summary>
/// MT63 modulator: turns a sequence of per-symbol carrier-bit vectors (from
/// <see cref="Mt63Encoder"/>) into real audio. Each of the 64 carriers is a differential-BPSK
/// tone — encoder bit 1 = no phase change from the previous symbol, bit 0 = a 180-degree flip —
/// shaped in time by <see cref="Mt63Data.SymbolShape"/> (the Nyquist pulse), with consecutive
/// symbols overlap-added one symbol period apart. Even carriers and odd carriers are staggered
/// by half a symbol (offset-QAM / OQAM), exactly as Jałocha's design and fldigi do, which keeps
/// the composite envelope smooth and the spectrum inside the bandwidth.
///
/// This is a direct physical synthesis (carrier i at <see cref="Mt63Profile.CarrierHz"/>), not a
/// port of fldigi's FFT-comb implementation, but it produces the same on-air signal: 64 evenly
/// spaced DBPSK tones. A fixed per-carrier starting phase scramble (triangular, matching
/// fldigi's TxVect seeding) lowers the peak-to-average ratio. The modulator emits one leading
/// reference symbol (all carriers at their scramble phase, no data) so the first real symbol's
/// differential is defined. See CLAUDE.md MT63.
/// </summary>
public sealed class Mt63Modulator
{
    private readonly Mt63Profile _profile;
    private readonly int _sampleRate;
    private readonly double _symPeriod;   // samples between symbols (real audio rate)
    private readonly double _windowSpan;  // samples spanned by the symbol pulse
    private readonly double _amplitude;

    public Mt63Modulator(Mt63Profile profile, int sampleRate, double amplitude = 0.5)
    {
        _profile = profile;
        _sampleRate = sampleRate;
        _symPeriod = profile.SymbolPeriodSec * sampleRate;
        _windowSpan = profile.WindowSpanSec * sampleRate;
        _amplitude = amplitude;
    }

    /// Half-symbol stagger (samples) applied to odd carriers.
    public double StaggerSamples => _symPeriod / 2.0;

    /// Starting phase (radians) of carrier i: triangular scramble T_i = i(i+1)/2 mod 512,
    /// scaled to 2*pi (matches fldigi's TxVect seeding, which lowers peak-to-average ratio).
    private static double ScramblePhase(int i)
    {
        int t = (i * (i + 1) / 2) % Mt63Data.SymbolLen;
        return 2.0 * Math.PI * t / Mt63Data.SymbolLen;
    }

    /// Linear-interpolated symbol-pulse value at a sample offset within [0, windowSpan).
    private double Window(double offsetSamples)
    {
        if (offsetSamples < 0 || offsetSamples >= _windowSpan) return 0.0;
        double idx = offsetSamples / _windowSpan * (Mt63Data.SymbolLen - 1);
        int i0 = (int)idx;
        double frac = idx - i0;
        int i1 = i0 + 1;
        if (i1 >= Mt63Data.SymbolLen) return Mt63Data.SymbolShape[Mt63Data.SymbolLen - 1];
        return Mt63Data.SymbolShape[i0] * (1.0 - frac) + Mt63Data.SymbolShape[i1] * frac;
    }

    /// <summary>
    /// Modulates the given symbols (each an int[64] of 0/1 carrier bits from the encoder) into
    /// mono float audio. A leading reference symbol is prepended automatically.
    /// </summary>
    public float[] Modulate(IReadOnlyList<int[]> symbols)
    {
        int nData = symbols.Count;
        int nSym = nData + 1;                       // +1 leading reference symbol
        int dc = Mt63Data.DataCarriers;

        // Cumulative absolute phase per carrier (reference symbol = scramble phase, no flip).
        var phase = new double[dc];
        for (int i = 0; i < dc; i++) phase[i] = ScramblePhase(i);

        double halfSym = StaggerSamples;
        // Last window starts at (nSym-1)*symPeriod + stagger; add the pulse span + guard.
        int length = (int)Math.Ceiling((nSym - 1) * _symPeriod + halfSym + _windowSpan) + 2;
        var audio = new float[length];

        double twoPiOverFs = 2.0 * Math.PI / _sampleRate;

        for (int m = 0; m < nSym; m++)
        {
            // For data symbols (m>=1) advance each carrier's phase by the DBPSK flip first.
            if (m >= 1)
            {
                int[] bits = symbols[m - 1];
                for (int i = 0; i < dc; i++)
                    if (bits[i] == 0) phase[i] += Math.PI;   // bit 0 => 180-degree flip
            }

            for (int i = 0; i < dc; i++)
            {
                double ws = m * _symPeriod + ((i & 1) == 1 ? halfSym : 0.0);
                double fi = _profile.CarrierHz(i);
                double ph = phase[i];
                int t0 = (int)Math.Floor(ws);
                int t1 = (int)Math.Ceiling(ws + _windowSpan);
                if (t1 > length) t1 = length;
                for (int t = t0; t < t1; t++)
                {
                    if (t < 0) continue;
                    double w = Window(t - ws);
                    if (w == 0.0) continue;
                    // Absolute-time carrier: phase at sample t = 2*pi*fi*t/fs + modulated phase.
                    audio[t] += (float)(w * Math.Cos(twoPiOverFs * fi * t + ph));
                }
            }
        }

        // Normalize to the requested peak amplitude.
        double peak = 0.0;
        for (int t = 0; t < length; t++) { double a = Math.Abs(audio[t]); if (a > peak) peak = a; }
        if (peak > 0)
        {
            double scale = _amplitude / peak;
            for (int t = 0; t < length; t++) audio[t] = (float)(audio[t] * scale);
        }
        return audio;
    }
}
