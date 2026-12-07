using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace IcomRigControl.Services;

/// <summary>
/// One channel in a go-kit bank: a named frequency + mode the operator recalls in the field,
/// with an optional CTCSS tone (for FM repeaters) and a note. This is reference/recall data —
/// applying it retunes the live VFO; it does not write the radio's memory banks (that is the
/// Memory editor's job, which carries the hardware-persistence caveat). ToneHz is shown as a
/// reminder of the repeater tone to set; it is not transmitted by applying the channel.
/// </summary>
public record GoKitChannel(string Name, long FrequencyHz, string Mode, double? ToneHz = null, string Note = "");

/// <summary>
/// A named, portable set of go-kit channels for one deployment or role — "County ARES",
/// "SKYWARN", "Field Day", "Home." A bank can be exported to a file and imported on another
/// machine (or shared across a club), which is its point: group the frequencies for a job and
/// carry them as one unit. Persisted in AppSettings; the channel list is mutable so the
/// view-model can edit a bank in place.
/// </summary>
public record GoKitBank(string Name, string Notes = "")
{
    public List<GoKitChannel> Channels { get; set; } = new();
}

/// <summary>
/// Pure helpers for go-kit banks — channel description, a printable/CSV bank listing, and
/// JSON export/import of a single bank for sharing or backup. No radio or settings I/O here
/// (the view-model owns persistence via SettingsService and applies a channel through the
/// Transceiver), so all of this is unit-testable. Frequency parsing/formatting and unique
/// naming reuse <see cref="OperatingProfiles"/> so a go-kit channel and an operating profile
/// behave identically. Lines use "\r\n".
/// </summary>
public static class GoKit
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    /// <summary>A one-line description of a channel for the list UI, e.g. "146.520.000 MHz  FM  PL 100.0  — calling".</summary>
    public static string DescribeChannel(GoKitChannel c)
    {
        var sb = new StringBuilder();
        sb.Append(OperatingProfiles.FormatFrequency(c.FrequencyHz)).Append(" MHz  ").Append(c.Mode);
        if (c.ToneHz is > 0) sb.Append("  PL ").Append(c.ToneHz.Value.ToString("0.0", CultureInfo.InvariantCulture));
        if (!string.IsNullOrWhiteSpace(c.Note)) sb.Append("  — ").Append(c.Note.Trim());
        return sb.ToString();
    }

    /// <summary>A printable listing of a bank: its name, notes, and a numbered channel table.</summary>
    public static string ToText(GoKitBank bank)
    {
        var sb = new StringBuilder();
        void Line(string s = "") => sb.Append(s).Append("\r\n");

        Line("GO-KIT BANK: " + bank.Name);
        if (!string.IsNullOrWhiteSpace(bank.Notes))
        {
            Line();
            foreach (var l in SplitLines(bank.Notes)) Line(l);
        }
        Line();
        const int wName = 22, wFreq = 16, wMode = 8;
        string h = $"{"Name".PadRight(wName)}  {"Frequency".PadRight(wFreq)}  {"Mode".PadRight(wMode)}  Tone / note";
        Line(h);
        Line(new string('-', Math.Max(h.Length, 60)));
        foreach (GoKitChannel c in bank.Channels)
        {
            string tone = c.ToneHz is > 0 ? "PL " + c.ToneHz.Value.ToString("0.0", CultureInfo.InvariantCulture) : "";
            string extra = string.Join("  ", new[] { tone, (c.Note ?? "").Trim() }.Where(s => s.Length > 0));
            Line($"{Trunc(c.Name, wName).PadRight(wName)}  {(OperatingProfiles.FormatFrequency(c.FrequencyHz) + " MHz").PadRight(wFreq)}  {Trunc(c.Mode, wMode).PadRight(wMode)}  {extra}");
        }
        Line();
        Line($"{bank.Channels.Count} channel(s)");
        return sb.ToString();
    }

    /// <summary>A comma-separated bank listing: a header line, then one row per channel. RFC-4180-style quoting.</summary>
    public static string ToCsv(GoKitBank bank)
    {
        var sb = new StringBuilder();
        void Line(string s) => sb.Append(s).Append("\r\n");

        Line(Csv("GO-KIT BANK") + "," + Csv(bank.Name));
        if (!string.IsNullOrWhiteSpace(bank.Notes)) Line(Csv("Notes") + "," + Csv(bank.Notes));
        Line("");
        Line(string.Join(",", new[] { "Name", "Frequency MHz", "Mode", "Tone Hz", "Note" }.Select(Csv)));
        foreach (GoKitChannel c in bank.Channels)
            Line(string.Join(",", new[]
            {
                c.Name ?? "",
                OperatingProfiles.FormatFrequency(c.FrequencyHz),
                c.Mode ?? "",
                c.ToneHz is > 0 ? c.ToneHz.Value.ToString("0.0", CultureInfo.InvariantCulture) : "",
                (c.Note ?? "").Trim(),
            }.Select(Csv)));
        return sb.ToString();
    }

    /// <summary>Serializes a single bank to indented JSON for sharing or backup.</summary>
    public static string ToJson(GoKitBank bank) => JsonSerializer.Serialize(bank, JsonOpts);

    /// <summary>
    /// Parses a bank from JSON (the inverse of <see cref="ToJson"/>). Returns null if the text
    /// is not a usable bank (bad JSON, or no name and no channels) — never throws.
    /// </summary>
    public static GoKitBank? FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            var bank = JsonSerializer.Deserialize<GoKitBank>(json);
            if (bank is null) return null;
            bank.Channels ??= new List<GoKitChannel>();
            if (string.IsNullOrWhiteSpace(bank.Name) && bank.Channels.Count == 0) return null;
            return bank;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static IEnumerable<string> SplitLines(string? block)
        => (block ?? "").Replace("\r\n", "\n").Split('\n').Select(l => l.TrimEnd()).Where(l => l.Length > 0);

    private static string Trunc(string? s, int max) { s ??= ""; return s.Length <= max ? s : s[..max]; }

    private static string Csv(string? value)
    {
        value ??= "";
        if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }
}
