using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace IcomRigControl.Services;

/// <summary>
/// How a check-in is prioritized on a directed net, lowest to highest. The net control
/// operator (NCO) clears Emergency and Priority traffic first. "Welfare" is the standard
/// EMCOMM category for health-and-welfare messages (routine personal messages), which sit
/// below Priority but are called out so the NCO can group them.
/// </summary>
public enum CheckInPriority
{
    Routine = 0,
    Welfare = 1,
    Priority = 2,
    Emergency = 3,
}

/// <summary>
/// One station checking in to a directed net: who they are, when they checked in, and what
/// they bring (traffic / priority). <see cref="Acknowledged"/> is the NCO's "I've called this
/// station" flag. Immutable; the view-model replaces a row with an edited copy (records give
/// value equality, so the collection update is a straight swap).
/// </summary>
public record NetCheckIn(
    string Callsign,
    DateTime TimeUtc,
    string Name = "",
    string Location = "",
    CheckInPriority Priority = CheckInPriority.Routine,
    bool HasTraffic = false,
    string Comment = "",
    bool Acknowledged = false);

/// <summary>The net's identifying details, filled in by the NCO (never guessed).</summary>
public record NetSessionInfo(string NetName, string NetControlCall, long FrequencyHz, DateTime StartedUtc);

/// <summary>A tally of a net's check-ins by category, for the live summary line.</summary>
public record NetSummary(
    int Total,
    int Routine,
    int Welfare,
    int Priority,
    int Emergency,
    int WithTraffic,
    int Acknowledged,
    int Unacknowledged);

/// <summary>
/// Pure, deterministic helpers for a Net Control roster — normalization, de-duplication,
/// a category tally, the printable/CSV net report, and a bridge that turns the roster into
/// ICS 309 communications-log rows (so a net can be filed on the same federal-style form the
/// QSO log uses). No clock, no disk, no radio here, so every line is unit-testable and the
/// text output diffs cleanly. Lines use "\r\n" to match the ICS 309 exporter.
/// </summary>
public static class NetLog
{
    /// <summary>Upper-cases and trims a callsign; null/blank becomes "".</summary>
    public static string NormalizeCall(string? call) => (call ?? "").Trim().ToUpperInvariant();

    /// <summary>The plain-language label for a priority (used in the report and the UI badge).</summary>
    public static string PriorityLabel(CheckInPriority p) => p switch
    {
        CheckInPriority.Emergency => "EMERGENCY",
        CheckInPriority.Priority => "Priority",
        CheckInPriority.Welfare => "Welfare",
        _ => "Routine",
    };

    /// <summary>True if <paramref name="call"/> (normalized) is already in the roster.</summary>
    public static bool IsDuplicate(IEnumerable<NetCheckIn> existing, string? call)
    {
        string c = NormalizeCall(call);
        if (c.Length == 0) return false;
        return existing.Any(x => x.Callsign == c);
    }

    /// <summary>Counts the roster by category for the live summary.</summary>
    public static NetSummary Summarize(IEnumerable<NetCheckIn> checkins)
    {
        var list = checkins as IReadOnlyList<NetCheckIn> ?? checkins.ToList();
        return new NetSummary(
            Total: list.Count,
            Routine: list.Count(c => c.Priority == CheckInPriority.Routine),
            Welfare: list.Count(c => c.Priority == CheckInPriority.Welfare),
            Priority: list.Count(c => c.Priority == CheckInPriority.Priority),
            Emergency: list.Count(c => c.Priority == CheckInPriority.Emergency),
            WithTraffic: list.Count(c => c.HasTraffic),
            Acknowledged: list.Count(c => c.Acknowledged),
            Unacknowledged: list.Count(c => !c.Acknowledged));
    }

    /// <summary>A one-line summary of a tally, e.g. "12 checked in · 2 Priority · 1 EMERGENCY · 3 with traffic · 4 not yet called".</summary>
    public static string SummaryLine(NetSummary s)
    {
        var parts = new List<string> { $"{s.Total} checked in" };
        if (s.Emergency > 0) parts.Add($"{s.Emergency} EMERGENCY");
        if (s.Priority > 0) parts.Add($"{s.Priority} Priority");
        if (s.Welfare > 0) parts.Add($"{s.Welfare} Welfare");
        if (s.WithTraffic > 0) parts.Add($"{s.WithTraffic} with traffic");
        if (s.Unacknowledged > 0) parts.Add($"{s.Unacknowledged} not yet called");
        return string.Join(" · ", parts);
    }

    /// <summary>
    /// Turns each check-in into an ICS 309 message row: the checking-in station in the
    /// <c>From</c> column, the net control station in <c>To</c>, and a plain-language
    /// <c>Subject</c> ("Check-in", then name/location, a PRIORITY/EMERGENCY flag, a
    /// "traffic" flag, and any comment). Rows are returned oldest-first.
    /// </summary>
    public static IReadOnlyList<Ics309Entry> ToIcs309Entries(IEnumerable<NetCheckIn> checkins, string? netControlCall)
    {
        string nco = NormalizeCall(netControlCall);
        if (nco.Length == 0) nco = "NET CONTROL";
        var rows = new List<Ics309Entry>();
        foreach (NetCheckIn c in checkins)
            rows.Add(new Ics309Entry(c.TimeUtc, NormalizeCall(c.Callsign), nco, CheckInSubject(c)));
        rows.Sort((a, b) => a.TimeUtc.CompareTo(b.TimeUtc));
        return rows;
    }

    /// <summary>The plain-language subject line for one check-in (shared by the report and the ICS 309 bridge).</summary>
    public static string CheckInSubject(NetCheckIn c)
    {
        var parts = new List<string> { "Check-in" };
        if (c.Priority != CheckInPriority.Routine) parts.Add(PriorityLabel(c.Priority).ToUpperInvariant());
        if (c.HasTraffic) parts.Add("traffic");

        var who = new List<string>();
        if (!string.IsNullOrWhiteSpace(c.Name)) who.Add(c.Name!.Trim());
        if (!string.IsNullOrWhiteSpace(c.Location)) who.Add(c.Location!.Trim());
        if (who.Count > 0) parts.Add(string.Join(", ", who));

        if (!string.IsNullOrWhiteSpace(c.Comment)) parts.Add(c.Comment!.Trim());
        return string.Join(" · ", parts);
    }

    /// <summary>
    /// A fixed-width, printable net report: the net header, the live tally, then a
    /// Time | Call | Priority | ✓ | Name/Location | Comment table in check-in order.
    /// </summary>
    public static string ToText(NetSessionInfo info, IEnumerable<NetCheckIn> checkins)
    {
        var list = checkins as IReadOnlyList<NetCheckIn> ?? checkins.ToList();
        var sb = new StringBuilder();
        void Line(string s = "") => sb.Append(s).Append("\r\n");

        Line("NET CONTROL LOG");
        Line();
        Line($"Net Name:          {info.NetName}");
        Line($"Net Control (NCO): {NormalizeCall(info.NetControlCall)}");
        Line($"Frequency:         {FormatFrequency(info.FrequencyHz)}");
        Line($"Started (UTC):     {info.StartedUtc:yyyy-MM-dd HHmm}");
        Line();
        Line(SummaryLine(Summarize(list)));
        Line();

        const int wTime = 6, wCall = 10, wPri = 9, wWho = 24;
        string h = $"{"Time".PadRight(wTime)}  {"Call".PadRight(wCall)}  {"Priority".PadRight(wPri)}  {"Cld",-3}  {"Traf",-4}  {"Name / Location".PadRight(wWho)}  Comment";
        Line(h);
        Line(new string('-', Math.Max(h.Length, 72)));
        foreach (NetCheckIn c in list)
        {
            string time = c.TimeUtc.ToString("HHmm", CultureInfo.InvariantCulture);
            string who = Join(c.Name, c.Location);
            Line($"{time.PadRight(wTime)}  {Trunc(NormalizeCall(c.Callsign), wCall).PadRight(wCall)}  " +
                 $"{PriorityLabel(c.Priority).PadRight(wPri)}  {(c.Acknowledged ? " ✓ " : "   ")}  " +
                 $"{(c.HasTraffic ? "YES " : "    ")}  {Trunc(who, wWho).PadRight(wWho)}  {(c.Comment ?? "").Trim()}");
        }
        Line();
        Line($"Total stations: {list.Count}");
        Line($"Prepared by: {NormalizeCall(info.NetControlCall)}");
        return sb.ToString();
    }

    /// <summary>
    /// A comma-separated net report: a small "Field,Value" header block, a blank line, then
    /// the column header row and one line per check-in. RFC-4180-style quoting throughout.
    /// </summary>
    public static string ToCsv(NetSessionInfo info, IEnumerable<NetCheckIn> checkins)
    {
        var sb = new StringBuilder();
        void Line(string s) => sb.Append(s).Append("\r\n");
        void Field(string name, string value) => Line($"{Csv(name)},{Csv(value)}");

        Line(Csv("NET CONTROL LOG"));
        Field("Net Name", info.NetName);
        Field("Net Control (NCO)", NormalizeCall(info.NetControlCall));
        Field("Frequency", FormatFrequency(info.FrequencyHz));
        Field("Started (UTC)", info.StartedUtc.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture));
        Line("");
        Line(string.Join(",", new[] { "Time (UTC)", "Call", "Priority", "Called", "Traffic", "Name", "Location", "Comment" }.Select(Csv)));
        foreach (NetCheckIn c in checkins)
            Line(string.Join(",", new[]
            {
                c.TimeUtc.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture),
                NormalizeCall(c.Callsign),
                PriorityLabel(c.Priority),
                c.Acknowledged ? "Y" : "",
                c.HasTraffic ? "Y" : "",
                (c.Name ?? "").Trim(),
                (c.Location ?? "").Trim(),
                (c.Comment ?? "").Trim(),
            }.Select(Csv)));

        return sb.ToString();
    }

    /// <summary>A frequency in MHz with three-group grouping, e.g. 14300000 → "14.300.000 MHz"; 0 → "(not set)".</summary>
    public static string FormatFrequency(long hz)
    {
        if (hz <= 0) return "(not set)";
        long mhz = hz / 1_000_000;
        long khz = (hz / 1_000) % 1_000;
        long rem = hz % 1_000;
        return $"{mhz}.{khz:000}.{rem:000} MHz";
    }

    private static string Join(string? a, string? b)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(a)) parts.Add(a!.Trim());
        if (!string.IsNullOrWhiteSpace(b)) parts.Add(b!.Trim());
        return string.Join(", ", parts);
    }

    private static string Trunc(string s, int max) => s.Length <= max ? s : s[..max];

    private static string Csv(string? value)
    {
        value ??= "";
        if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }
}
