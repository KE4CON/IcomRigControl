using System.Globalization;
using System.Text;

namespace IcomRigControl.Services;

/// <summary>
/// Reads standard ADIF (Amateur Data Interchange Format) text into QsoRecord
/// objects. This is the exact inverse of <see cref="AdifWriter"/>: every tag the
/// writer emits is mapped back, so a write -> read round-trip reproduces the
/// original records. It exists so that contacts logged in N1MM+, Ham Radio
/// Deluxe, WSJT-X, or any other program that exports ADIF can be imported into
/// this program's own resilient local log (CLAUDE.md Core Design Principle:
/// this log is the backup of record). Parsing is defensive and NEVER throws on
/// malformed input — an unparseable field or record is skipped, never fatal.
/// </summary>
public static class AdifReader
{
    /// Parses ADIF text into QsoRecords. Returns an empty list for null/empty
    /// input. Records without a callsign are skipped (a QSO needs at least a call).
    public static List<QsoRecord> Parse(string adif)
    {
        var records = new List<QsoRecord>();
        if (string.IsNullOrEmpty(adif)) return records;

        // ADIF field lengths are UTF-8 BYTE counts (see AdifWriter.Field), not
        // char counts, so parse over the UTF-8 byte stream and decode each value
        // from exactly that many bytes. This keeps non-ASCII values (e.g. an
        // accented name) correctly aligned and makes the round-trip exact.
        byte[] data = Encoding.UTF8.GetBytes(adif);
        int n = data.Length;
        int i = 0;

        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        while (i < n)
        {
            int lt = Array.IndexOf(data, (byte)'<', i);
            if (lt < 0) break;
            int gt = Array.IndexOf(data, (byte)'>', lt + 1);
            if (gt < 0) break;

            string tag = Encoding.UTF8.GetString(data, lt + 1, gt - lt - 1);
            i = gt + 1;

            // Tag forms: "NAME", "NAME:len", or "NAME:len:TYPE".
            string[] parts = tag.Split(':');
            string name = parts[0].Trim();

            // <EOH> ends the header: discard any header fields collected so far.
            if (name.Equals("EOH", StringComparison.OrdinalIgnoreCase))
            {
                fields.Clear();
                continue;
            }

            // <EOR> ends a record: build it and start fresh.
            if (name.Equals("EOR", StringComparison.OrdinalIgnoreCase))
            {
                var rec = BuildRecord(fields);
                if (rec != null) records.Add(rec);
                fields.Clear();
                continue;
            }

            // A data field must declare a non-negative length; ignore any tag
            // that doesn't (it carries no value we can read).
            if (parts.Length < 2 ||
                !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int len) ||
                len < 0)
            {
                continue;
            }

            if (i + len > n) len = n - i; // defensive clamp against a truncated file
            string value = Encoding.UTF8.GetString(data, i, len);
            i += len;

            fields[name] = value;
        }

        return records;
    }

    /// Reads and parses an ADIF file from disk.
    public static List<QsoRecord> ReadFromFile(string path) => Parse(File.ReadAllText(path));

    /// Builds a QsoRecord from one record's collected fields, mapping every tag
    /// AdifWriter emits. Returns null when there is no callsign.
    private static QsoRecord? BuildRecord(Dictionary<string, string> f)
    {
        if (!f.TryGetValue("CALL", out string? call) || string.IsNullOrWhiteSpace(call))
            return null;

        double freqMHz = 0;
        if (f.TryGetValue("FREQ", out string? freqStr))
            double.TryParse(freqStr, NumberStyles.Float, CultureInfo.InvariantCulture, out freqMHz);

        // NOTES is our tag; fall back to COMMENT, which other programs use.
        string? notes = Nullify(f.GetValueOrDefault("NOTES")) ?? Nullify(f.GetValueOrDefault("COMMENT"));

        return new QsoRecord(
            Callsign: call.Trim().ToUpperInvariant(),
            FrequencyMHz: freqMHz,
            Band: f.GetValueOrDefault("BAND", "").Trim(),
            Mode: f.GetValueOrDefault("MODE", "").Trim(),
            DateTimeUtc: ParseDateTime(f.GetValueOrDefault("QSO_DATE"), f.GetValueOrDefault("TIME_ON")),
            RstSent: f.GetValueOrDefault("RST_SENT", ""),
            RstReceived: f.GetValueOrDefault("RST_RCVD", ""),
            Name: Nullify(f.GetValueOrDefault("NAME")),
            GridSquare: Nullify(f.GetValueOrDefault("GRIDSQUARE")),
            Notes: notes,
            ContestExchangeSent: Nullify(f.GetValueOrDefault("STX_STRING")),
            ContestExchangeReceived: Nullify(f.GetValueOrDefault("SRX_STRING")),
            SerialNumberSent: ParseIntOrNull(f.GetValueOrDefault("STX")),
            SerialNumberReceived: ParseIntOrNull(f.GetValueOrDefault("SRX")),
            AudioFile: Nullify(f.GetValueOrDefault("APP_ICOMRIGCONTROL_AUDIOFILE")),
            State: Nullify(f.GetValueOrDefault("STATE"))
        );
    }

    /// Combines an ADIF QSO_DATE (yyyyMMdd) and TIME_ON (HHmm or HHmmss) into a
    /// UTC DateTime. ADIF times are UTC. Falls back to "now" only if the date is
    /// missing or unparseable, mirroring ContactPacketParser's behavior so an
    /// imported contact always has a usable timestamp.
    private static DateTime ParseDateTime(string? date, string? time)
    {
        if (string.IsNullOrWhiteSpace(date) ||
            !DateTime.TryParseExact(date.Trim(), "yyyyMMdd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateTime d))
        {
            return DateTime.UtcNow;
        }

        int hh = 0, mm = 0, ss = 0;
        string t = (time ?? "").Trim();
        if (t.Length >= 4)
        {
            int.TryParse(t.Substring(0, 2), out hh);
            int.TryParse(t.Substring(2, 2), out mm);
            if (t.Length >= 6) int.TryParse(t.Substring(4, 2), out ss);
        }

        try
        {
            return new DateTime(d.Year, d.Month, d.Day, hh, mm, ss, DateTimeKind.Utc);
        }
        catch (ArgumentOutOfRangeException)
        {
            // Out-of-range time (e.g. "9999") — keep the date at midnight UTC.
            return new DateTime(d.Year, d.Month, d.Day, 0, 0, 0, DateTimeKind.Utc);
        }
    }

    private static string? Nullify(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;

    private static int? ParseIntOrNull(string? value) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : null;
}

/// <summary>
/// The outcome of importing an ADIF file into the QsoLogger: how many records
/// were found in the file, how many were newly added to the log, how many were
/// skipped as duplicates of contacts already present, and an optional error
/// message (null on success).
/// </summary>
public record AdifImportResult(int Found, int Imported, int Duplicates, string? Error = null);
