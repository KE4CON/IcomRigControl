using System;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Finds an SSTV VIS (Vertical Interval Signaling) calibration header in a block of received
/// audio and returns which mode it announces plus the sample index where the first scan line
/// begins. This is the acquisition half of off-air receive: a real signal arrives at an unknown
/// time with lead-in noise, so before <see cref="SstvReceiver"/> can decode an image it must
/// first lock onto the VIS burst the sender prepends to every transmission.
///
/// The VIS structure is exactly what <see cref="SstvModulator"/> transmits, GROUNDED on the
/// JL Barber (N7CXI) Dayton 2000 SSTV spec: 300 ms @ 1900 Hz leader, 10 ms @ 1200 Hz break,
/// 300 ms @ 1900 Hz leader, 30 ms @ 1200 Hz start bit, 7 data bits (30 ms each, LSB first,
/// 1100 Hz = "1" / 1300 Hz = "0"), a 30 ms even-parity bit, and a 30 ms @ 1200 Hz stop bit.
/// Detection slides that pattern over the audio, at every tuning error up to
/// <see cref="MaxOffsetHz"/>, and asks how much of each piece really is the tone it should be, so
/// it works in noise and on a slightly mistuned signal, and it reports the tuning error so the
/// picture's colors can be put right. Only the second leader has to be heard: the first is often
/// lost while the receiver settles. Pure/stateless.
/// </summary>
public static class SstvVisDecoder
{
    /// <summary>
    /// The outcome of a VIS search. <see cref="OffsetHz"/> is how far above its proper place the
    /// signal was heard (negative = below).
    /// </summary>
    public readonly record struct VisResult(bool Found, SstvModeId Mode, int VisCode, int ScanStartSample,
        double OffsetHz = 0);

    /// <summary>Largest tuning error the search allows for. The 1100 and 1300 Hz bits are 200 Hz apart.</summary>
    public const double MaxOffsetHz = 100;

    private const double LeaderHz = 1900.0;
    private const double SyncHz = 1200.0;
    private const double OneHz = 1100.0;
    private const double ZeroHz = 1300.0;

    // Seconds from the start of the SECOND leader, per the Dayton spec / modulator.
    private const double BitSec = 0.030;
    private const int LeaderPieces = 10;             // 300 ms leader in 30 ms pieces
    private const double StartBitSec = 0.300;
    private const double FirstDataSec = 0.330;
    private const double ParityBitSec = 0.540;
    private const double StopBitSec = 0.570;
    private const double PatternSec = 0.600;

    private const double SearchStepSec = 0.005;
    private const double OffsetStepHz = 10;
    private const double MinRate = 5000;
    // Shares of the energy that must be the right tone. Noise alone gives about 0.02.
    private const double MinShare = 0.20;
    private const double MinEdgeShare = 0.08;

    /// <summary>
    /// Scan <paramref name="samples"/> for the earliest valid VIS header. Returns a result with
    /// <see cref="VisResult.Found"/> = false if none is present (silence, noise, or a VIS for a
    /// mode this app doesn't support).
    /// </summary>
    public static VisResult Detect(float[] samples, int sampleRate)
    {
        if (samples is null || sampleRate <= 0) return default;

        var signal = new SstvBaseband(sampleRate, 0, MinRate);
        signal.Add(samples);
        signal.Add(new float[sampleRate / 100]);   // push the last few milliseconds through the filter
        int positions = (int)((signal.Count / signal.Rate - PatternSec) / SearchStepSec);
        if (positions <= 0) return default;

        var bestShare = new double[positions];
        var bestOffset = new double[positions];
        for (double offset = -MaxOffsetHz; offset <= MaxOffsetHz; offset += OffsetStepHz)
        {
            var tones = new ToneSums(signal, offset);
            for (int p = 0; p < positions; p++)
            {
                double share = Read(tones, p * SearchStepSec).Share;
                if (share > bestShare[p]) { bestShare[p] = share; bestOffset[p] = offset; }
            }
        }

        for (int p = 0; p < positions; p++)
        {
            if (bestShare[p] <= 0) continue;

            // The pattern also half-fits a few steps early and late; take the best of this group.
            int best = p, last = Math.Min(positions - 1, p + 20);
            for (int q = p + 1; q <= last; q++) if (bestShare[q] > bestShare[best]) best = q;

            var (code, start, offset) = Refine(signal, best * SearchStepSec, bestOffset[best]);
            foreach (var m in SstvMode.All)
                if (m.VisCode == code)
                    return new VisResult(true, m.Id, code, (int)Math.Round((start + PatternSec) * sampleRate), offset);
            p = last; // a valid VIS, but not a mode we support
        }
        return default;
    }

    private static (int Code, double StartSec, double OffsetHz) Refine(SstvBaseband signal, double start, double offset)
    {
        double bestShare = 0, bestStart = start, bestOffset = offset;
        int bestCode = -1;
        for (double o = offset - OffsetStepHz; o <= offset + OffsetStepHz; o += OffsetStepHz / 5)
        {
            var tones = new ToneSums(signal, o);
            for (int k = -10; k <= 10; k++)
            {
                double s = start + k * 0.001;
                if (s < 0) continue;
                var (share, code) = Read(tones, s);
                if (share > bestShare) { bestShare = share; bestStart = s; bestOffset = o; bestCode = code; }
            }
        }
        return (bestCode, bestStart, bestOffset);
    }

    // How well the pattern fits when the second leader starts at startSec, and the code it spells.
    // Share is 0 unless every part of the pattern is there and the parity is right.
    private static (double Share, int Code) Read(ToneSums tones, double startSec)
    {
        double leader = 0;
        for (int i = 0; i < LeaderPieces; i++) leader += tones.Share(ToneSums.Leader, startSec + i * BitSec, BitSec);
        leader /= LeaderPieces;
        if (leader < MinShare) return (0, -1);

        double startBit = tones.Share(ToneSums.Sync, startSec + StartBitSec, BitSec);
        double stopBit = tones.Share(ToneSums.Sync, startSec + StopBitSec, BitSec);
        if (startBit < MinEdgeShare || stopBit < MinEdgeShare) return (0, -1);

        int code = 0, ones = 0;
        double bits = 0;
        for (int b = 0; b < 8; b++)   // seven data bits, then parity
        {
            double at = b < 7 ? startSec + FirstDataSec + b * BitSec : startSec + ParityBitSec;
            double one = tones.Share(ToneSums.One, at, BitSec), zero = tones.Share(ToneSums.Zero, at, BitSec);
            bits += Math.Max(one, zero);
            if (one <= zero) continue;
            ones++;
            if (b < 7) code |= 1 << b;
        }
        bits /= 8;
        if (bits < MinShare || (ones & 1) != 0) return (0, -1);   // even parity over all eight
        return (leader + bits + (startBit + stopBit) / 2, code);
    }

    /// <summary>Running sums that give the share of any one VIS tone in any stretch at once.</summary>
    private sealed class ToneSums
    {
        public const int Leader = 0, Sync = 1, One = 2, Zero = 3;
        private static readonly double[] Tones = { LeaderHz, SyncHz, OneHz, ZeroHz };

        private readonly double _rate;
        private readonly int _count;
        private readonly double[][] _re = new double[4][], _im = new double[4][];
        private readonly double[] _energy;

        public ToneSums(SstvBaseband signal, double offsetHz)
        {
            _rate = signal.Rate;
            _count = signal.Count;
            _energy = new double[_count + 1];
            for (int n = 0; n < _count; n++)
                _energy[n + 1] = _energy[n] + signal.Re(n) * signal.Re(n) + signal.Im(n) * signal.Im(n);
            for (int t = 0; t < Tones.Length; t++)
            {
                double[] sumRe = _re[t] = new double[_count + 1], sumIm = _im[t] = new double[_count + 1];
                var (sin, cos) = Math.SinCos(-2.0 * Math.PI * (Tones[t] + offsetHz - SstvBaseband.CenterHz) / _rate);
                double pr = 1, pi = 0;
                for (int n = 0; n < _count; n++)
                {
                    double re = signal.Re(n), im = signal.Im(n);
                    sumRe[n + 1] = sumRe[n] + re * pr - im * pi;
                    sumIm[n + 1] = sumIm[n] + re * pi + im * pr;
                    (pr, pi) = (pr * cos - pi * sin, pr * sin + pi * cos);
                }
            }
        }

        public double Share(int tone, double fromSec, double lengthSec)
        {
            int a = Math.Clamp((int)Math.Round(fromSec * _rate), 0, _count);
            int b = Math.Clamp((int)Math.Round((fromSec + lengthSec) * _rate), 0, _count);
            double energy = _energy[b] - _energy[a];
            if (b <= a || energy <= 1e-9) return 0;
            double re = _re[tone][b] - _re[tone][a], im = _im[tone][b] - _im[tone][a];
            return (re * re + im * im) / ((b - a) * energy);
        }
    }
}
