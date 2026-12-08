using System;

namespace IcomRigControl.CivEngine;

/// <summary>
/// A single second-order IIR "biquad" audio filter — the standard building block for an
/// equalizer band or a notch. Coefficients are the canonical Robert Bristow-Johnson
/// "Audio EQ Cookbook" formulas (the universally-used reference for peaking/notch/shelf
/// biquads), NOT invented: see the cookbook's Peaking-EQ and Notch sections. Processed
/// with the Transposed Direct Form II structure (two state variables, numerically well
/// behaved for audio). Pure and stateful — no UI, no I/O — so it is unit-testable; an RX
/// equalizer owns several of these.
/// </summary>
public sealed class Biquad
{
    // Normalized coefficients (a0 divided out).
    private double _b0 = 1, _b1, _b2, _a1, _a2;
    // Transposed-Direct-Form-II state.
    private double _z1, _z2;

    /// <summary>A flat pass-through (unity gain at every frequency).</summary>
    public static Biquad Passthrough()
    {
        var q = new Biquad();
        q.SetPassthrough();
        return q;
    }

    public void SetPassthrough()
    {
        _b0 = 1; _b1 = 0; _b2 = 0; _a1 = 0; _a2 = 0;
    }

    /// <summary>
    /// Peaking EQ: boosts (positive dB) or cuts (negative dB) a band centered on
    /// <paramref name="freqHz"/>. <paramref name="q"/> sets how wide the band is (higher Q =
    /// narrower). 0 dB is a pass-through. RBJ cookbook "Peaking EQ".
    /// </summary>
    public void SetPeaking(double freqHz, double sampleRateHz, double gainDb, double q)
    {
        if (Math.Abs(gainDb) < 1e-9) { SetPassthrough(); return; }
        double a = Math.Pow(10.0, gainDb / 40.0);       // sqrt of the linear gain
        double w0 = 2.0 * Math.PI * freqHz / sampleRateHz;
        double cos = Math.Cos(w0), sin = Math.Sin(w0);
        double alpha = sin / (2.0 * q);

        double b0 = 1 + alpha * a;
        double b1 = -2 * cos;
        double b2 = 1 - alpha * a;
        double a0 = 1 + alpha / a;
        double a1 = -2 * cos;
        double a2 = 1 - alpha / a;
        Normalize(b0, b1, b2, a0, a1, a2);
    }

    /// <summary>
    /// Notch: deeply attenuates a narrow band at <paramref name="freqHz"/> (killing a
    /// heterodyne/tuning whistle) while leaving the rest of the audio alone. Higher
    /// <paramref name="q"/> = narrower notch. RBJ cookbook "Notch".
    /// </summary>
    public void SetNotch(double freqHz, double sampleRateHz, double q)
    {
        double w0 = 2.0 * Math.PI * freqHz / sampleRateHz;
        double cos = Math.Cos(w0), sin = Math.Sin(w0);
        double alpha = sin / (2.0 * q);

        double b0 = 1;
        double b1 = -2 * cos;
        double b2 = 1;
        double a0 = 1 + alpha;
        double a1 = -2 * cos;
        double a2 = 1 - alpha;
        Normalize(b0, b1, b2, a0, a1, a2);
    }

    private void Normalize(double b0, double b1, double b2, double a0, double a1, double a2)
    {
        _b0 = b0 / a0; _b1 = b1 / a0; _b2 = b2 / a0;
        _a1 = a1 / a0; _a2 = a2 / a0;
    }

    /// <summary>Clear the filter's memory (state) back to silence.</summary>
    public void Reset() { _z1 = 0; _z2 = 0; }

    /// <summary>Filter one sample (Transposed Direct Form II).</summary>
    public float ProcessSample(float x)
    {
        double y = _b0 * x + _z1;
        _z1 = _b1 * x - _a1 * y + _z2;
        _z2 = _b2 * x - _a2 * y;
        return (float)y;
    }
}
