using System;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Finds the single strongest steady tone in a block of audio by sweeping a Goertzel
/// single-bin detector across a frequency range and keeping the peak — the same
/// energy-at-a-frequency measurement the RTTY shift detector uses, aimed here at the
/// auto-notch (park the notch on the loudest heterodyne/whistle). Pure and static, so it
/// is unit-testable. Returns null when nothing clearly stands above the background.
/// </summary>
public static class DominantTone
{
    /// <summary>
    /// Sweep <paramref name="lowHz"/>..<paramref name="highHz"/> in <paramref name="stepHz"/>
    /// increments and return the frequency with the most energy, or null if the strongest
    /// bin is not at least <paramref name="peakRatio"/>× the average bin energy (i.e. no tone
    /// clearly dominates — avoids notching broadband noise).
    /// </summary>
    public static double? FindHz(float[] audio, int sampleRateHz,
        double lowHz = 300, double highHz = 3000, double stepHz = 10, double peakRatio = 10.0)
    {
        if (audio.Length < 64 || highHz <= lowHz) return null;

        int bins = (int)Math.Floor((highHz - lowHz) / stepHz) + 1;
        if (bins < 2) return null;

        double bestMag = 0, sumMag = 0, bestHz = 0;
        for (int b = 0; b < bins; b++)
        {
            double f = lowHz + b * stepHz;
            double mag = GoertzelMagnitude(audio, sampleRateHz, f);
            sumMag += mag;
            if (mag > bestMag) { bestMag = mag; bestHz = f; }
        }

        double avg = sumMag / bins;
        if (avg <= 0 || bestMag < peakRatio * avg) return null;
        return bestHz;
    }

    // Goertzel power (squared magnitude) at one frequency over the whole buffer.
    private static double GoertzelMagnitude(float[] x, int sampleRate, double freqHz)
    {
        double w = 2.0 * Math.PI * freqHz / sampleRate;
        double coeff = 2.0 * Math.Cos(w);
        double s0, s1 = 0, s2 = 0;
        for (int i = 0; i < x.Length; i++)
        {
            s0 = x[i] + coeff * s1 - s2;
            s2 = s1;
            s1 = s0;
        }
        return s1 * s1 + s2 * s2 - coeff * s1 * s2;
    }
}
