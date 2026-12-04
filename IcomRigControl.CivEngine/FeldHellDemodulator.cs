using System;
using System.Collections.Generic;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Feld-Hell envelope demodulator for the KNOWN-TIMING case (the transmit round-trip test, and
/// the core a synchronized receiver will reuse). It measures the tone energy in each pixel's
/// time slot with a single-bin Goertzel at the carrier frequency, AGC-normalizes, thresholds to
/// on/off, and regroups the pixels into 14-row columns — the same raster the modulator painted.
/// It does NOT acquire timing or carrier (that is the live receive phase, which also needs a
/// scrolling raster display); here the modulator and demodulator share the clock. See CLAUDE.md.
/// </summary>
public sealed class FeldHellDemodulator
{
    private readonly FeldHellProfile _profile;

    public FeldHellDemodulator(FeldHellProfile profile)
    {
        _profile = profile;
    }

    /// <summary>
    /// Measures per-pixel tone magnitude over <paramref name="pixelCount"/> pixels of audio,
    /// starting at sample 0. Returns the raw magnitudes (not yet thresholded).
    /// </summary>
    public double[] PixelMagnitudes(float[] audio, int sampleRate, int pixelCount)
    {
        double spp = _profile.SamplesPerPixel(sampleRate);
        double w = 2.0 * Math.PI * _profile.CenterHz / sampleRate;
        double cw = Math.Cos(w), sw = Math.Sin(w);
        var mags = new double[pixelCount];

        for (int k = 0; k < pixelCount; k++)
        {
            int start = (int)Math.Round(k * spp);
            int end = (int)Math.Round((k + 1) * spp);
            if (end > audio.Length) end = audio.Length;

            // Goertzel single-bin magnitude at the carrier over this pixel's samples.
            double s0 = 0, s1 = 0, s2 = 0;
            double coeff = 2.0 * cw;
            for (int i = start; i < end; i++)
            {
                s0 = audio[i] + coeff * s1 - s2;
                s2 = s1;
                s1 = s0;
            }
            double re = s1 - s2 * cw;
            double im = s2 * sw;
            mags[k] = Math.Sqrt(re * re + im * im);
        }
        return mags;
    }

    /// <summary>
    /// Demodulates audio into raster columns (14-bit values, bit r = row r on, row 0 = bottom) —
    /// the same encoding <see cref="FeldHellModulator.BuildColumns"/> produced. A pixel is "on"
    /// when its tone magnitude exceeds <paramref name="threshold"/> of the peak across the frame.
    /// </summary>
    public List<int> DemodulateColumns(float[] audio, int sampleRate, int columnCount, double threshold = 0.4)
    {
        int rows = FeldHellProfile.ColumnRows;
        double[] mags = PixelMagnitudes(audio, sampleRate, columnCount * rows);

        double peak = 0;
        foreach (double m in mags) if (m > peak) peak = m;
        double cut = peak * threshold;

        var cols = new List<int>(columnCount);
        for (int c = 0; c < columnCount; c++)
        {
            int col = 0;
            for (int r = 0; r < rows; r++)
                if (mags[c * rows + r] > cut) col |= 1 << r;
            cols.Add(col);
        }
        return cols;
    }
}
