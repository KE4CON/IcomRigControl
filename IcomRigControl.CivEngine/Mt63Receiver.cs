using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Off-air MT63 receiver: the acquisition layer the known-timing <see cref="Mt63Demodulator"/>
/// deliberately left out. A real MT63 signal arrives at an arbitrary time, on a symbol clock we
/// don't share, and a few Hz off the nominal tone, so before the matched correlation + Walsh/
/// interleave decode can run it must recover two things from the audio itself:
///
///  1. <b>Symbol timing</b> — where the 64 shaped carriers' symbol grid sits. Found by a
///     matched-filter energy search: the <see cref="Mt63Data.SymbolShape"/> window is the pulse,
///     so the in-carrier-bin energy Σ|Z|² peaks when the analysis window lines up with the real
///     pulses (and, because each carrier is correlated at its own frequency, that peak is unique
///     per symbol period — no half-symbol-stagger ambiguity). Signal onset is located first so
///     leading silence can't drag the estimate.
///  2. <b>Carrier frequency offset</b> — MT63 differential BPSK tolerates only a fraction of the
///     symbol rate of mistuning before the constant per-symbol rotation tips a bit's sign, so the
///     offset is estimated directly by squaring the differentials (the classic BPSK trick that
///     removes the 0/π data phase) and read back into the steady-state correlation. Capture range
///     is about ±SymbolRate/4 (≈±2.5 Hz at the 1000 Hz bandwidth); tune closer than that with the
///     waterfall and the estimator cleans up the rest.
///
/// Once locked it is a streaming decoder: <see cref="Feed"/> takes each captured audio chunk,
/// correlates whole symbols as they become available (reusing the exact differential-BPSK maths of
/// the transmit round-trip), feeds the soft carrier values to <see cref="Mt63Decoder"/>, and
/// returns any newly decoded printable text. MT63 is a continuous character stream, so there are
/// no frames — it locks once and copies forward. Receive-only; it never touches the radio.
///
/// HONEST LIMITATION: it locks once and holds timing/frequency (no steady-state clock/AFC
/// tracking yet), single signal, and like every mode here it is spec-correct + self-verified but
/// real on-air copy is the final confirmation. See CLAUDE.md MT63.
/// </summary>
public sealed class Mt63Receiver
{
    // Acquisition tuning. ACQ_SYMBOLS differentials (one more symbol than that is correlated),
    // NT timing hypotheses across one symbol period, and the coherence a candidate must reach to
    // be accepted as a real MT63 signal (silence sits near 0.5; a locked signal is ~1).
    private const int AcqSymbols = 6;
    private const int TimingSteps = 32;
    private const double CoherenceThreshold = 0.6;
    private const double DecimTargetRate = 11025.0;

    private readonly Mt63Profile _profile;
    private readonly int _sampleRate;
    private readonly double _symPeriod;    // full-rate samples between symbols
    private readonly double _windowSpan;   // full-rate samples spanned by the symbol pulse
    private readonly double _halfSym;      // half-symbol stagger (odd carriers), full-rate samples
    private readonly Mt63Decoder _dec;

    private readonly List<float> _buf = new();
    private double _symStart;              // buffer-relative position of the next symbol (even carriers)
    private double _absBase;               // total samples trimmed from the front since lock — the
                                           // carrier phase reference is stream-absolute (index +
                                           // _absBase), so trimming can't shift it between symbols.
    private bool _locked;
    private double _freqOffsetHz;
    private readonly double[] _prevRe;
    private readonly double[] _prevIm;
    private bool _havePrev;

    /// True once the receiver has locked onto a signal.
    public bool IsLocked => _locked;

    /// The measured carrier offset (Hz) of the signal from the nominal center — a tuning aid.
    /// Positive means the signal sits above where the receiver is listening.
    public double CarrierOffsetHz => _freqOffsetHz;

    public Mt63Receiver(Mt63Profile profile, int sampleRate)
    {
        _profile = profile;
        _sampleRate = sampleRate;
        _symPeriod = profile.SymbolPeriodSec * sampleRate;
        _windowSpan = profile.WindowSpanSec * sampleRate;
        _halfSym = _symPeriod / 2.0;
        _dec = new Mt63Decoder(Mt63Data.DataCarriers, profile.Interleave, profile.InterleavePattern);
        _prevRe = new double[Mt63Data.DataCarriers];
        _prevIm = new double[Mt63Data.DataCarriers];
    }

    /// <summary>
    /// Pushes a chunk of received audio and returns any printable text decoded from it (may be
    /// empty). Before a lock it accumulates audio and keeps trying to acquire; after a lock it
    /// decodes every whole symbol now available and trims the consumed audio.
    /// </summary>
    public string Feed(float[] audio)
    {
        if (audio is null) throw new ArgumentNullException(nameof(audio));
        _buf.AddRange(audio);

        if (!_locked)
        {
            // Bound the pre-lock buffer (long silence before a signal) — acquisition only needs a
            // few seconds and establishes its own phase reference at lock, so dropping stale
            // pre-roll is safe.
            int cap = _sampleRate * 8;
            if (_buf.Count > cap) _buf.RemoveRange(0, _buf.Count - cap);
            TryAcquire();
        }
        if (!_locked) return "";

        var sb = new StringBuilder();
        DrainSymbols(sb);
        return sb.ToString();
    }

    /// <summary>
    /// Convenience for a one-shot decode of a complete recording (used by the round-trip tests):
    /// feeds the audio through a fresh receiver and returns everything it copied. It is pushed in
    /// chunks, exactly as live capture would, so the pre-lock buffer cap behaves the same as in the
    /// field (lock early, then drain) rather than seeing a whole long recording at once.
    /// </summary>
    public static string Decode(float[] audio, Mt63Profile profile, int sampleRate)
    {
        var rx = new Mt63Receiver(profile, sampleRate);
        var sb = new StringBuilder();
        int chunk = Math.Max(1, sampleRate / 2); // 0.5 s
        for (int i = 0; i < audio.Length; i += chunk)
        {
            int n = Math.Min(chunk, audio.Length - i);
            var part = new float[n];
            Array.Copy(audio, i, part, 0, n);
            sb.Append(rx.Feed(part));
        }
        return sb.ToString();
    }

    // --- Acquisition -------------------------------------------------------------------------

    private void TryAcquire()
    {
        int avail = _buf.Count;
        // Decimate the whole buffer for the search: the signal is below ~2.5 kHz, so dropping to
        // ~11 kHz keeps every carrier well inside Nyquist while cutting the correlation length.
        int d = Math.Max(1, (int)Math.Round(_sampleRate / DecimTargetRate));
        int wlen = avail / d;
        double symP = _symPeriod / d;
        double half = _halfSym / d;
        double win = _windowSpan / d;
        double fsd = (double)_sampleRate / d;

        // Need signal onset plus (AcqSymbols + 1) symbols and a trailing window.
        int blockLen = Math.Max(1, (int)Math.Round(symP));
        if (wlen < blockLen * 4) return; // too little to even look

        var work = new float[wlen];
        for (int k = 0; k < wlen; k++) work[k] = _buf[k * d];
        var span = (ReadOnlySpan<float>)work;

        // 1) Onset: the first symbol-length block whose RMS clears a fraction of the loudest block
        //    (and an absolute floor so silence never locks).
        int nBlocks = wlen / blockLen;
        if (nBlocks < 3) return;
        double peakRms = 0;
        var rms = new double[nBlocks];
        for (int b = 0; b < nBlocks; b++)
        {
            double e = 0;
            int baseIdx = b * blockLen;
            for (int j = 0; j < blockLen; j++) { float v = work[baseIdx + j]; e += v * v; }
            rms[b] = Math.Sqrt(e / blockLen);
            if (rms[b] > peakRms) peakRms = rms[b];
        }
        if (peakRms < 1e-3) return; // effectively silence
        double onsetThresh = 0.25 * peakRms;
        int onsetBlock = 0;
        while (onsetBlock < nBlocks && rms[onsetBlock] < onsetThresh) onsetBlock++;
        double onset = onsetBlock * (double)blockLen;

        // Must fit AcqSymbols+1 correlation windows after the onset.
        double spanNeeded = onset + (AcqSymbols + 1) * symP + half + win + 2;
        if (spanNeeded > wlen) return;

        // 2) Symbol-grid phase: the matched-filter in-bin energy Σ|Z|² peaks at alignment.
        var energy = new double[TimingSteps];
        for (int ti = 0; ti < TimingSteps; ti++)
        {
            double t = onset + ti * (symP / TimingSteps);
            double e = 0;
            for (int m = 0; m <= AcqSymbols; m++)
                for (int i = 0; i < Mt63Data.DataCarriers; i++)
                {
                    double ws = t + m * symP + (((i & 1) == 1) ? half : 0.0);
                    Correlate(span, fsd, win, ws, _profile.CarrierHz(i), out double re, out double im);
                    e += re * re + im * im;
                }
            energy[ti] = e;
        }
        int bestTi = 0;
        for (int ti = 1; ti < TimingSteps; ti++) if (energy[ti] > energy[bestTi]) bestTi = ti;
        // The energy curve is periodic in the symbol phase, so refine with circular neighbors —
        // this keeps sub-step accuracy even when the peak lands at bin 0 or the last bin (which
        // happens depending on where signal onset falls).
        double pa = energy[(bestTi - 1 + TimingSteps) % TimingSteps];
        double pb = energy[bestTi];
        double pc = energy[(bestTi + 1) % TimingSteps];
        double frac = ParabolicFrac(pa, pb, pc);
        double bestT = onset + (bestTi + frac) * (symP / TimingSteps);

        // 3) Carrier offset by squaring the differentials (removes the 0/π data phase).
        var zr = new double[AcqSymbols + 1, Mt63Data.DataCarriers];
        var zi = new double[AcqSymbols + 1, Mt63Data.DataCarriers];
        for (int m = 0; m <= AcqSymbols; m++)
            for (int i = 0; i < Mt63Data.DataCarriers; i++)
            {
                double ws = bestT + m * symP + (((i & 1) == 1) ? half : 0.0);
                Correlate(span, fsd, win, ws, _profile.CarrierHz(i), out double re, out double im);
                zr[m, i] = re; zi[m, i] = im;
            }
        double accRe = 0, accIm = 0;
        for (int m = 1; m <= AcqSymbols; m++)
            for (int i = 0; i < Mt63Data.DataCarriers; i++)
            {
                double dr = zr[m, i] * zr[m - 1, i] + zi[m, i] * zi[m - 1, i];
                double di = zi[m, i] * zr[m - 1, i] - zr[m, i] * zi[m - 1, i];
                accRe += dr * dr - di * di;   // (dr + j*di)^2 real part
                accIm += 2 * dr * di;         // imag part
            }
        double theta = 0.5 * Math.Atan2(accIm, accRe);
        double foff = theta * _profile.SymbolRate / (2.0 * Math.PI);

        // 4) Coherence gate at the corrected offset: with the frequency corrected the differential
        //    is near-real, so Σ Re(d)^2 / Σ |d|^2 is ~1 for real MT63 and ~0.5 for silence/noise.
        //    Reuse the already-correlated zr/zi for offset 0 is not valid here (offset changed), so
        //    re-correlate at the corrected carrier.
        double sumRe2 = 0, sumMag2 = 0;
        for (int i = 0; i < Mt63Data.DataCarriers; i++)
        {
            double carrier = _profile.CarrierHz(i) + foff;
            double pRe = 0, pIm = 0;
            for (int m = 0; m <= AcqSymbols; m++)
            {
                double ws = bestT + m * symP + (((i & 1) == 1) ? half : 0.0);
                Correlate(span, fsd, win, ws, carrier, out double re, out double im);
                if (m >= 1)
                {
                    double dr = re * pRe + im * pIm;
                    double di = im * pRe - re * pIm;
                    sumRe2 += dr * dr;
                    sumMag2 += dr * dr + di * di;
                }
                pRe = re; pIm = im;
            }
        }
        double coherence = sumMag2 > 0 ? sumRe2 / sumMag2 : 0;
        if (coherence < CoherenceThreshold) return;

        // Lock: translate the decimated grid position back to full-rate samples. The carrier-phase
        // reference is this buffer's index 0 (absOffset 0), which steady-state keeps via _absBase.
        _symStart = bestT * d;
        _freqOffsetHz = foff;
        _absBase = 0;
        _havePrev = false;
        _locked = true;
    }

    /// Sub-sample peak offset in [-0.5, 0.5] from a 3-point parabola through (a, b, c) with b the
    /// sampled maximum.
    private static double ParabolicFrac(double a, double b, double c)
    {
        double denom = a - 2 * b + c;
        if (Math.Abs(denom) < 1e-12) return 0;
        double off = 0.5 * (a - c) / denom;
        return Math.Clamp(off, -0.5, 0.5);
    }

    // --- Steady-state decode -----------------------------------------------------------------

    private void DrainSymbols(StringBuilder sb)
    {
        var dc = Mt63Data.DataCarriers;
        var re = new double[dc];
        var im = new double[dc];
        var soft = new double[dc];

        var span = CollectionsMarshal.AsSpan(_buf);
        while (_symStart + _halfSym + _windowSpan <= _buf.Count)
        {
            for (int i = 0; i < dc; i++)
            {
                double ws = _symStart + (((i & 1) == 1) ? _halfSym : 0.0);
                Correlate(span, _sampleRate, _windowSpan, ws, _profile.CarrierHz(i) + _freqOffsetHz,
                    out re[i], out im[i], _absBase);
            }

            if (!_havePrev)
            {
                Array.Copy(re, _prevRe, dc);
                Array.Copy(im, _prevIm, dc);
                _havePrev = true;
            }
            else
            {
                for (int i = 0; i < dc; i++)
                    soft[i] = re[i] * _prevRe[i] + im[i] * _prevIm[i]; // Re(Z*conj(Zprev))
                int code = _dec.Process(soft);
                if (code is >= 32 and < 127) sb.Append((char)code);
                else if (code is 10 or 13) sb.Append('\n');
                Array.Copy(re, _prevRe, dc);
                Array.Copy(im, _prevIm, dc);
            }

            _symStart += _symPeriod;
        }

        // Trim audio no future window needs (everything before the next symbol start), and advance
        // the absolute phase reference by the same amount so the carrier phase stays continuous.
        int rem = (int)Math.Floor(_symStart);
        if (rem > 0 && rem <= _buf.Count)
        {
            _buf.RemoveRange(0, rem);
            _symStart -= rem;
            _absBase += rem;
        }
    }

    // --- Shared matched correlation ----------------------------------------------------------

    /// One carrier's windowed complex correlation (a windowed DFT bin), the same inner product the
    /// modulator/demodulator use, with an incremental oscillator so there is no per-sample trig.
    /// <paramref name="x"/> is sampled at <paramref name="fs"/>; <paramref name="ws"/> and
    /// <paramref name="windowSpan"/> are in that sample domain.
    private static void Correlate(ReadOnlySpan<float> x, double fs, double windowSpan,
        double ws, double freqHz, out double re, out double im, double absOffset = 0)
    {
        double dphi = 2.0 * Math.PI * freqHz / fs;
        int t0 = (int)Math.Floor(ws);
        int t1 = (int)Math.Ceiling(ws + windowSpan);
        if (t1 > x.Length) t1 = x.Length;
        if (t0 < 0) t0 = 0;

        // Reference the carrier phase to stream-absolute time (buffer index + absOffset), so
        // trimming the buffer between symbols does not rotate the differential (see _absBase).
        double phi = dphi * (t0 + absOffset);
        double c = Math.Cos(phi), s = Math.Sin(phi);
        double cd = Math.Cos(dphi), sd = Math.Sin(dphi);
        double sr = 0, si = 0;
        for (int t = t0; t < t1; t++)
        {
            double w = WindowShape(t - ws, windowSpan);
            if (w != 0.0)
            {
                double a = x[t] * w;
                sr += a * c;
                si -= a * s;   // exp(-j * angle)
            }
            double nc = c * cd - s * sd;
            s = s * cd + c * sd;
            c = nc;
        }
        re = sr; im = si;
    }

    /// The MT63 symbol pulse (<see cref="Mt63Data.SymbolShape"/>) sampled at a sub-pulse offset,
    /// linearly interpolated — the static twin of the modulator/demodulator's window, parameterized
    /// by span so it works at both the full and the decimated sample rate.
    private static double WindowShape(double offsetSamples, double windowSpan)
    {
        if (offsetSamples < 0 || offsetSamples >= windowSpan) return 0.0;
        double idx = offsetSamples / windowSpan * (Mt63Data.SymbolLen - 1);
        int i0 = (int)idx;
        double frac = idx - i0;
        int i1 = i0 + 1;
        if (i1 >= Mt63Data.SymbolLen) return Mt63Data.SymbolShape[Mt63Data.SymbolLen - 1];
        return Mt63Data.SymbolShape[i0] * (1.0 - frac) + Mt63Data.SymbolShape[i1] * frac;
    }
}
