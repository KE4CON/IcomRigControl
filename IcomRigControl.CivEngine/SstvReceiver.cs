using System;
using System.Collections.Generic;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Off-air SSTV receiver: finds the VIS header in received audio (<see cref="SstvVisDecoder"/>),
/// so the mode is auto-detected rather than told, then decodes the image with per-line sync
/// snapping. Unlike the known-timing <see cref="SstvDemodulator"/> (which assumes the signal is
/// perfectly aligned at sample 0 and is the transmit round-trip's decode half), this handles a
/// real signal that starts at an arbitrary time and whose line timing can drift: each scan line
/// is re-aligned to its own 1200 Hz sync pulse, whose position is read generically from that
/// mode's own element timeline (so Martin/Robot's line-leading sync and Scottie's mid-line sync
/// are all handled the same way, grounded in <see cref="SstvMode"/> rather than hard-coded).
///
/// It also decodes incrementally: <see cref="DecodeImage"/> takes a line limit and returns how
/// many lines the audio so far actually covered, which lets a live service paint the image as it
/// scrolls in. HONEST LIMITATION: within-line clock-offset "slant" is not corrected — per-line
/// snapping re-zeroes the timing at each line's sync, but a sender/receiver sample-rate mismatch
/// still shears a line slightly left-to-right. Slant correction is a future refinement.
/// </summary>
public static class SstvReceiver
{
    /// <summary>The outcome of an off-air decode attempt.</summary>
    public readonly record struct Result(bool Found, SstvModeId Mode, SstvImage? Image, int LinesDecoded);

    /// <summary>Total on-air duration (seconds) of a full image for a mode, excluding the VIS header.</summary>
    public static double ImageDurationSec(SstvMode mode)
    {
        double total = 0;
        for (int line = 0; line < mode.Lines; line++)
            foreach (var el in mode.Line(line))
                total += el.Ms / 1000.0;
        return total;
    }

    /// <summary>
    /// Detect the VIS header in <paramref name="samples"/> and decode the whole image. Returns
    /// <see cref="Result.Found"/> = false when no supported VIS is present.
    /// </summary>
    public static Result Decode(float[] samples, int sampleRate)
    {
        var vis = SstvVisDecoder.Detect(samples, sampleRate);
        if (!vis.Found) return new Result(false, default, null, 0);
        var mode = SstvMode.Get(vis.Mode);
        var (img, lines) = DecodeImage(samples, sampleRate, vis.Mode, vis.ScanStartSample, mode.Lines);
        return new Result(true, vis.Mode, img, lines);
    }

    /// <summary>
    /// Decode up to <paramref name="maxLines"/> scan lines of <paramref name="modeId"/>, beginning
    /// at <paramref name="scanStartSample"/> (the sample right after the VIS header), applying
    /// per-line sync snapping. Stops early when the audio runs out, so the returned count is the
    /// number of lines actually present. Lines not yet covered are left black.
    /// </summary>
    public static (SstvImage Image, int LinesDecoded) DecodeImage(
        float[] samples, int sampleRate, SstvModeId modeId, int scanStartSample, int maxLines)
    {
        if (samples is null) throw new ArgumentNullException(nameof(samples));
        var mode = SstvMode.Get(modeId);
        var img = new SstvImage(mode.Width, mode.Lines);
        int limit = Math.Min(maxLines, mode.Lines);

        // Robot 36 reconstruction buffers (Y every line; R-Y on even, B-Y on odd, shared per pair).
        var yRow = new double[mode.Width];
        var yPrev = new double[mode.Width];
        var ryPrev = new double[mode.Width];
        var ryEven = new double[mode.Width];
        var byOdd = new double[mode.Width];
        bool haveRy = false;

        double lineStartSec = scanStartSample / (double)sampleRate;
        int decoded = 0;

        for (int line = 0; line < limit; line++)
        {
            var elems = mode.Line(line);
            double lineDurSec = 0;
            foreach (var e in elems) lineDurSec += e.Ms / 1000.0;

            // Decode a line once (almost) all of it is in the buffer. We allow the final ~2% to
            // be missing: the modulator trims its output flush to the last pixel and VIS detection
            // can place the scan start a few ms late, so the last line's nominal end can sit a
            // sample or two past the buffer. The per-pixel estimator clamps to the array edge, so
            // those trailing pixels still read the final tone rather than throwing.
            int needSample = (int)Math.Round((lineStartSec + 0.98 * lineDurSec) * sampleRate);
            if (needSample > samples.Length - 2) break;

            // Re-align this line to its own 1200 Hz sync pulse.
            double cursor = lineStartSec + SyncSnapDelta(samples, sampleRate, elems, lineStartSec);

            var cR = new double[mode.Width];
            var cG = new double[mode.Width];
            var cB = new double[mode.Width];
            double cur = cursor;
            foreach (var el in elems)
            {
                if (!el.IsScan) { cur += el.Ms / 1000.0; continue; }
                double pixSec = (el.Ms / 1000.0) / mode.Width;
                for (int x = 0; x < mode.Width; x++)
                {
                    double startSec = cur + x * pixSec;
                    int a = (int)Math.Round((startSec + 0.15 * pixSec) * sampleRate);
                    int cnt = Math.Max(1, (int)Math.Round(0.70 * pixSec * sampleRate));
                    double val = SstvColor.ByteForFreq(SstvFreq.EstimateHz(samples, a, cnt, sampleRate));
                    switch (el.Channel)
                    {
                        case SstvChannel.Red: cR[x] = val; break;
                        case SstvChannel.Green: cG[x] = val; break;
                        case SstvChannel.Blue: cB[x] = val; break;
                        case SstvChannel.Y: yRow[x] = val; break;
                        case SstvChannel.Ry: ryEven[x] = val; break;
                        case SstvChannel.By: byOdd[x] = val; break;
                    }
                }
                cur += el.Ms / 1000.0;
            }

            if (!mode.IsColorYRyBy)
            {
                for (int x = 0; x < mode.Width; x++)
                    img.SetPixel(x, line, (int)Math.Round(cR[x]), (int)Math.Round(cG[x]), (int)Math.Round(cB[x]));
            }
            else if ((line & 1) == 0)
            {
                // Even line carries Y + R-Y; hold them until the odd line brings B-Y.
                Array.Copy(yRow, yPrev, mode.Width);
                Array.Copy(ryEven, ryPrev, mode.Width);
                haveRy = true;
            }
            else if (haveRy)
            {
                // Odd line carries Y + B-Y; fill both lines of the pair (shared R-Y/B-Y).
                for (int x = 0; x < mode.Width; x++)
                {
                    var (r0, g0, b0) = SstvColor.YRyByToRgb(yPrev[x], ryPrev[x], byOdd[x]);
                    img.SetPixel(x, line - 1, r0, g0, b0);
                    var (r1, g1, b1) = SstvColor.YRyByToRgb(yRow[x], ryPrev[x], byOdd[x]);
                    img.SetPixel(x, line, r1, g1, b1);
                }
            }

            decoded = line + 1;
            lineStartSec += lineDurSec; // advance nominally; each line snaps independently
        }

        return (img, decoded);
    }

    /// <summary>
    /// Find how far this line's actual 1200 Hz sync pulse sits from where nominal timing expects
    /// it, and return that correction (seconds). The sync's offset and duration are read from the
    /// mode's own element list, so this works for a line-leading sync (Martin/Robot) and a mid-line
    /// sync (Scottie) alike. The 1200 Hz sync is the only tone below 1350 Hz in any line (scan
    /// pixels are 1500–2300 Hz, porches 1500/1900 Hz), so its leading edge is the first sample in a
    /// small search window whose short-window frequency drops below 1350 Hz. Returns 0 if the line
    /// has no sync or none is found, and clamps the correction to the search window.
    /// </summary>
    private static double SyncSnapDelta(float[] x, int sampleRate,
        IReadOnlyList<SstvElement> elems, double lineStartSec)
    {
        double offset = 0;
        double syncDurSec = 0;
        bool found = false;
        foreach (var e in elems)
        {
            if (!e.IsScan && Math.Abs(e.Hz - 1200.0) < 1.0) { syncDurSec = e.Ms / 1000.0; found = true; break; }
            offset += e.Ms / 1000.0;
        }
        if (!found) return 0;

        double expectedStartSec = lineStartSec + offset;
        const double searchSec = 0.012;                 // ±12 ms (covers VIS granularity + drift)
        int step = Math.Max(1, (int)Math.Round(0.0005 * sampleRate)); // probe every 0.5 ms
        int probe = Math.Max(3, (int)Math.Round(0.002 * sampleRate)); // 2 ms estimate window

        int lo = (int)Math.Round((expectedStartSec - searchSec) * sampleRate);
        int hi = (int)Math.Round((expectedStartSec + searchSec) * sampleRate);
        if (lo < 1) lo = 1;
        if (hi + probe > x.Length - 2) hi = x.Length - 2 - probe;
        if (hi < lo) return 0;

        for (int s = lo; s <= hi; s += step)
        {
            double hz = SstvFreq.EstimateHz(x, s, probe, sampleRate);
            if (hz > 0 && hz < 1350.0)
            {
                double delta = s / (double)sampleRate - expectedStartSec;
                if (delta > searchSec) delta = searchSec;
                else if (delta < -searchSec) delta = -searchSec;
                return delta;
            }
        }
        return 0;
    }
}
