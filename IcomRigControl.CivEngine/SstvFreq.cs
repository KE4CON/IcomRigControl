using System;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Shared single-tone frequency estimator for the SSTV receive path. Uses the classic
/// 3-point linear-prediction estimator: a pure cosine obeys x[n+1] + x[n-1] = 2·cos(ω)·x[n],
/// so cos(ω) is the least-squares ratio Σ x[n]·(x[n+1]+x[n-1]) / (2·Σ x[n]²). It is unbiased
/// for a single tone and needs only a handful of samples, so it works on SSTV's very short
/// chroma pixels (Robot 36's chroma pixel is ~6 samples at 48 kHz). This is the same estimator
/// <see cref="SstvDemodulator"/> uses internally, lifted out so the VIS detector and the
/// off-air <see cref="SstvReceiver"/> share one grounded implementation.
/// </summary>
public static class SstvFreq
{
    /// <summary>
    /// Estimate the dominant tone frequency (Hz) over samples[start .. start+count). Returns 0
    /// for an empty/silent window. Indices are clamped into the array so a window at the very
    /// edge still returns a value rather than throwing.
    /// </summary>
    public static double EstimateHz(float[] x, int start, int count, int sampleRate)
    {
        if (x is null || x.Length < 3 || count <= 0) return 0;
        int a = start;
        int b = start + count - 1;
        if (a < 1) a = 1;
        if (b > x.Length - 2) b = x.Length - 2;
        if (b < a) return 0;

        double num = 0, den = 0;
        for (int n = a; n <= b; n++)
        {
            num += x[n] * (x[n + 1] + x[n - 1]);
            den += x[n] * x[n];
        }
        if (den <= 1e-12) return 0;
        double cosw = num / (2.0 * den);
        if (cosw > 1.0) cosw = 1.0; else if (cosw < -1.0) cosw = -1.0;
        return Math.Acos(cosw) * sampleRate / (2.0 * Math.PI);
    }
}
