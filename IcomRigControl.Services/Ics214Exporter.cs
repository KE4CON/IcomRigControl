using System.Globalization;
using System.Text;

namespace IcomRigControl.Services;

/// <summary>
/// The header block of an ICS 214 "Activity Log": the incident-specific details the
/// operator fills in. Operator-supplied (confirmed in the export panel), never guessed.
/// Field names follow the official FEMA NIMS ICS 214 form.
/// </summary>
public record Ics214Header(
    string IncidentName,
    string Name,
    string IcsPosition,
    string HomeAgency,
    DateTime? OperationalPeriodFrom,
    DateTime? OperationalPeriodTo,
    DateTime PreparedUtc
);

/// <summary>One row of the ICS 214 activity log: a time and a notable-activity description.</summary>
public record Ics214Entry(DateTime TimeUtc, string Activity);

/// <summary>
/// Generates an ICS 214 "Activity Log" from this app's own QSO log — each contact becomes
/// a notable-activity entry. Pure and deterministic (no clock, no disk, no radio): the
/// caller supplies the header and the "prepared" time, so the output is fully testable.
///
/// ICS 214 IS a current FEMA NIMS form; its field and column labels here are taken verbatim
/// from the official NIMS ICS Forms Booklet (September 2010): header fields 1. Incident Name,
/// 2. Operational Period (Date/Time From–To), 3. Name, 4. ICS Position, 5. Home Agency (and
/// Unit); section 7 "Activity Log" has two columns, <c>Date/Time | Notable Activities</c>;
/// footer "8. Prepared by: Name / Position/Title / Signature".
/// </summary>
public static class Ics214Exporter
{
    /// <summary>
    /// Turn logged QSOs into ICS 214 activity rows. Each QSO becomes one "Contacted …"
    /// activity, reusing the shared QSO subject line (mode/band/frequency/reports/notes).
    /// When an operational period is given, only QSOs within it (inclusive) are kept. Rows
    /// are returned oldest-first regardless of the order supplied.
    /// </summary>
    public static IReadOnlyList<Ics214Entry> BuildEntries(
        IEnumerable<QsoRecord> qsos,
        DateTime? from = null,
        DateTime? to = null)
    {
        var rows = new List<Ics214Entry>();
        foreach (QsoRecord qso in qsos)
        {
            DateTime t = qso.DateTimeUtc;
            if (from is { } lo && t < lo) continue;
            if (to is { } hi && t > hi) continue;

            string call = (qso.Callsign ?? "").Trim().ToUpperInvariant();
            string subject = Ics309Exporter.Subject(qso);
            string activity = subject.Length > 0 ? $"Contacted {call} — {subject}" : $"Contacted {call}";
            rows.Add(new Ics214Entry(t, activity));
        }
        rows.Sort((a, b) => a.TimeUtc.CompareTo(b.TimeUtc));
        return rows;
    }

    /// <summary>
    /// A comma-separated ICS 214: a header block of "Field,Value" lines, a blank line, then
    /// the column-header row (<c>Date/Time (UTC),Notable Activities</c>) and one line per
    /// entry. RFC-4180-style quoting is applied to every value. Lines use "\r\n".
    /// </summary>
    public static string ToCsv(Ics214Header header, IEnumerable<Ics214Entry> entries)
    {
        var sb = new StringBuilder();
        void Line(string s) => sb.Append(s).Append("\r\n");
        void Field(string name, string value) => Line($"{Csv(name)},{Csv(value)}");

        Line(Csv("ACTIVITY LOG (ICS 214)"));
        Field("Incident Name", header.IncidentName);
        Field("Operational Period", OperationalPeriod(header));
        Field("Name", header.Name);
        Field("ICS Position", header.IcsPosition);
        Field("Home Agency (and Unit)", header.HomeAgency);
        Field("Date/Time Prepared (UTC)", header.PreparedUtc.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture));
        Line("");
        Line($"{Csv("Date/Time (UTC)")},{Csv("Notable Activities")}");
        foreach (Ics214Entry e in entries)
            Line($"{Csv(e.TimeUtc.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture))},{Csv(e.Activity)}");

        return sb.ToString();
    }

    /// <summary>
    /// A fixed-width, printable ICS 214: the header block, then the Date/Time | Notable
    /// Activities table, then the "Prepared by" footer. Lines use "\r\n".
    /// </summary>
    public static string ToText(Ics214Header header, IEnumerable<Ics214Entry> entries)
    {
        var sb = new StringBuilder();
        void Line(string s = "") => sb.Append(s).Append("\r\n");

        Line("ACTIVITY LOG (ICS 214)");
        Line();
        Line($"1. Incident Name:            {header.IncidentName}");
        Line($"2. Operational Period:       {OperationalPeriod(header)}");
        Line($"3. Name:                     {header.Name}");
        Line($"4. ICS Position:             {header.IcsPosition}");
        Line($"5. Home Agency (and Unit):   {header.HomeAgency}");
        Line($"   Date/Time Prepared (UTC): {header.PreparedUtc:yyyy-MM-dd HHmm}");
        Line();

        const int wTime = 16;
        string h = $"{"Date/Time (UTC)".PadRight(wTime)}  Notable Activities";
        Line("7. Activity Log:");
        Line(h);
        Line(new string('-', Math.Max(h.Length, 60)));
        foreach (Ics214Entry e in entries)
            Line($"{e.TimeUtc.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture).PadRight(wTime)}  {e.Activity}");

        Line();
        Line($"8. Prepared by: {header.Name}");
        return sb.ToString();
    }

    private static string OperationalPeriod(Ics214Header h)
    {
        string from = h.OperationalPeriodFrom?.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture) ?? "";
        string to = h.OperationalPeriodTo?.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture) ?? "";
        if (from.Length == 0 && to.Length == 0) return "(all logged contacts)";
        return $"{(from.Length > 0 ? from : "—")} to {(to.Length > 0 ? to : "—")} UTC";
    }

    private static string Csv(string? value)
    {
        value ??= "";
        if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }
}
