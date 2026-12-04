using System;
using System.Collections.Generic;

namespace IcomRigControl.CivEngine;

/// <summary>
/// MT63 matched demodulator for the KNOWN-TIMING case (the transmit-side round-trip and a
/// synchronized receiver). It mirrors <see cref="Mt63Modulator"/>: for each symbol and each of
/// the 64 carriers it correlates the audio against that carrier's windowed complex reference
/// (a windowed DFT bin at the carrier frequency), then takes the differential between
/// consecutive symbols on the same carrier to recover the DBPSK bit. The result is a soft value
/// per carrier (positive ~= no flip = logical 1, negative ~= flip = logical 0) ready for
/// <see cref="Mt63Decoder"/>.
///
/// This does NOT do carrier/symbol-timing acquisition — that (the full off-air receiver, with a
/// frequency scan and timing recovery) is a separate later phase. Here the modulator and
/// demodulator share the same clock, which is all the transmit round-trip test needs. The
/// scramble phase and the absolute-time carrier term both cancel in the differential, so neither
/// has to be modeled explicitly. See CLAUDE.md MT63.
/// </summary>
public sealed class Mt63Demodulator
{
    private readonly Mt63Profile _profile;
    private readonly int _sampleRate;
    private readonly double _symPeriod;
    private readonly double _windowSpan;

    public Mt63Demodulator(Mt63Profile profile, int sampleRate)
    {
        _profile = profile;
        _sampleRate = sampleRate;
        _symPeriod = profile.SymbolPeriodSec * sampleRate;
        _windowSpan = profile.WindowSpanSec * sampleRate;
    }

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
    /// Demodulates audio produced by <see cref="Mt63Modulator"/> for <paramref name="dataSymbols"/>
    /// data symbols (the count passed to Modulate), returning one soft[64] vector per data symbol.
    /// The leading reference symbol is consumed internally.
    /// </summary>
    public List<double[]> Demodulate(float[] audio, int dataSymbols)
    {
        int dc = Mt63Data.DataCarriers;
        int nSym = dataSymbols + 1;                 // includes the leading reference symbol
        double halfSym = _symPeriod / 2.0;
        double twoPiOverFs = 2.0 * Math.PI / _sampleRate;

        // Complex correlation per symbol per carrier.
        var re = new double[nSym, dc];
        var im = new double[nSym, dc];

        for (int m = 0; m < nSym; m++)
        {
            for (int i = 0; i < dc; i++)
            {
                double ws = m * _symPeriod + ((i & 1) == 1 ? halfSym : 0.0);
                double fi = _profile.CarrierHz(i);
                int t0 = (int)Math.Floor(ws);
                int t1 = (int)Math.Ceiling(ws + _windowSpan);
                if (t1 > audio.Length) t1 = audio.Length;
                double sr = 0.0, si = 0.0;
                for (int t = t0; t < t1; t++)
                {
                    if (t < 0) continue;
                    double w = Window(t - ws);
                    if (w == 0.0) continue;
                    double ang = twoPiOverFs * fi * t;
                    double s = audio[t] * w;
                    sr += s * Math.Cos(ang);
                    si -= s * Math.Sin(ang);   // exp(-j*ang)
                }
                re[m, i] = sr;
                im[m, i] = si;
            }
        }

        var result = new List<double[]>(dataSymbols);
        for (int m = 1; m < nSym; m++)
        {
            var soft = new double[dc];
            for (int i = 0; i < dc; i++)
            {
                // Differential: Re(Z[m] * conj(Z[m-1])). Positive => phases agree => no flip => bit 1.
                double d = re[m, i] * re[m - 1, i] + im[m, i] * im[m - 1, i];
                soft[i] = d;
            }
            result.Add(soft);
        }
        return result;
    }
}
