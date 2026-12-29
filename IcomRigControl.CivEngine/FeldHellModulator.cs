using System;
using System.Collections.Generic;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Feld-Hell modulator: paints text as an on-off-keyed dot raster on a single audio tone,
/// mirroring fldigi's MODE_FELDHELL transmit path (src/feld/feld.cxx). Each character is framed
/// with a blank column before and after (a space is four blank columns), each glyph column is 14
/// raster rows sent bottom-to-top, and each pixel is one 1/245 s element. Pixel on/off edges are
/// raised-cosine shaped (~4 ms) so the signal stays near 245 Hz wide; the carrier phase is
/// continuous across the whole transmission. See CLAUDE.md Feld Hell.
/// </summary>
public sealed class FeldHellModulator
{
    private readonly FeldHellProfile _profile;
    private readonly int _idleColumns;

    /// <param name="idleColumns">Blank columns of lead-in/out so the receiver's raster settles.</param>
    public FeldHellModulator(FeldHellProfile profile, int idleColumns = 8)
    {
        _profile = profile;
        _idleColumns = idleColumns;
    }

    /// <summary>
    /// Builds the column sequence for <paramref name="text"/> as 14-bit values (bit r set =
    /// raster row r on, row 0 = bottom), replicating fldigi's tx_char framing. With
    /// <paramref name="withIdle"/>, blank lead-in/out columns are added.
    /// </summary>
    public List<int> BuildColumns(string text, bool withIdle)
    {
        var cols = new List<int>();
        if (withIdle) for (int i = 0; i < _idleColumns; i++) cols.Add(0);

        foreach (char ch in text)
        {
            cols.Add(0); // blank column before each character
            if (ch == ' ')
            {
                cols.Add(0); cols.Add(0); cols.Add(0); // space = 4 blank columns total
            }
            else
            {
                int column = 0, bits;
                while ((bits = FeldHellFont.GetColumn(ch, column)) != -1)
                {
                    cols.Add(bits);
                    column++;
                }
            }
            cols.Add(0); // blank column after each character
        }

        if (withIdle) for (int i = 0; i < _idleColumns; i++) cols.Add(0);
        return cols;
    }

    /// Flattens columns to a 0/1 pixel stream (14 rows per column, row 0 first = bottom).
    public static int[] ToPixels(List<int> columns)
    {
        var px = new int[columns.Count * FeldHellProfile.ColumnRows];
        int k = 0;
        foreach (int col in columns)
            for (int r = 0; r < FeldHellProfile.ColumnRows; r++)
                px[k++] = (col >> r) & 1;
        return px;
    }

    /// Renders a 0/1 pixel stream to OOK audio at the given sample rate.
    public float[] ModulatePixels(int[] pixels, int sampleRate, double amplitude = 0.6)
    {
        if (_profile.Setting.ShiftHz > 0) return ShiftedPixels(pixels, sampleRate, amplitude);

        double spp = _profile.SamplesPerPixel(sampleRate);
        int rampLen = Math.Min((int)Math.Round(FeldHellProfile.EdgeRiseSec * sampleRate),
                               (int)Math.Round(spp));
        if (rampLen < 1) rampLen = 1;

        // OnShape rises 0->1 over the ramp then holds 1; OffShape is its time reverse then 0.
        var onShape = new double[rampLen];
        var offShape = new double[rampLen];
        for (int i = 0; i < rampLen; i++)
        {
            onShape[i] = 0.5 * (1.0 - Math.Cos(Math.PI * i / (rampLen + 1)));
            offShape[rampLen - 1 - i] = onShape[i];
        }

        int total = (int)Math.Round(pixels.Length * spp) + 2;
        var audio = new float[total];
        double phase = 0.0;
        double dphase = 2.0 * Math.PI * _profile.CenterHz / sampleRate;

        for (int k = 0; k < pixels.Length; k++)
        {
            int start = (int)Math.Round(k * spp);
            int end = (int)Math.Round((k + 1) * spp);
            if (end > total) end = total;

            int cur = pixels[k];
            int prev = k > 0 ? pixels[k - 1] : 0;
            int next = k < pixels.Length - 1 ? pixels[k + 1] : 0;

            // fldigi send_symbol Amp logic (rising edge takes precedence over falling).
            int shape = (prev == 0 && cur == 1) ? 1 : (cur == 1 && next == 0) ? 2 : 0;

            for (int s = start; s < end; s++)
            {
                int li = s - start, fall = li - Math.Max(0, end - start - rampLen);
                double amp = !_profile.Setting.SoftEdges ? cur : shape switch
                {
                    1 => li < rampLen ? onShape[li] : 1.0,
                    // Falls at the end of the dot. fldigi falls at its start, which is the same thing
                    // at Feld-Hell's speed but cuts most of the dot away in Slow Hell.
                    2 => fall < 0 ? 1.0 : offShape[fall],
                    _ => cur,
                };
                audio[s] = (float)(amp * Math.Sin(phase));
                phase += dphase;
                if (phase > 2.0 * Math.PI) phase -= 2.0 * Math.PI;
            }
        }

        // Scale to the requested peak (envelope already <= 1).
        for (int s = 0; s < total; s++) audio[s] = (float)(audio[s] * amplitude);
        return audio;
    }

    /// The two-tone kinds: a steady signal, the lower tone for a dot and the upper one for a gap, with
    /// the phase running on through each change.
    private float[] ShiftedPixels(int[] pixels, int sampleRate, double amplitude)
    {
        double spp = _profile.SamplesPerPixel(sampleRate), half = _profile.Setting.ShiftHz / 2, phase = 0;
        var audio = new float[(int)Math.Round(pixels.Length * spp)];
        for (int s = 0; s < audio.Length; s++)
        {
            int pixel = pixels[Math.Min((int)(s / spp), pixels.Length - 1)];
            audio[s] = (float)(amplitude * Math.Sin(phase));
            phase = (phase + 2 * Math.PI * (_profile.CenterHz + (pixel == 1 ? -half : half)) / sampleRate) % (2 * Math.PI);
        }
        return audio;
    }

    /// Full transmit: text -> framed columns (with idle lead-in/out) -> OOK audio.
    public float[] Modulate(string text, int sampleRate, double amplitude = 0.6) =>
        ModulatePixels(ToPixels(BuildColumns(text, withIdle: true)), sampleRate, amplitude);
}
