using System.Globalization;
using System.Text;

namespace IcomRigControl.Services;

/// <summary>
/// The header block of an ICS 309 "Communications Log": the incident-specific
/// details the radio operator fills in for each log. These are operator-supplied
/// (confirmed in the export panel), never guessed — the same discipline as the
/// Cabrillo export's contest id.
/// </summary>
public record Ics309Header(
    string IncidentName,
    string OperatorName,
    string StationId,
    DateTime? OperationalPeriodFrom,
    DateTime? OperationalPeriodTo,
    DateTime PreparedUtc
);

/// <summary>One row of the ICS 309 message log: when, from whom, to whom, and the subject.</summary>
public record Ics309Entry(DateTime TimeUtc, string From, string To, string Subject);

/// <summary>
/// Generates an ICS 309 "Communications Log" from this app's own QSO log — the EMCOMM
/// companion to the ICS 205 import. Pure and deterministic (no clock, no disk, no radio):
/// the caller supplies the header details and the "prepared" time, so the text output is
/// fully unit-testable and diffable.
///
/// The ICS 309 is an amateur-radio / ARES / RACES / ACS form, NOT a current FEMA NIMS IAP
/// form (the federal booklet's nearest equivalents are the ICS 214 Activity Log and ICS 213
/// General Message). There is therefore no single federal master; this follows the layout
/// the widely-used ARES/RACES and Winlink copies agree on: a header block (Incident/Task
/// Name, Operational Period, Radio Operator, Station ID, Date/Time Prepared) over a message
/// table whose columns are <c>Date/Time | From | To | Subject</c> — the stable 4-column form
/// (confirmed by Winlink's own "Time From To Subject" import/export order).
/// </summary>
public static class Ics309Exporter
{
    /// <summary>
    /// Turn logged QSOs into ICS 309 message rows. Each QSO becomes one row: our station in
    /// the <c>From</c> column, the worked station in <c>To</c>, and a plain-language
    /// <c>Subject</c> (mode/band/frequency, signal reports, name, notes). When an operational
    /// period is given, only QSOs whose time falls within it (inclusive) are kept. Rows are
    /// returned oldest-first regardless of the order supplied.
    /// </summary>
    public static IReadOnlyList<Ics309Entry> BuildEntries(
        IEnumerable<QsoRecord> qsos,
        string stationCall,
        DateTime? from = null,
        DateTime? to = null)
    {
        string me = (stationCall ?? "").Trim().ToUpperInvariant();
        var rows = new List<Ics309Entry>();
        foreach (QsoRecord qso in qsos)
        {
            DateTime t = qso.DateTimeUtc;
            if (from is { } lo && t < lo) continue;
            if (to is { } hi && t > hi) continue;
            rows.Add(new Ics309Entry(
                t,
                me,
                (qso.Callsign ?? "").Trim().ToUpperInvariant(),
                Subject(qso)));
        }
        rows.Sort((a, b) => a.TimeUtc.CompareTo(b.TimeUtc));
        return rows;
    }

    /// <summary>
    /// The plain-language Subject for one QSO: mode on band with the frequency, then the
    /// signal reports, operator name, and any notes when present — joined with " · ".
    /// </summary>
    public static string Subject(QsoRecord qso)
    {
        var parts = new List<string>();

        string mode = (qso.Mode ?? "").Trim();
        string band = (qso.Band ?? "").Trim();
        string freq = qso.FrequencyMHz > 0
            ? qso.FrequencyMHz.ToString("0.000", CultureInfo.InvariantCulture) + " MHz"
            : "";
        string head = string.Join(" ", new[] { mode, band.Length > 0 ? "on " + band : "" }
            .Where(s => !string.IsNullOrWhiteSpace(s)));
        if (freq.Length > 0) head = head.Length > 0 ? $"{head} ({freq})" : freq;
        if (head.Length > 0) parts.Add(head);

        string sent = (qso.RstSent ?? "").Trim();
        string rcvd = (qso.RstReceived ?? "").Trim();
        if (sent.Length > 0 || rcvd.Length > 0)
            parts.Add($"RST {(sent.Length > 0 ? sent : "—")}/{(rcvd.Length > 0 ? rcvd : "—")}");

        if (!string.IsNullOrWhiteSpace(qso.Name)) parts.Add(qso.Name!.Trim());
        if (!string.IsNullOrWhiteSpace(qso.Notes)) parts.Add(qso.Notes!.Trim());

        return string.Join(" · ", parts);
    }

    /// <summary>
    /// A comma-separated ICS 309: a small header block of "Field,Value" lines, a blank line,
    /// then the column-header row (<c>Date/Time (UTC),From,To,Subject</c>) and one line per
    /// entry. RFC-4180-style quoting is applied to every value. Lines use "\r\n".
    /// </summary>
    public static string ToCsv(Ics309Header header, IEnumerable<Ics309Entry> entries)
    {
        var sb = new StringBuilder();
        void Line(string s) => sb.Append(s).Append("\r\n");
        void Field(string name, string value) => Line($"{Csv(name)},{Csv(value)}");

        Line(Csv("COMMUNICATIONS LOG (ICS 309)"));
        Field("Incident Name", header.IncidentName);
        Field("Operational Period", OperationalPeriod(header));
        Field("Radio Operator", header.OperatorName);
        Field("Station ID", header.StationId);
        Field("Date/Time Prepared (UTC)", header.PreparedUtc.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture));
        Line("");
        Line($"{Csv("Date/Time (UTC)")},{Csv("From")},{Csv("To")},{Csv("Subject")}");
        foreach (Ics309Entry e in entries)
            Line($"{Csv(e.TimeUtc.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture))},{Csv(e.From)},{Csv(e.To)},{Csv(e.Subject)}");

        return sb.ToString();
    }

    /// <summary>
    /// A fixed-width, printable ICS 309: the header block, then the Date/Time | From | To |
    /// Subject table with aligned columns and a rule line. Lines use "\r\n".
    /// </summary>
    public static string ToText(Ics309Header header, IEnumerable<Ics309Entry> entries)
    {
        var sb = new StringBuilder();
        void Line(string s = "") => sb.Append(s).Append("\r\n");

        Line("COMMUNICATIONS LOG (ICS 309)");
        Line();
        Line($"Incident Name:              {header.IncidentName}");
        Line($"Operational Period:         {OperationalPeriod(header)}");
        Line($"Radio Operator:             {header.OperatorName}");
        Line($"Station ID:                 {header.StationId}");
        Line($"Date/Time Prepared (UTC):   {header.PreparedUtc:yyyy-MM-dd HHmm}");
        Line();

        // Column widths: time 16, from/to 12, subject takes the rest.
        const int wTime = 16, wCall = 12;
        string h = $"{"Date/Time (UTC)".PadRight(wTime)}  {"From".PadRight(wCall)}  {"To".PadRight(wCall)}  Subject";
        Line(h);
        Line(new string('-', Math.Max(h.Length, 60)));
        foreach (Ics309Entry e in entries)
        {
            string time = e.TimeUtc.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture);
            Line($"{time.PadRight(wTime)}  {Trunc(e.From, wCall).PadRight(wCall)}  {Trunc(e.To, wCall).PadRight(wCall)}  {e.Subject}");
        }
        Line();
        Line($"Prepared by: {header.OperatorName}");
        return sb.ToString();
    }

    private static string OperationalPeriod(Ics309Header h)
    {
        string from = h.OperationalPeriodFrom?.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture) ?? "";
        string to = h.OperationalPeriodTo?.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture) ?? "";
        if (from.Length == 0 && to.Length == 0) return "(all logged contacts)";
        return $"{(from.Length > 0 ? from : "—")} to {(to.Length > 0 ? to : "—")} UTC";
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
