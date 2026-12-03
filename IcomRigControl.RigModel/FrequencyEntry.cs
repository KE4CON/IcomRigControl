using System;
using System.Globalization;

namespace IcomRigControl.RigModel;

/// <summary>
/// Turns a user-typed frequency into Hz, forgiving the unit so trailing zeros and
/// a wrong digit count can't produce a bad frequency, while still respecting what
/// the user obviously meant.
///
/// A number WITH a decimal point is read as megahertz — that's how hams write and
/// say frequencies ("14.074", "146.52"), and nobody types a decimal to mean Hz or
/// kHz. So "14.074", "14.0740" and "14.074000" all mean 14.074 MHz, and a VHF
/// frequency typed on an HF-only radio ("146.52" on an IC-7300) is correctly
/// rejected rather than silently reinterpreted.
///
/// A plain INTEGER is tried as Hz first (a full "14074000"), then as MHz (a bare
/// "14" or "144"), then as kHz ("14074" → 14.074 MHz), and the first interpretation
/// that lands within the radio's coverage wins. Commas, spaces and underscores are
/// ignored.
/// </summary>
public static class FrequencyEntry
{
    /// <summary>
    /// Parse <paramref name="text"/> into Hz, choosing the unit so the result falls
    /// within [<paramref name="minHz"/>, <paramref name="maxHz"/>] (the radio's
    /// coverage, from <see cref="BandPlan.CoverageHz"/>). A value with a decimal
    /// point is megahertz; a plain integer is tried as Hz, then MHz, then kHz.
    /// Returns null if the text isn't a positive number or no interpretation is in
    /// range.
    /// </summary>
    public static long? ParseToHz(string? text, long minHz, long maxHz)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        var cleaned = text.Trim()
            .Replace(",", string.Empty)
            .Replace(" ", string.Empty)
            .Replace("_", string.Empty);

        if (!double.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out double v))
            return null;
        if (v <= 0 || double.IsNaN(v) || double.IsInfinity(v))
            return null;

        bool InRange(long hz) => hz >= minHz && hz <= maxHz;

        // A decimal point unambiguously means megahertz — never fall back to
        // kHz/Hz for it, so "146.52" on an HF-only radio is rejected, not mangled.
        if (cleaned.Contains('.'))
        {
            long mhz = (long)Math.Round(v * 1_000_000.0);
            return InRange(mhz) ? mhz : (long?)null;
        }

        // A plain integer: Hz (full number), then MHz (bare "14"/"144"), then kHz.
        long asHz = (long)Math.Round(v);
        long asMhz = (long)Math.Round(v * 1_000_000.0);
        long asKhz = (long)Math.Round(v * 1_000.0);

        foreach (long hz in new[] { asHz, asMhz, asKhz })
            if (InRange(hz))
                return hz;

        return null;
    }
}
