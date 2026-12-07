using System.Globalization;
using System.Text;

namespace IcomRigControl.Services;

/// <summary>
/// An ICS 213 "General Message" — a single message the operator composes to pass on the
/// air or hand off, not a log export. Field names follow the official FEMA NIMS ICS 213
/// form verbatim. Every field is operator-supplied; the record is immutable data and the
/// renderers below are pure (no clock, no disk), so the text output is fully testable.
///
/// Labels taken from the NIMS ICS Forms Booklet (September 2010): 1. Incident Name
/// (Optional), 2. To (Name and Position), 3. From (Name and Position), 4. Subject, 5. Date,
/// 6. Time, 7. Message, 8. Approved by (Name / Signature / Position/Title), 9. Reply,
/// 10. Replied by (Name / Position/Title / Signature).
/// </summary>
public record Ics213Message(
    string IncidentName,
    string To,
    string From,
    string Subject,
    DateTime MessageDateTime,
    string Message,
    string ApprovedByName = "",
    string ApprovedByPosition = "",
    string Reply = "",
    string RepliedByName = "",
    string RepliedByPosition = ""
)
{
    /// <summary>
    /// A fixed-field, printable ICS 213 in the official block order. Lines use "\r\n".
    /// </summary>
    public string ToText()
    {
        var sb = new StringBuilder();
        void Line(string s = "") => sb.Append(s).Append("\r\n");

        Line("GENERAL MESSAGE (ICS 213)");
        Line();
        Line($"1. Incident Name (Optional): {IncidentName}");
        Line($"2. To (Name and Position):   {To}");
        Line($"3. From (Name and Position): {From}");
        Line($"4. Subject:                  {Subject}");
        Line($"5. Date:                     {MessageDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}");
        Line($"6. Time:                     {MessageDateTime.ToString("HHmm", CultureInfo.InvariantCulture)} UTC");
        Line();
        Line("7. Message:");
        Line(string.IsNullOrWhiteSpace(Message) ? "" : Message.Trim());
        Line();
        Line($"8. Approved by:  Name: {ApprovedByName}");
        Line($"                 Position/Title: {ApprovedByPosition}");
        Line("                 Signature: ______________________");
        Line();
        Line("9. Reply:");
        Line(string.IsNullOrWhiteSpace(Reply) ? "" : Reply.Trim());
        Line();
        Line($"10. Replied by:  Name: {RepliedByName}");
        Line($"                 Position/Title: {RepliedByPosition}");
        Line("                 Signature: ______________________");
        return sb.ToString();
    }

    /// <summary>
    /// A comma-separated ICS 213: one "Field,Value" line per numbered field, RFC-4180-style
    /// quoted. Lines use "\r\n". Suited to re-importing into a spreadsheet or another form tool.
    /// </summary>
    public string ToCsv()
    {
        var sb = new StringBuilder();
        void Field(string name, string value) => sb.Append(Csv(name)).Append(',').Append(Csv(value)).Append("\r\n");

        sb.Append(Csv("GENERAL MESSAGE (ICS 213)")).Append("\r\n");
        Field("1. Incident Name", IncidentName);
        Field("2. To (Name and Position)", To);
        Field("3. From (Name and Position)", From);
        Field("4. Subject", Subject);
        Field("5. Date", MessageDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        Field("6. Time (UTC)", MessageDateTime.ToString("HHmm", CultureInfo.InvariantCulture));
        Field("7. Message", Message);
        Field("8. Approved by - Name", ApprovedByName);
        Field("8. Approved by - Position/Title", ApprovedByPosition);
        Field("9. Reply", Reply);
        Field("10. Replied by - Name", RepliedByName);
        Field("10. Replied by - Position/Title", RepliedByPosition);
        return sb.ToString();
    }

    private static string Csv(string? value)
    {
        value ??= "";
        if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }
}
