using System;
using System.Globalization;

namespace IcomRigControl.Services;

/// <summary>
/// The words under each knob, so a reading means something ("≈ 50 W", "center", "0.33 s") rather
/// than a bare number like "-50". Jim, 2026-12-24: "by adjusting this knob, am I actually going to
/// know what I am doing?"
///
/// NEVER-GUESS NOTE: Icom's CI-V references give the PBT and notch knobs only as 0-255 positions
/// (128 = center); they do not say how many Hz one step moves. So those readouts give the position
/// (center / left / right, out of 50), not Hz, until the scale is confirmed on a real radio (listed in
/// CLAUDE.md "Waiting on real hardware").
/// </summary>
public static class ControlReadouts
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>A center-zero knob shown as −50 … +50: "center", "left 12", "right 30".</summary>
    public static string CenteredPosition(double value)
    {
        long v = (long)Math.Round(value);
        if (v == 0) return "center";
        return v < 0 ? $"left {-v}" : $"right {v}";
    }

    /// <summary>RF power knob (0-100 %) as watts for the radio's rated power, e.g. "≈ 50 W".</summary>
    public static string PowerWatts(double percent, int ratedWatts)
    {
        double w = Math.Clamp(percent, 0, 100) * ratedWatts / 100.0;
        return "≈ " + w.ToString(w < 10 ? "0.#" : "0", Inv) + " W";
    }

    /// <summary>
    /// CW break-in delay, given in dot lengths (the radio's own unit), as seconds at the current key
    /// speed. One dot is 1.2 / wpm seconds (the standard PARIS timing). Example: 7.5 dots at 20 wpm = 0.45 s.
    /// </summary>
    public static string BreakInSeconds(double dots, double wpm)
    {
        if (wpm <= 0) return "";
        double s = dots * 1.2 / wpm;
        return "≈ " + s.ToString("0.00", Inv) + " s at " + Math.Round(wpm).ToString(Inv) + " wpm";
    }

    /// <summary>
    /// How wide the filter picture draws the passband, as a fraction of the picture, from the real
    /// filter width. The picture spans a fixed audio range per mode (SSB and CW 0-3.6 kHz, RTTY 2.7 kHz,
    /// AM 10 kHz) so a wider filter always looks wider. Returns null when the width is unknown or the
    /// mode has no width (FM, DV), so the caller keeps its nominal shape.
    /// </summary>
    public static double? PassbandFraction(string? mode, int? widthHz)
    {
        if (widthHz is not int hz || hz <= 0) return null;
        double span = (mode ?? "").Replace("-D", "") switch
        {
            "LSB" or "USB" or "CW" or "CW-R" => 3600,
            "RTTY" or "RTTY-R" => 2700,
            "AM" => 10000,
            _ => 0,
        };
        if (span <= 0) return null;
        return Math.Clamp(hz / span, 0.04, 0.95);
    }

    // ── Twin PBT (Jim, 2026-12-24: the width label stayed at the filter width while PBT narrowed it) ──
    // How far PBT moves the passband is not in Icom's CI-V references. This follows wfview (community,
    // GPL-3.0, src/receiverwidget.cpp, read 2026-12-24): a PBT value v (0..255, 128 = center) is a shift
    // of (v - 128) / 127 x the filter width, and the passband drawn is the overlap of two copies of the
    // filter, each moved by half its PBT's shift. So moving both together slides the passband without
    // narrowing it, and the two fully apart close it. Only ONE source gives this, so every figure from it
    // is shown as approximate ("≈") and is on the hardware check sheet; Hamlib gives no Hz for these radios.

    /// <summary>
    /// Where the two edges of the passband move, in units of HALF the filter width, for PBT 1 and
    /// PBT 2 given as -1..+1 (0 = center). Low edge moves by the larger shift, high edge by the smaller.
    /// </summary>
    public static (double Low, double High) PbtEdgeShifts(double pbt1, double pbt2)
    {
        double s1 = Math.Clamp(pbt1, -1, 1), s2 = Math.Clamp(pbt2, -1, 1);
        return (Math.Max(s1, s2), Math.Min(s1, s2));
    }

    /// <summary>The width that gets through the twin PBT, in Hz (never below 0).</summary>
    public static int PbtPassedHz(int filterWidthHz, double pbt1, double pbt2)
    {
        if (filterWidthHz <= 0) return 0;
        var (low, high) = PbtEdgeShifts(pbt1, pbt2);
        double passed = filterWidthHz * (1 - (low - high) / 2);
        return (int)Math.Max(0, Math.Round(passed / 50.0) * 50);   // wfview rounds PBT to 50 Hz
    }

    /// <summary>
    /// The words under the filter picture: the filter's width while PBT is centered (or both PBT knobs
    /// are moved together), otherwise roughly what gets through, with the filter's own width beside it.
    /// </summary>
    public static string PassbandCaption(int filterWidthHz, double pbt1, double pbt2)
    {
        int passed = PbtPassedHz(filterWidthHz, pbt1, pbt2);
        if (passed >= filterWidthHz) return $"{Khz(filterWidthHz)} wide";
        return $"≈ {Khz(passed)} getting through ({Khz(filterWidthHz)} filter)";
    }

    private static string Khz(int hz) => hz >= 1000
        ? (hz / 1000.0).ToString(hz % 100 == 0 ? "0.0" : "0.00", System.Globalization.CultureInfo.InvariantCulture) + " kHz"
        : hz.ToString(System.Globalization.CultureInfo.InvariantCulture) + " Hz";
}
