namespace IcomRigControl.CivEngine;

/// <summary>
/// The spectrum-scope display mode, as reported in field ④ of the command 27 00
/// waveform-data frame (IC-705 / IC-7300 CI-V reference p.26).
/// </summary>
public enum ScopeDisplayMode
{
    /// Center mode: the display is centred on the operating frequency, span kHz wide.
    Center = 0x00,
    /// Fixed mode: the display covers a fixed band between two edge frequencies.
    Fixed = 0x01,
    /// Scroll-C: like Center, but the display scrolls with the frequency.
    ScrollCenter = 0x02,
    /// Scroll-F: like Fixed, but the display scrolls.
    ScrollFixed = 0x03,
}

/// <summary>
/// The live geometry of the spectrum scope, derived from the command 27 00
/// waveform-data header. In Center/Scroll-C modes the radio reports a centre
/// frequency and a span; in Fixed/Scroll-F modes it reports a lower and a higher
/// edge frequency. Both are normalised here to a centre + full-width span (so the
/// existing WaterfallFrequencyMapper works unchanged) AND the raw edges.
/// </summary>
/// <param name="Mode">The scope display mode (field ④).</param>
/// <param name="CenterHz">Centre of the display, in Hz.</param>
/// <param name="SpanHz">Full display width (low edge to high edge), in Hz.</param>
/// <param name="LowerEdgeHz">Low edge frequency, in Hz.</param>
/// <param name="HigherEdgeHz">High edge frequency, in Hz.</param>
public record ScopeGeometry(
    ScopeDisplayMode Mode,
    long CenterHz,
    long SpanHz,
    long LowerEdgeHz,
    long HigherEdgeHz);

/// <summary>
/// Parses a command 27 00 "Scope waveform data" payload (the bytes after the
/// 27 00 command/sub-command, before the trailing FD). The frame layout is
/// grounded byte-for-byte on the IC-705 / IC-7300(MK2) CI-V reference p.26
/// "Command formats · Scope waveform data", NOT assumed:
///   ① Selected/Unselected VFO (1 byte, 00 = selected, fixed)
///   ② Order of division data (current), 01~11
///   ③ Division number (maximum): 01 = LAN (one frame), 11 = USB (11 segments)
///   ④ Spectrum scope mode (00=Center, 01=Fixed, 02=Scroll-C, 03=Scroll-F)  -- division 01 only
///   ⑤ Waveform information (10 bytes): Center → 5-byte centre + 5-byte span;
///        Fixed/Scroll → 5-byte lower edge + 5-byte higher edge              -- division 01 only
///   ⑥ Out-of-range (1 byte, 00=in range, 01=out of range)                   -- division 01 only
///   ⑦ Waveform data points (0~160 each), present on LAN frame + divisions 2+
/// Only the division-01 frame carries the geometry (①..⑥). This project reads the
/// scope over USB/serial but requests the LAN-style single frame in demo/test and
/// supports both. Frames that do not match the structured signature (e.g. a bare
/// raw point buffer) are treated as legacy raw: all bytes are data points and no
/// geometry is reported.
/// </summary>
public static class ScopeWaveform
{
    /// <summary>
    /// Parse a 27 00 payload into (optional) geometry and the waveform data points.
    /// Returns the data points always; <paramref name="geometry"/> is non-null only
    /// when the payload is the structured division-01 header frame.
    /// </summary>
    public static int[] Parse(ReadOnlySpan<byte> payload, out ScopeGeometry? geometry)
    {
        geometry = null;

        if (IsDivisionOneHeader(payload))
        {
            geometry = ParseGeometry(payload);
            // LAN single frame (max division 01) carries the points after the
            // 15-byte header; a USB division-01 frame is header-only.
            bool lan = payload[2] == 0x01;
            if (lan && payload.Length > 15)
                return ToPoints(payload.Slice(15));
            return System.Array.Empty<int>();
        }

        if (IsLaterDivision(payload))
        {
            // Divisions 2..11 carry ①②③ (3 bytes) then the data points.
            return ToPoints(payload.Slice(3));
        }

        // Legacy / raw frame (e.g. the demo or a test vector with no header):
        // every byte is a data point.
        return ToPoints(payload);
    }

    /// True if the payload is the structured division-01 header frame (the one
    /// carrying the scope mode + centre/span or edge frequencies).
    public static bool IsDivisionOneHeader(ReadOnlySpan<byte> payload)
    {
        if (payload.Length < 15) return false;
        if (payload[0] != 0x00) return false;              // ① selected VFO, fixed 00
        if (payload[1] != 0x01) return false;              // ② current division == 01
        if (payload[2] != 0x01 && payload[2] != 0x11) return false; // ③ max division
        if (payload[3] > 0x03) return false;               // ④ mode 00..03
        return true;
    }

    private static bool IsLaterDivision(ReadOnlySpan<byte> payload)
    {
        if (payload.Length < 4) return false;
        if (payload[0] != 0x00) return false;              // ① selected VFO
        if (payload[1] < 0x02 || payload[1] > 0x11) return false; // ② current 02..11
        if (payload[2] != 0x01 && payload[2] != 0x11) return false; // ③ max division
        return true;
    }

    private static ScopeGeometry ParseGeometry(ReadOnlySpan<byte> payload)
    {
        var mode = (ScopeDisplayMode)payload[3];
        var first = payload.Slice(4, 5);
        var second = payload.Slice(9, 5);

        if (mode == ScopeDisplayMode.Center || mode == ScopeDisplayMode.ScrollCenter)
        {
            long center = BcdCodec.DecodeFrequency(first);
            long halfSpan = BcdCodec.DecodeFrequency(second); // the ②~⑥ span value = ± half-span
            long span = halfSpan * 2;
            long lower = center - span / 2;
            long higher = center + span / 2;
            return new ScopeGeometry(mode, center, span, lower, higher);
        }
        else
        {
            long lower = BcdCodec.DecodeScopeEdgeFrequency(first);
            long higher = BcdCodec.DecodeScopeEdgeFrequency(second);
            long span = higher - lower;
            long center = lower + span / 2;
            return new ScopeGeometry(mode, center, span, lower, higher);
        }
    }

    private static int[] ToPoints(ReadOnlySpan<byte> points)
    {
        var result = new int[points.Length];
        for (int i = 0; i < points.Length; i++) result[i] = points[i];
        return result;
    }
}
