using System;

namespace IcomRigControl.CivEngine;

/// <summary>
/// A KNOWN-TIMING SSTV demodulator: given audio produced for a known mode (sync already
/// aligned at sample 0, i.e. the VIS header sits at the very start), it walks the exact same
/// element timeline the modulator used and recovers each pixel's frequency, rebuilding the
/// image. It does NOT acquire sync off-air — that (leader/VIS detection + per-line resync) is
/// the separate future RECEIVE phase. This is the decode half of the modulate→demodulate
/// round-trip test that proves the transmit timing and color mapping are correct, and the core
/// a real receiver will wrap. Per-pixel frequency uses a real-input differential discriminator
/// mixed to the 1900 Hz scan-band center.
/// </summary>
public static class SstvDemodulator
{
    /// <summary>VIS calibration header duration in seconds (see <see cref="SstvModulator"/>).</summary>
    public const double VisHeaderSeconds = 0.300 + 0.010 + 0.300 + 0.030 + 7 * 0.030 + 0.030 + 0.030; // 0.910

    public static SstvImage Demodulate(float[] samples, SstvModeId modeId, int sampleRate)
    {
        if (samples is null) throw new ArgumentNullException(nameof(samples));
        SstvMode mode = SstvMode.Get(modeId);
        var painter = new SstvPainter(mode);
        var row = new double[mode.Width];

        double cursorSec = VisHeaderSeconds;
        for (int scan = 0; scan < mode.Scans; scan++)
        {
            foreach (var el in mode.Line(scan))
            {
                double elementSec = el.Ms / 1000.0;
                if (el.IsScan)
                {
                    double pixSec = elementSec / mode.Width;
                    for (int x = 0; x < mode.Width; x++)
                        row[x] = SstvColor.ByteForFreq(EstimateFreq(samples, cursorSec + x * pixSec, pixSec, sampleRate));
                    painter.SetScan(el.Channel, row);
                }
                cursorSec += elementSec;
            }
            painter.FinishScan(scan);
        }
        return painter.Image;
    }

    /// <summary>
    /// Estimate the tone frequency over a time window with the classic 3-point linear-prediction
    /// estimator: a pure cosine obeys x[n+1] + x[n-1] = 2·cos(ω)·x[n], so cos(ω) is the
    /// least-squares ratio Σ x[n]·(x[n+1]+x[n-1]) / (2·Σ x[n]²). It is unbiased for a single
    /// tone, needs only a handful of samples (Robot 36's chroma pixel is ~6 samples at 48 kHz),
    /// and — unlike a mix-and-differentiate discriminator — has no self-image/DC bias. We read
    /// the steady middle of the pixel window to avoid the inter-pixel frequency step.
    /// </summary>
    private static double EstimateFreq(float[] x, double startSec, double spanSec, int sampleRate)
    {
        int a = (int)Math.Round((startSec + 0.15 * spanSec) * sampleRate);
        int b = (int)Math.Round((startSec + 0.85 * spanSec) * sampleRate);
        if (a < 1) a = 1;
        if (b > x.Length - 2) b = x.Length - 2;
        if (b < a) { a = Math.Max(1, Math.Min(a, x.Length - 2)); b = a; }

        double num = 0, den = 0;
        for (int n = a; n <= b; n++)
        {
            num += x[n] * (x[n + 1] + x[n - 1]);
            den += x[n] * x[n];
        }
        if (den <= 1e-12) return SstvColor.BlackHz;
        double cosw = num / (2.0 * den);
        if (cosw > 1.0) cosw = 1.0; else if (cosw < -1.0) cosw = -1.0;
        double w = Math.Acos(cosw);
        return w * sampleRate / (2.0 * Math.PI);
    }
}
