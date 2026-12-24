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
}
