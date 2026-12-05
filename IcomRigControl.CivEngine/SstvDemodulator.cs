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
        var img = new SstvImage(mode.Width, mode.Lines);

        // Per-line Y and chroma buffers for Robot 36 reconstruction.
        double[]? yRow = mode.IsColorYRyBy ? new double[mode.Width] : null;
        var ryEven = new double[mode.Width];
        var byOdd = new double[mode.Width];
        var yPrev = new double[mode.Width];
        var ryPrev = new double[mode.Width];
        bool haveRy = false;

        double cursorSec = VisHeaderSeconds;
        for (int line = 0; line < mode.Lines; line++)
        {
            // Temporary per-channel capture for this line.
            double[] cR = new double[mode.Width], cG = new double[mode.Width], cB = new double[mode.Width];
            foreach (var el in mode.Line(line))
            {
                if (!el.IsScan) { cursorSec += el.Ms / 1000.0; continue; }
                double pixSec = (el.Ms / 1000.0) / mode.Width;
                for (int x = 0; x < mode.Width; x++)
                {
                    double startSec = cursorSec + x * pixSec;
                    double freq = EstimateFreq(samples, startSec, pixSec, sampleRate);
                    double val = SstvColor.ByteForFreq(freq);
                    switch (el.Channel)
                    {
                        case SstvChannel.Red: cR[x] = val; break;
                        case SstvChannel.Green: cG[x] = val; break;
                        case SstvChannel.Blue: cB[x] = val; break;
                        case SstvChannel.Y: yRow![x] = val; break;
                        case SstvChannel.Ry: ryEven[x] = val; break;
                        case SstvChannel.By: byOdd[x] = val; break;
                    }
                }
                cursorSec += el.Ms / 1000.0;
            }

            if (!mode.IsColorYRyBy)
            {
                for (int x = 0; x < mode.Width; x++)
                    img.SetPixel(x, line, (int)Math.Round(cR[x]), (int)Math.Round(cG[x]), (int)Math.Round(cB[x]));
            }
            else if ((line & 1) == 0)
            {
                // Even line: we now have Y(even) + R-Y; B-Y arrives on the next (odd) line.
                // Hold them and fill both lines when the odd line completes.
                Array.Copy(yRow!, yPrev, mode.Width);
                Array.Copy(ryEven, ryPrev, mode.Width);
                haveRy = true;
            }
            else if (haveRy)
            {
                // Odd line: pair Y(odd)+B-Y with the stored even Y+R-Y. Both lines of the pair
                // share R-Y (even) and B-Y (odd), the standard Robot 36 reconstruction.
                for (int x = 0; x < mode.Width; x++)
                {
                    var (r0, g0, b0) = SstvColor.YRyByToRgb(yPrev[x], ryPrev[x], byOdd[x]);
                    img.SetPixel(x, line - 1, r0, g0, b0);
                    var (r1, g1, b1) = SstvColor.YRyByToRgb(yRow![x], ryPrev[x], byOdd[x]);
                    img.SetPixel(x, line, r1, g1, b1);
                }
            }
        }
        return img;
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
