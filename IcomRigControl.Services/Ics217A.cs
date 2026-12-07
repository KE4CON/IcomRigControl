using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using IcomRigControl.RigModel;

namespace IcomRigControl.Services;

/// <summary>
/// The header block of an ICS 217A "Communications Resource Availability Worksheet" — the
/// incident details the Communications Unit fills in. Operator-supplied (never guessed),
/// the same discipline as the ICS 309 header and the Cabrillo contest id.
/// </summary>
public record Ics217AHeader(
    string IncidentName,
    string OperationalPeriod,
    string PreparedBy,
    DateTime PreparedUtc);

/// <summary>
/// One resource row of an ICS 217A worksheet, modeling the FEMA v3 columns one-for-one:
/// Channel Configuration · Channel Name/Trunked Radio System Talkgroup · Eligible Users ·
/// RX Freq (N or W) · RX Tone/NAC · TX Freq (N or W) · Tx Tone/NAC · Mode (A, D or M) ·
/// Remarks, with an optional Frequency Band grouping. Column set and the N/W + A/D/M
/// conventions are grounded on the official FEMA ICS Form 217A (v3) — read from the real
/// PDF, not assumed (project never-guess rule). Frequencies are stored in Hz; width is the
/// "N"/"W" (narrow/wide) designation; tone/NAC is kept as free text (it may be a CTCSS tone,
/// a DCS code, or a P25 NAC).
/// </summary>
public record Ics217AResource(
    string ChannelConfiguration,
    string ChannelName,
    string EligibleUsers,
    long? RxFrequencyHz,
    string RxWidth,
    string RxToneNac,
    long? TxFrequencyHz,
    string TxWidth,
    string TxToneNac,
    string Mode,
    string Remarks,
    string FrequencyBand = "");

/// <summary>Result of reading an ICS 217A file into resource rows: the rows, plus any warnings.</summary>
public record Ics217AImportResult(
    IReadOnlyList<Ics217AResource> Resources,
    IReadOnlyList<string> Warnings)
{
    public bool Any => Resources.Count > 0;
}

/// <summary>
/// Result of turning an ICS 217A worksheet into a go-kit bank for a specific radio: the bank
/// of channels the radio CAN use, and a list of resources that were left out with the reason
/// (a mode the radio can't operate, or a frequency outside its tuning range). The user asked
/// for exactly this — a master 217A may list DMR / P25 / StarCom / trunked resources that the
/// IC-7300 and IC-705 cannot do, so those must not be loaded into the radio.
/// </summary>
public record Ics217AToBankResult(GoKitBank Bank, IReadOnlyList<string> Skipped);

/// <summary>
/// The ICS 217A "Communications Resource Availability Worksheet" — the incident radio resource
/// guide. This is the bidirectional bridge to <see cref="GoKit"/> banks:
///
///   * EXPORT (go-kit bank → 217A): <see cref="FromBank"/> turns a bank's channels into 217A
///     resource rows; <see cref="ToText"/> / <see cref="ToCsv"/> render the worksheet to hand
///     to the Communications Unit.
///   * IMPORT (217A → go-kit bank): <see cref="Import"/> / <see cref="ImportCsv"/> read a
///     worksheet (CSV primary, fillable PDF best-effort) into resource rows — keeping EVERY
///     row, because the worksheet is the full incident reference. <see cref="ToBank"/> then
///     filters those rows down to what a given radio can actually use, reporting what it left
///     out and why, so an incompatible resource (DMR, P25, StarCom/trunked, an out-of-band
///     channel) is never loaded into a radio that can't operate it.
///
/// Pure and deterministic (no clock, disk or radio in the core — Import takes a path only as a
/// convenience). Column set + the N/W and A/D/M conventions are grounded on FEMA ICS Form 217A
/// (v3). CSV parsing, header normalization and frequency parsing reuse <see cref="Ics205Importer"/>
/// so a 217A and a 205 read numbers identically. Lines use "\r\n".
/// </summary>
public static class Ics217A
{
    // The worksheet's column headers, verbatim from the FEMA v3 form, left to right.
    private static readonly string[] CsvColumns =
    {
        "Frequency Band",
        "Channel Configuration",
        "Channel Name/Trunked Radio System Talkgroup",
        "Eligible Users",
        "RX Freq N or W",
        "RX Tone/NAC",
        "TX Freq N or W",
        "Tx Tone/NAC",
        "Mode (A, D or M)",
        "Remarks",
    };

    // ── Export: go-kit bank → 217A ────────────────────────────────────────────

    /// <summary>
    /// Turns a go-kit bank's channels into ICS 217A resource rows. A go-kit channel carries a
    /// working (RX) frequency, a mode, an optional CTCSS tone and a note — so TX freq/width and
    /// NAC are left blank (a go-kit channel is simplex-tune; split/offset lives on the radio).
    /// Mode maps to the 217A letter convention: DV (D-STAR) → "D" (digital), everything else on
    /// these radios is analog → "A".
    /// </summary>
    public static IReadOnlyList<Ics217AResource> FromBank(GoKitBank bank)
    {
        var rows = new List<Ics217AResource>();
        foreach (GoKitChannel c in bank.Channels)
        {
            bool dv = string.Equals(c.Mode, "DV", StringComparison.OrdinalIgnoreCase);
            string mode = dv ? "D" : "A";
            // Name the configuration "DV (D-STAR)" for a digital channel so the worksheet is
            // honest about which "D" it is, and so re-importing recognizes it as D-STAR (DV)
            // rather than a public-safety digital mode these radios can't do.
            string config = dv ? "DV (D-STAR)" : "Simplex";
            string tone = c.ToneHz is > 0
                ? c.ToneHz.Value.ToString("0.0", CultureInfo.InvariantCulture)
                : "";
            rows.Add(new Ics217AResource(
                ChannelConfiguration: config,
                ChannelName: c.Name ?? "",
                EligibleUsers: "",
                RxFrequencyHz: c.FrequencyHz,
                RxWidth: "",
                RxToneNac: tone,
                TxFrequencyHz: null,
                TxWidth: "",
                TxToneNac: "",
                Mode: mode,
                Remarks: (c.Note ?? "").Trim(),
                FrequencyBand: ""));
        }
        return rows;
    }

    /// <summary>A comma-separated ICS 217A: a header block, a blank line, the verbatim column row, then one row per resource. RFC-4180 quoting.</summary>
    public static string ToCsv(Ics217AHeader header, IEnumerable<Ics217AResource> resources)
    {
        var sb = new StringBuilder();
        void Line(string s) => sb.Append(s).Append("\r\n");
        void Field(string name, string value) => Line($"{Csv(name)},{Csv(value)}");

        Line(Csv("COMMUNICATIONS RESOURCE AVAILABILITY WORKSHEET (ICS 217A)"));
        Field("Incident Name", header.IncidentName);
        Field("Operational Period", header.OperationalPeriod);
        Field("Prepared by (Communications Unit)", header.PreparedBy);
        Field("Date/Time Prepared (UTC)", header.PreparedUtc.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture));
        Line("");
        Line(string.Join(",", CsvColumns.Select(Csv)));
        foreach (Ics217AResource r in resources)
            Line(string.Join(",", new[]
            {
                r.FrequencyBand ?? "",
                r.ChannelConfiguration ?? "",
                r.ChannelName ?? "",
                r.EligibleUsers ?? "",
                FreqWithWidth(r.RxFrequencyHz, r.RxWidth),
                r.RxToneNac ?? "",
                FreqWithWidth(r.TxFrequencyHz, r.TxWidth),
                r.TxToneNac ?? "",
                r.Mode ?? "",
                r.Remarks ?? "",
            }.Select(Csv)));
        return sb.ToString();
    }

    /// <summary>A fixed-width, printable ICS 217A worksheet: the header block, then the resource table with aligned columns. Lines use "\r\n".</summary>
    public static string ToText(Ics217AHeader header, IEnumerable<Ics217AResource> resources)
    {
        var sb = new StringBuilder();
        void Line(string s = "") => sb.Append(s).Append("\r\n");

        Line("COMMUNICATIONS RESOURCE AVAILABILITY WORKSHEET (ICS 217A)");
        Line();
        Line($"Incident Name:                     {header.IncidentName}");
        Line($"Operational Period:                {header.OperationalPeriod}");
        Line($"Prepared by (Communications Unit): {header.PreparedBy}");
        Line($"Date/Time Prepared (UTC):          {header.PreparedUtc:yyyy-MM-dd HHmm}");
        Line();

        const int wCfg = 12, wName = 22, wUsers = 14, wFreq = 15, wTone = 10, wMode = 6;
        string h =
            $"{"Config".PadRight(wCfg)}  {"Channel Name/Talkgroup".PadRight(wName)}  {"Eligible Users".PadRight(wUsers)}  " +
            $"{"RX Freq N/W".PadRight(wFreq)}  {"RX Tone".PadRight(wTone)}  {"TX Freq N/W".PadRight(wFreq)}  {"TX Tone".PadRight(wTone)}  {"Mode".PadRight(wMode)}  Remarks";
        Line(h);
        Line(new string('-', Math.Max(h.Length, 80)));
        foreach (Ics217AResource r in resources)
            Line(
                $"{Trunc(r.ChannelConfiguration, wCfg).PadRight(wCfg)}  {Trunc(r.ChannelName, wName).PadRight(wName)}  " +
                $"{Trunc(r.EligibleUsers, wUsers).PadRight(wUsers)}  {FreqWithWidth(r.RxFrequencyHz, r.RxWidth).PadRight(wFreq)}  " +
                $"{Trunc(r.RxToneNac, wTone).PadRight(wTone)}  {FreqWithWidth(r.TxFrequencyHz, r.TxWidth).PadRight(wFreq)}  " +
                $"{Trunc(r.TxToneNac, wTone).PadRight(wTone)}  {Trunc(r.Mode, wMode).PadRight(wMode)}  {(r.Remarks ?? "").Trim()}");
        Line();
        Line($"{resources.Count()} resource(s). Frequencies in MHz; N = narrowband, W = wideband. " +
             "Mode: A = analog, D = digital, M = mixed.");
        return sb.ToString();
    }

    // ── Import: 217A file → resource rows (keeps every row) ───────────────────

    /// <summary>Import by file path, choosing CSV or fillable PDF by extension. Never throws.</summary>
    public static Ics217AImportResult Import(string filePath)
    {
        try
        {
            string ext = Path.GetExtension(filePath).ToLowerInvariant();
            if (ext == ".pdf")
            {
                var warnings = new List<string>();
                var rows = Ics205PdfReader.ReadRows(filePath, warnings);
                if (rows.Count == 0)
                {
                    warnings.Add("No fillable ICS-217A form fields could be read from this PDF. " +
                                 "It may be scanned or flattened — please export the worksheet as CSV instead.");
                    return new Ics217AImportResult(Array.Empty<Ics217AResource>(), warnings);
                }
                var mapped = MapRows(rows);
                warnings.AddRange(mapped.Warnings);
                return new Ics217AImportResult(mapped.Resources, warnings);
            }
            using var reader = new StreamReader(filePath);
            return ImportCsv(reader);
        }
        catch (Exception ex)
        {
            return new Ics217AImportResult(Array.Empty<Ics217AResource>(),
                new[] { $"Could not read '{Path.GetFileName(filePath)}': {ex.Message}" });
        }
    }

    /// <summary>Parse a 217A from delimited text (CSV/TSV). Never throws.</summary>
    public static Ics217AImportResult ImportCsv(TextReader reader)
    {
        var records = Ics205Importer.ParseDelimited(reader);
        if (records.Count == 0)
            return new Ics217AImportResult(Array.Empty<Ics217AResource>(),
                new[] { "The file was empty — no rows to import." });

        // Find the header row: the first row that carries a recognizable 217A column.
        int headerRow = -1;
        Dictionary<string, int>? colIndex = null;
        for (int i = 0; i < records.Count; i++)
        {
            var map = new Dictionary<string, int>();
            for (int c = 0; c < records[i].Count; c++)
            {
                string key = Ics205Importer.Normalize(records[i][c]);
                if (key.Length > 0 && !map.ContainsKey(key)) map[key] = c;
            }
            if (map.Keys.Any(IsKnownColumn)) { headerRow = i; colIndex = map; break; }
        }

        if (headerRow < 0 || colIndex is null)
            return new Ics217AImportResult(Array.Empty<Ics217AResource>(),
                new[] { "No recognizable ICS-217A columns found. Expected columns like " +
                        "Channel Name, RX Freq, Mode. See the User Manual for the CSV template." });

        var rows = new List<IReadOnlyDictionary<string, string>>();
        for (int r = headerRow + 1; r < records.Count; r++)
        {
            var cells = records[r];
            if (cells.All(string.IsNullOrWhiteSpace)) continue;
            var row = new Dictionary<string, string>();
            foreach (var (key, idx) in colIndex)
                row[key] = idx < cells.Count ? cells[idx].Trim() : string.Empty;
            rows.Add(row);
        }

        return MapRows(rows);
    }

    /// Maps already-parsed rows (column-key → value, keys Normalize()d) into 217A resources.
    internal static Ics217AImportResult MapRows(IEnumerable<IReadOnlyDictionary<string, string>> rows)
    {
        var resources = new List<Ics217AResource>();
        var warnings = new List<string>();

        foreach (var row in rows)
        {
            var (rxHz, rxWidth) = SplitFreqWidth(Get(row, Columns.RxFrequency));
            var (txHz, txWidth) = SplitFreqWidth(Get(row, Columns.TxFrequency));

            string name = FirstNonEmpty(Get(row, Columns.ChannelName), Get(row, Columns.Assignment));
            string config = Get(row, Columns.Configuration);
            // A worksheet row with neither a name nor any frequency is blank filler — skip quietly.
            if (string.IsNullOrWhiteSpace(name) && rxHz is null && txHz is null) continue;

            resources.Add(new Ics217AResource(
                ChannelConfiguration: config,
                ChannelName: name,
                EligibleUsers: Get(row, Columns.EligibleUsers),
                RxFrequencyHz: rxHz,
                RxWidth: rxWidth,
                RxToneNac: Get(row, Columns.RxTone),
                TxFrequencyHz: txHz,
                TxWidth: txWidth,
                TxToneNac: Get(row, Columns.TxTone),
                Mode: Get(row, Columns.Mode),
                Remarks: Get(row, Columns.Remarks),
                FrequencyBand: Get(row, Columns.FrequencyBand)));
        }

        if (resources.Count == 0) warnings.Add("No resources were found to import.");
        return new Ics217AImportResult(resources, warnings);
    }

    // ── 217A resources → go-kit bank, FILTERED for a specific radio ───────────

    /// <summary>
    /// Builds a go-kit bank from 217A resources, keeping only the channels the given radio can
    /// actually use. A resource is LEFT OUT (with a reason) when its mode is one the radio can't
    /// operate (DMR, P25, StarCom/trunked, NXDN, and — on a non-705 — D-STAR), or when its RX
    /// frequency is outside the radio's tuning range (e.g. a 2 m channel on the HF-only IC-7300,
    /// or an 800 MHz channel on either). This is the guard the user asked for: an incompatible
    /// resource from a master worksheet never gets loaded into a radio that can't do it.
    /// </summary>
    public static Ics217AToBankResult ToBank(string bankName, IEnumerable<Ics217AResource> resources, RadioModel model)
    {
        var bank = new GoKitBank(string.IsNullOrWhiteSpace(bankName) ? "ICS 217A" : bankName.Trim());
        var skipped = new List<string>();
        var (minHz, maxHz) = BandPlan.CoverageHz(model);
        string radio = BandPlan.DisplayName(model);

        foreach (Ics217AResource r in resources)
        {
            string label = FirstNonEmpty(r.ChannelName,
                r.RxFrequencyHz is { } f ? FormatMhz4(f) : "", "(unnamed)");

            if (r.RxFrequencyHz is not { } rxHz)
            {
                // No tunable RX frequency — a trunked talkgroup or an incomplete row.
                skipped.Add($"{label}: no receive frequency (a trunked talkgroup or blank row) — not loaded.");
                continue;
            }

            var (mode, reason) = ClassifyMode(r, model);
            if (mode is null)
            {
                skipped.Add($"{label}: {reason} — not loaded ({radio} can't operate it).");
                continue;
            }

            if (rxHz < minHz || rxHz > maxHz)
            {
                skipped.Add($"{label}: {FormatMhz4(rxHz)} MHz is outside the {radio}'s tuning range — not loaded.");
                continue;
            }

            double? tone = ParseCtcss(r.RxToneNac);
            string note = FirstNonEmpty(r.Remarks, r.EligibleUsers);
            bank.Channels.Add(new GoKitChannel(label, rxHz, mode, tone, note));
        }

        return new Ics217AToBankResult(bank, skipped);
    }

    /// <summary>
    /// Resolves a 217A resource to a radio mode string the given radio supports, or (null, reason)
    /// when the radio can't operate it. The decision scans the Mode letter AND the free text
    /// (config/name/remarks/users), because a master worksheet usually names "DMR"/"P25"/"StarCom"
    /// in the name or remarks rather than only in the Mode column.
    /// </summary>
    internal static (string? Mode, string Reason) ClassifyMode(Ics217AResource r, RadioModel model)
    {
        bool is705 = model == RadioModel.IC705;
        string text = string.Join(" ", new[] { r.Mode, r.ChannelConfiguration, r.ChannelName, r.Remarks, r.EligibleUsers })
            .ToLowerInvariant();

        // Public-safety / trunked digital these radios cannot do (StarCom21 is a P25 system).
        string[] unsupportedTech = { "dmr", "mototrbo", "p25", "p-25", "apco", "nxdn", "tetra", "starcom", "c4fm", "fusion", " ysf", "trunk" };
        bool mentionsDStar = text.Contains("d-star") || text.Contains("dstar") || text.Contains("d star")
                             || System.Text.RegularExpressions.Regex.IsMatch(text, @"\bdv\b");
        foreach (var tech in unsupportedTech)
            if (text.Contains(tech))
                return (null, $"'{tech.Trim().ToUpperInvariant()}' is a digital/trunked mode");

        // An explicitly named amateur mode in the Mode column wins.
        string m = (r.Mode ?? "").Trim().ToUpperInvariant();
        string[] known = { "LSB", "USB", "AM", "CW", "CW-R", "RTTY", "RTTY-R", "FM", "DV" };
        if (m is "FMN" or "NFM") m = "FM";
        if (known.Contains(m))
        {
            if (m == "DV" && !is705) return (null, "D-STAR (DV) is IC-705 only");
            return (m, "");
        }

        // The A/D/M letter convention.
        switch (m)
        {
            case "A":        // analog voice
            case "M":        // mixed → treat as analog FM for our purposes
                return ("FM", "");
            case "D":        // digital: D-STAR on a 705 if the text says so, else unsupported
                if (mentionsDStar && is705) return ("DV", "");
                if (mentionsDStar && !is705) return (null, "D-STAR (DV) is IC-705 only");
                return (null, "digital (D) is a public-safety digital mode");
        }

        // No mode letter at all: D-STAR text on a 705 → DV; otherwise default to FM (analog).
        if (mentionsDStar) return is705 ? ("DV", "") : (null, "D-STAR (DV) is IC-705 only");
        return ("FM", "");
    }

    // ── Column name matching (normalized keys) ────────────────────────────────

    internal static class Columns
    {
        public static readonly string[] FrequencyBand = { "frequencyband", "band", "pg", "pgno", "page", "pagenumber" };
        public static readonly string[] Configuration = { "channelconfiguration", "configuration", "config", "channelconfig" };
        public static readonly string[] ChannelName   = { "channelnametrunkedradiosystemtalkgroup", "channelnametalkgroup", "channelname", "name", "talkgroup" };
        public static readonly string[] Assignment    = { "assignment", "function", "assign" };
        public static readonly string[] EligibleUsers = { "eligibleusers", "users", "eligible" };
        public static readonly string[] RxFrequency   = { "rxfreqnorw", "rxfrequencynorw", "rxfrequency", "rxfreq", "rx", "receivefrequency", "frequency", "freq" };
        public static readonly string[] RxTone        = { "rxtonenac", "rxtone", "receivetone", "tone" };
        public static readonly string[] TxFrequency   = { "txfreqnorw", "txfrequencynorw", "txfrequency", "txfreq", "tx", "transmitfrequency" };
        public static readonly string[] TxTone        = { "txtonenac", "txtone", "transmittone" };
        public static readonly string[] Mode          = { "modeadorm", "modeadm", "mode" };
        public static readonly string[] Remarks       = { "remarks", "remark", "comment", "comments", "notes" };

        public static readonly string[][] All =
            { FrequencyBand, Configuration, ChannelName, Assignment, EligibleUsers, RxFrequency, RxTone, TxFrequency, TxTone, Mode, Remarks };
    }

    private static bool IsKnownColumn(string normalizedKey) =>
        Columns.All.Any(set => set.Contains(normalizedKey));

    private static string Get(IReadOnlyDictionary<string, string> row, string[] aliases)
    {
        foreach (var a in aliases)
            if (row.TryGetValue(a, out var v) && !string.IsNullOrWhiteSpace(v))
                return v.Trim();
        return string.Empty;
    }

    // ── Frequency / tone helpers ──────────────────────────────────────────────

    /// Splits a 217A frequency cell ("146.5200 N") into (Hz, width). Width is the trailing
    /// N/W letter when present, else "". Hz parsing reuses the 205 importer (MHz or raw Hz).
    internal static (long? Hz, string Width) SplitFreqWidth(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return (null, "");
        string t = raw.Trim();
        string width = "";
        // Trailing width letter (allow a space before it).
        char last = char.ToUpperInvariant(t[^1]);
        if (last is 'N' or 'W') width = last.ToString();
        long? hz = Ics205Importer.TryParseFrequencyHz(t);
        return (hz, hz is null ? "" : width);
    }

    /// Formats Hz as MHz with the 217A's four-decimal convention, e.g. 146520000 → "146.5200".
    internal static string FormatMhz4(long hz) =>
        (hz / 1_000_000.0).ToString("0.0000", CultureInfo.InvariantCulture);

    private static string FreqWithWidth(long? hz, string width)
    {
        if (hz is not { } v) return "";
        string w = string.IsNullOrWhiteSpace(width) ? "" : " " + width.Trim().ToUpperInvariant();
        return FormatMhz4(v) + w;
    }

    /// Parses a CTCSS tone (e.g. "100.0", "156.7 Hz") to Hz. DCS codes and P25 NAC values are
    /// NOT CTCSS, so they return null (they're carried on the worksheet, not as a go-kit tone).
    internal static double? ParseCtcss(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        string t = raw.Trim();
        if (t.StartsWith("D", StringComparison.OrdinalIgnoreCase)
            || t.Contains("DPL", StringComparison.OrdinalIgnoreCase)
            || t.Contains("DCS", StringComparison.OrdinalIgnoreCase)
            || t.Contains("NAC", StringComparison.OrdinalIgnoreCase))
            return null;
        var sb = new StringBuilder();
        bool seenDot = false;
        foreach (char c in t)
        {
            if (char.IsDigit(c)) sb.Append(c);
            else if (c == '.' && !seenDot) { sb.Append(c); seenDot = true; }
            else if (sb.Length > 0) break;
        }
        if (sb.Length == 0) return null;
        return double.TryParse(sb.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && v > 0
            ? v : null;
    }

    private static string FirstNonEmpty(params string[] values) =>
        values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim() ?? string.Empty;

    private static string Trunc(string? s, int max) { s ??= ""; return s.Length <= max ? s : s[..max]; }

    private static string Csv(string? value)
    {
        value ??= "";
        if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }
}
