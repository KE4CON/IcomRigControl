using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace IcomRigControl.Services;

/// <summary>
/// A named one-click operating setup: a frequency + mode (and optionally an IF filter)
/// the operator can recall instantly — "40m FT8", "20m SSB DX", "2m FM calling". This is
/// an APP-SIDE favorite, distinct from the radio's own memory channels (Phase 4, which
/// write the radio's memory banks and tones): a profile just retunes the live VFO, takes
/// effect immediately, and never touches radio memory.
///
/// FilterNumber 0 means "leave the IF filter alone"; 1/2/3 apply FIL1/FIL2/FIL3 (the
/// radio's own configured filter widths). Persisted in AppSettings as a positional record
/// (same mechanism as ScheduledTask).
/// </summary>
public record OperatingProfile(string Name, long FrequencyHz, string Mode, int FilterNumber = 0, string Note = "");

/// <summary>
/// Pure helpers for operating profiles — naming, display formatting, and a small set of
/// starter examples. No radio or settings I/O here (the view-model owns persistence via
/// SettingsService and applies a profile through the Transceiver), so all of this is
/// unit-testable.
/// </summary>
public static class OperatingProfiles
{
    /// <summary>
    /// Returns <paramref name="desired"/> if it is free, otherwise appends " (2)", " (3)",
    /// … until unique (case-insensitive). A blank desired name becomes "Profile".
    /// </summary>
    public static string MakeUniqueName(IEnumerable<string> existing, string desired)
    {
        var taken = new HashSet<string>(
            existing.Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n.Trim()),
            StringComparer.OrdinalIgnoreCase);

        string baseName = string.IsNullOrWhiteSpace(desired) ? "Profile" : desired.Trim();
        if (!taken.Contains(baseName)) return baseName;

        for (int i = 2; ; i++)
        {
            string candidate = $"{baseName} ({i})";
            if (!taken.Contains(candidate)) return candidate;
        }
    }

    /// <summary>A frequency in MHz with three-group grouping, e.g. 14074000 → "14.074.000".</summary>
    public static string FormatFrequency(long hz)
    {
        // Whole hertz, zero-padded to at least MHz.kHz.Hz with dot separators.
        long mhz = hz / 1_000_000;
        long khz = (hz / 1_000) % 1_000;
        long rem = hz % 1_000;
        return $"{mhz}.{khz:000}.{rem:000}";
    }

    /// <summary>A one-line human description of a profile for the list UI.</summary>
    public static string Describe(OperatingProfile p)
    {
        string s = $"{FormatFrequency(p.FrequencyHz)} MHz  {p.Mode}";
        if (p.FilterNumber is >= 1 and <= 3) s += $"  FIL{p.FilterNumber}";
        if (!string.IsNullOrWhiteSpace(p.Note)) s += $"  — {p.Note.Trim()}";
        return s;
    }

    /// <summary>
    /// A few starter presets the user can add and then edit: the conventional FT8 dial
    /// frequencies (USB), which are fixed global constants. GROUNDED (never-guess) against
    /// the WSJT-X project's own conventional-frequency list — 40m 7.074, 20m 14.074,
    /// 15m 21.074, 10m 28.074 MHz, all USB. The user edits/adds/removes freely; these are
    /// only a convenient starting point, not a claim about band privileges in any region.
    /// </summary>
    public static IReadOnlyList<OperatingProfile> StarterFt8Presets() => new[]
    {
        new OperatingProfile("40m FT8", 7_074_000, "USB", 0, "FT8 dial frequency"),
        new OperatingProfile("20m FT8", 14_074_000, "USB", 0, "FT8 dial frequency"),
        new OperatingProfile("15m FT8", 21_074_000, "USB", 0, "FT8 dial frequency"),
        new OperatingProfile("10m FT8", 28_074_000, "USB", 0, "FT8 dial frequency"),
    };

    /// <summary>
    /// Parses a user-typed frequency into whole hertz, using an unambiguous rule: a value
    /// with a decimal point is MHz ("14.074" → 14,074,000), a dotted group form is the
    /// grouped display ("14.074.000" → 14,074,000), and a plain integer with no dot is
    /// taken as hertz ("14074000"). Returns null if it cannot be read. The UI hints MHz
    /// with a dot ("14.074"), which is how operators normally type it.
    /// </summary>
    public static long? ParseFrequencyHz(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        string t = text.Trim().Replace(" ", "");

        int dots = t.Count(c => c == '.');

        // Dotted group form "14.074.000" (two or more dots) → concatenate the groups → Hz.
        if (dots >= 2)
        {
            var parts = t.Split('.');
            if (!long.TryParse(string.Concat(parts), NumberStyles.None, CultureInfo.InvariantCulture, out long grouped))
                return null;
            return grouped;
        }

        // Single dot → a decimal number in MHz.
        if (dots == 1)
        {
            if (!double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out double mhz))
                return null;
            return (long)Math.Round(mhz * 1_000_000);
        }

        // No dot → a plain integer in hertz.
        return long.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out long hz) ? hz : null;
    }
}
