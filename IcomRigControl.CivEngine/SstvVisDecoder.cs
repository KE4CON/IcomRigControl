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
/// Detection locates the sustained 1900 Hz leader, then reads and parity-checks the 7-bit code
/// at its fixed offsets. Pure/stateless.
/// </summary>
public static class SstvVisDecoder
{
    /// <summary>The outcome of a VIS search.</summary>
    public readonly record struct VisResult(bool Found, SstvModeId Mode, int VisCode, int ScanStartSample);

    private const double HopSec = 0.005;       // leader-scan frame hop (5 ms)
    private const double LeaderHz = 1900.0;
    private const double SyncHz = 1200.0;
    private const double OneHz = 1100.0;
    private const double ZeroHz = 1300.0;

    // VIS element start offsets (seconds) from the leader start, per the Dayton spec / modulator.
    private const double StartBitSec = 0.610;  // after leader(.3)+break(.01)+leader(.3)
    private const double FirstDataSec = 0.640;
    private const double DataBitSec = 0.030;
    private const double ParityBitSec = 0.850;

    /// <summary>
    /// Scan <paramref name="samples"/> for the earliest valid VIS header. Returns a result with
    /// <see cref="VisResult.Found"/> = false if none is present (silence, noise, or a VIS for a
    /// mode this app doesn't support).
    /// </summary>
    public static VisResult Detect(float[] samples, int sampleRate)
    {
        if (samples is null || sampleRate <= 0) return default;
        if (samples.Length < sampleRate) return default; // need at least ~1 s

        int hop = Math.Max(1, (int)Math.Round(HopSec * sampleRate));
        int win = hop;
        int frames = (samples.Length - win - 1) / hop;
        if (frames < 60) return default;

        var f = new double[frames];
        for (int i = 0; i < frames; i++)
            f[i] = SstvFreq.EstimateHz(samples, i * hop, win, sampleRate);

        // The first leader is 300 ms; require ~280 ms of sustained 1900 Hz to mark its start,
        // which stays clear of the 10 ms break that follows, so the run is unbroken.
        int need = (int)Math.Round(0.280 / HopSec);

        for (int i = 0; i + need < frames; i++)
        {
            if (!Near(f[i], LeaderHz, 150)) continue;
            if (i > 0 && Near(f[i - 1], LeaderHz, 150)) continue; // rising edge into the leader only

            bool sustained = true;
            for (int k = 1; k < need; k++)
                if (!Near(f[i + k], LeaderHz, 200)) { sustained = false; break; }
            if (!sustained) continue;

            var r = TryDecodeFrom(samples, i * hop, sampleRate);
            if (r.Found) return r;
        }
        return default;
    }

    // Read and validate the 7-bit VIS code assuming the leader starts at leaderStartSample.
    private static VisResult TryDecodeFrom(float[] x, int leaderStartSample, int sampleRate)
    {
        double leaderStartSec = leaderStartSample / (double)sampleRate;

        double BitHz(double centerSec)
        {
            int c = (int)Math.Round((leaderStartSec + centerSec) * sampleRate);
            int w = Math.Max(3, (int)Math.Round(0.018 * sampleRate)); // middle 60% of a 30 ms bit
            int st = c - w / 2;
            if (st < 1 || st + w > x.Length - 2) return double.NaN;
            return SstvFreq.EstimateHz(x, st, w, sampleRate);
        }

        double start = BitHz(StartBitSec + 0.015);
        if (double.IsNaN(start) || !Near(start, SyncHz, 150)) return default;

        int vis = 0, ones = 0;
        for (int b = 0; b < 7; b++)
        {
            double hz = BitHz(FirstDataSec + b * DataBitSec + 0.015);
            if (double.IsNaN(hz)) return default;
            int bit;
            if (Near(hz, OneHz, 100)) bit = 1;
            else if (Near(hz, ZeroHz, 100)) bit = 0;
            else return default; // not a clean data bit — reject
            vis |= bit << b;
            ones += bit;
        }

        double parityHz = BitHz(ParityBitSec + 0.015);
        if (double.IsNaN(parityHz)) return default;
        int parity = Near(parityHz, OneHz, 100) ? 1 : Near(parityHz, ZeroHz, 100) ? 0 : -1;
        if (parity < 0) return default;
        if (((ones + parity) & 1) != 0) return default; // even-parity check

        foreach (var m in SstvMode.All)
            if (m.VisCode == vis)
            {
                int scanStart = leaderStartSample + (int)Math.Round(SstvDemodulator.VisHeaderSeconds * sampleRate);
                return new VisResult(true, m.Id, vis, scanStart);
            }
        return default; // a valid VIS, but not a mode we support
    }

    private static bool Near(double a, double b, double tol) => Math.Abs(a - b) <= tol;
}
