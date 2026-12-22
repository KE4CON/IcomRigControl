namespace IcomRigControl.CivEngine;

/// <summary>Which width table a mode uses for command 1A 03 (IF filter width).</summary>
public enum FilterWidthKind
{
    /// FM, WFM and DV: the radio's command table lists no width for these modes, so no width is sent.
    None,
    /// SSB and CW (data modes are SSB): 50-500 Hz in 50 Hz steps, then 600-3600 Hz in 100 Hz steps.
    SsbCw,
    /// RTTY: 50-500 Hz in 50 Hz steps, then 600-2700 Hz in 100 Hz steps.
    Rtty,
    /// AM: 200 Hz-10.0 kHz in 200 Hz steps.
    Am,
}

/// <summary>
/// The width of the selected IF filter, command 1A 03 (one BCD data byte, an index into the
/// table below). Grounded on the IC-705 CI-V Reference, "IF filter width settings", p.19
/// (rendered and read 2026-12-21):
///   SSB/CW/RTTY data 0-9 = 50-500 Hz (50 Hz); SSB/CW 10-40 = 600 Hz-3.6 kHz (100 Hz);
///   RTTY 10-31 = 600 Hz-2.7 kHz (100 Hz); AM 0-49 = 200 Hz-10.0 kHz (200 Hz).
/// Cross-checked against two community sources that agree on every index: Hamlib icom.c
/// (icom_set_dsp_flt / filtericom[]) and wfview icomcommander.cpp (makeFilterWidth, RTTY capped at 31);
/// wfview's IC-7300 and IC-7300MK2 rig files list the same 1A 03 command. The IC-7300 and MK2 tables are
/// therefore community-sourced until checked against their own references (see CLAUDE.md, Waiting on
/// real hardware). The command sets the width of whichever filter (FIL1/2/3) is selected.
/// </summary>
public static class FilterWidth
{
    /// The widths, in Hz, that a mode offers, in index order (index 0 first). Empty for <see cref="FilterWidthKind.None"/>.
    public static int[] Steps(FilterWidthKind kind)
    {
        int count = MaxIndex(kind) + 1;
        var steps = new int[count];
        for (int i = 0; i < count; i++) steps[i] = IndexToHz(i, kind);
        return steps;
    }

    /// The highest valid index for a mode, or -1 when the mode has no width.
    public static int MaxIndex(FilterWidthKind kind) => kind switch
    {
        FilterWidthKind.SsbCw => 40,
        FilterWidthKind.Rtty => 31,
        FilterWidthKind.Am => 49,
        _ => -1,
    };

    /// The width in Hz for a table index (clamped to the mode's range). 0 when the mode has no width.
    public static int IndexToHz(int index, FilterWidthKind kind)
    {
        int max = MaxIndex(kind);
        if (max < 0) return 0;
        index = Math.Clamp(index, 0, max);
        if (kind == FilterWidthKind.Am) return (index + 1) * 200;
        return index <= 9 ? (index + 1) * 50 : 600 + (index - 10) * 100;
    }

    /// The table index nearest to a width in Hz (ties go to the narrower width), clamped to the mode's range.
    /// -1 when the mode has no width.
    public static int HzToIndex(int hz, FilterWidthKind kind)
    {
        int max = MaxIndex(kind);
        if (max < 0) return -1;
        int best = 0, bestDiff = int.MaxValue;
        for (int i = 0; i <= max; i++)
        {
            int diff = Math.Abs(IndexToHz(i, kind) - hz);
            if (diff < bestDiff) { best = i; bestDiff = diff; }
        }
        return best;
    }

    /// The one data byte for an index: two BCD digits (e.g. 40 -> 0x40, 9 -> 0x09).
    public static byte EncodeIndex(int index)
    {
        index = Math.Clamp(index, 0, 99);
        return (byte)(((index / 10) << 4) | (index % 10));
    }

    /// The index from the reply's data byte (mirror of <see cref="EncodeIndex"/>).
    public static int DecodeIndex(byte bcd) => ((bcd >> 4) & 0x0F) * 10 + (bcd & 0x0F);

    /// A short label for a width: "500 Hz", "2.4 kHz", "10.0 kHz".
    public static string Label(int hz) =>
        hz < 1000 ? $"{hz} Hz" : (hz / 1000.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " kHz";
}
