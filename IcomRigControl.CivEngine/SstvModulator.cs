using System;
using System.Collections.Generic;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Turns an <see cref="SstvImage"/> into SSTV transmit audio for a chosen mode: the VIS
/// calibration header then every scan line, as a single continuous-phase tone stream
/// (so there are no phase discontinuities between pixels/elements — a clean narrow signal).
/// All timing/frequency comes from <see cref="SstvMode"/> and <see cref="SstvColor"/>, which
/// are grounded on the Dayton paper. Pure/stateless; the round-trip test in the suite feeds
/// the output straight into <see cref="SstvDemodulator"/>.
/// </summary>
public static class SstvModulator
{
    public const double DefaultAmplitude = 0.8;

    /// <summary>Render the full transmission (VIS header + image) as float samples in [-1, 1].</summary>
    public static float[] Modulate(SstvImage image, SstvModeId modeId, int sampleRate,
        double amplitude = DefaultAmplitude)
    {
        if (image is null) throw new ArgumentNullException(nameof(image));
        if (sampleRate <= 0) throw new ArgumentOutOfRangeException(nameof(sampleRate));
        SstvMode mode = SstvMode.Get(modeId);

        // Build the whole transmission as a list of (frequencyHz, durationSeconds) spans.
        var spans = new List<(double Hz, double Sec)>(mode.Lines * (mode.Width + 8) + 16);
        AppendVisHeader(spans, mode.VisCode);

        int scans = Math.Min(mode.Lines, image.Height) / mode.RowsPerScan;
        for (int scan = 0; scan < scans; scan++)
            foreach (var el in mode.Line(scan))
            {
                if (!el.IsScan) { spans.Add((el.Hz, el.Ms / 1000.0)); continue; }
                double pixSec = (el.Ms / 1000.0) / mode.Width;
                for (int x = 0; x < mode.Width; x++)
                    spans.Add((SstvColor.FreqForByte(ChannelByte(image, mode, el.Channel, x, scan * mode.RowsPerScan)), pixSec));
            }

        return Render(spans, sampleRate, amplitude);
    }

    /// <summary>The 0..255 color/chroma value for one pixel of a scan element.</summary>
    private static double ChannelByte(SstvImage img, SstvMode mode, SstvChannel ch, int x, int line)
    {
        switch (ch)
        {
            case SstvChannel.Red: return img.GetPixel(x, line).R;
            case SstvChannel.Green: return img.GetPixel(x, line).G;
            case SstvChannel.Blue: return img.GetPixel(x, line).B;
            case SstvChannel.Y: return YRyByAt(img, x, line).Y;
            case SstvChannel.Y2: return YRyByAt(img, x, line + 1).Y;
            case SstvChannel.Ry:
                // PD: averaged over the two rows of this scan. Robot 36: the even line carries R-Y
                // averaged over itself and the next. Robot 72: this line's own.
                return mode.RowsPerScan == 2 || mode.ChromaAlternates
                    ? (YRyByAt(img, x, line).Ry + YRyByAt(img, x, line + 1).Ry) / 2.0
                    : YRyByAt(img, x, line).Ry;
            case SstvChannel.By:
                if (mode.RowsPerScan == 2) return (YRyByAt(img, x, line).By + YRyByAt(img, x, line + 1).By) / 2.0;
                // Robot 36: the odd line carries B-Y averaged over the previous line and itself.
                return mode.ChromaAlternates
                    ? (YRyByAt(img, x, line - 1).By + YRyByAt(img, x, line).By) / 2.0
                    : YRyByAt(img, x, line).By;
            default: return 0;
        }
    }

    private static (double Y, double Ry, double By) YRyByAt(SstvImage img, int x, int row)
    {
        var (r, g, b) = img.GetPixel(x, row);
        return SstvColor.RgbToYRyBy(r, g, b);
    }

    /// <summary>
    /// The VIS calibration header (Dayton paper): 300 ms@1900, 10 ms@1200, 300 ms@1900,
    /// 30 ms@1200 start bit, 7 data bits (30 ms each, LSB first, 1100 Hz="1"/1300 Hz="0"),
    /// 30 ms even-parity bit (Even→1300, Odd→1100), 30 ms@1200 stop bit.
    /// </summary>
    private static void AppendVisHeader(List<(double, double)> spans, int vis)
    {
        spans.Add((1900, 0.300));
        spans.Add((1200, 0.010));
        spans.Add((1900, 0.300));
        spans.Add((1200, 0.030)); // start bit
        int ones = 0;
        for (int i = 0; i < 7; i++)
        {
            int bit = (vis >> i) & 1;
            ones += bit;
            spans.Add((bit == 1 ? 1100 : 1300, 0.030));
        }
        spans.Add(((ones % 2 == 0) ? 1300 : 1100, 0.030)); // even parity
        spans.Add((1200, 0.030)); // stop bit
    }

    /// <summary>
    /// Render (freq, seconds) spans to continuous-phase cosine samples. A single fractional
    /// sample cursor sets each span's exact sample boundary, so per-pixel rounding never
    /// accumulates into timing drift across a 2-minute image.
    /// </summary>
    private static float[] Render(List<(double Hz, double Sec)> spans, int sampleRate, double amplitude)
    {
        double total = 0;
        foreach (var s in spans) total += s.Sec;
        int n = (int)Math.Ceiling(total * sampleRate) + 1;
        var outp = new float[n];

        double phase = 0;
        double elapsed = 0;   // seconds of spans already emitted
        int written = 0;
        foreach (var (hz, sec) in spans)
        {
            elapsed += sec;
            int end = (int)Math.Round(elapsed * sampleRate);
            if (end > n) end = n;
            double dphi = 2.0 * Math.PI * hz / sampleRate;
            for (int i = written; i < end; i++)
            {
                outp[i] = (float)(amplitude * Math.Cos(phase));
                phase += dphi;
                if (phase > Math.PI) phase -= 2.0 * Math.PI; // keep bounded
            }
            written = end;
        }
        if (written == outp.Length) return outp;
        var trimmed = new float[written];
        Array.Copy(outp, trimmed, written);
        return trimmed;
    }
}
