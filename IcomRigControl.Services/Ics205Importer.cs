using System.Globalization;
using System.Text;
using IcomRigControl.RigModel;

namespace IcomRigControl.Services;

/// <summary>
/// Imports an ICS-205 "Incident Radio Communications Plan" into a list of
/// <see cref="MemoryChannel"/>s ready to load into the Memory editor.
///
/// Two input formats are supported:
///   * CSV  — the robust, zero-dependency primary path. Columns are matched by
///            name (case/spacing/punctuation-insensitive), so a plain
///            spreadsheet export of an ICS-205 works. See the recognized column
///            names in <see cref="Columns"/>.
///   * PDF  — a fillable ICS-205 PDF's AcroForm fields are read (via PdfPig) and
///            grouped into rows by a trailing row index in the field name, then
///            fed through the SAME mapping logic as CSV. Field names vary between
///            agency templates, so this is best-effort and matched flexibly; if
///            no usable form fields are found, a warning asks for CSV instead.
///
/// Mapping to the radio memory model:
///   RX Frequency  -> FrequencyHz      (MHz in the plan -> Hz)
///   TX Frequency  -> TxFrequencyHz    (optional; split/repeater)
///   RX/TX Tone     -> RxToneHz/TxToneHz (CTCSS Hz only; DCS/NAC noted, not stored)
///   Mode (A/D/M)   -> FM / DV / FM     (named modes pass through if valid)
///   Channel Name / Function -> Name    (app-side label)
///
/// This class NEVER throws: any file/parse problem is returned as a warning so
/// the caller (and the operator) sees exactly what happened, consistent with the
/// project's resilience discipline.
/// </summary>
public static class Ics205Importer
{
    /// Import by file path, choosing CSV or PDF by extension. Never throws.
    public static Ics205ImportResult Import(string filePath, int startChannel = 1)
    {
        try
        {
            string ext = Path.GetExtension(filePath).ToLowerInvariant();
            if (ext == ".pdf")
                return ImportPdfFile(filePath, startChannel);
            // .csv, .tsv, .txt, or anything else: treat as delimited text.
            return ImportCsvFile(filePath, startChannel);
        }
        catch (Exception ex)
        {
            return Fail($"Could not read '{Path.GetFileName(filePath)}': {ex.Message}");
        }
    }

    // ── CSV ──────────────────────────────────────────────────────────────────

    public static Ics205ImportResult ImportCsvFile(string path, int startChannel = 1)
    {
        try
        {
            using var reader = new StreamReader(path);
            return ImportCsv(reader, startChannel);
        }
        catch (Exception ex)
        {
            return Fail($"Could not read CSV '{Path.GetFileName(path)}': {ex.Message}");
        }
    }

    public static Ics205ImportResult ImportCsv(TextReader reader, int startChannel = 1)
    {
        var warnings = new List<string>();
        var records = ParseDelimited(reader);
        if (records.Count == 0)
            return Fail("The file was empty — no rows to import.");

        // The first non-empty row is the header. Normalize each header cell to a
        // canonical column key.
        var header = records[0];
        var colIndex = new Dictionary<string, int>();
        for (int i = 0; i < header.Count; i++)
        {
            string key = Normalize(header[i]);
            if (key.Length == 0) continue;
            if (!colIndex.ContainsKey(key)) colIndex[key] = i;
        }

        if (!colIndex.Keys.Any(IsKnownColumn))
            return Fail("No recognizable ICS-205 columns found in the header row. " +
                        "Expected columns like RX Frequency, TX Frequency, Mode, Channel Name. " +
                        "See the User Manual for the CSV template.");

        var rows = new List<IReadOnlyDictionary<string, string>>();
        for (int r = 1; r < records.Count; r++)
        {
            var cells = records[r];
            if (cells.All(string.IsNullOrWhiteSpace)) continue; // skip blank lines
            var row = new Dictionary<string, string>();
            foreach (var (key, idx) in colIndex)
                row[key] = idx < cells.Count ? cells[idx].Trim() : string.Empty;
            rows.Add(row);
        }

        var result = MapRows(rows, startChannel);
        warnings.AddRange(result.Warnings);
        return new Ics205ImportResult(result.Channels, warnings);
    }

    // ── Shared mapping core (CSV and PDF both feed this) ──────────────────────

    /// Maps already-parsed rows (each a column-key -> value dictionary) into
    /// MemoryChannels, collecting warnings. Column keys must be Normalize()d.
    internal static Ics205ImportResult MapRows(
        IEnumerable<IReadOnlyDictionary<string, string>> rows, int startChannel)
    {
        var channels = new List<MemoryChannel>();
        var warnings = new List<string>();
        var usedNumbers = new HashSet<int>();
        int nextAuto = Math.Clamp(startChannel, 1, 99);
        int rowNum = 0;

        foreach (var row in rows)
        {
            rowNum++;

            string rxRaw = Get(row, Columns.RxFrequency);
            if (string.IsNullOrWhiteSpace(rxRaw))
            {
                warnings.Add($"Row {rowNum}: no RX frequency — skipped.");
                continue;
            }
            if (TryParseFrequencyHz(rxRaw) is not { } rxHz)
            {
                warnings.Add($"Row {rowNum}: could not read RX frequency '{rxRaw}' — skipped.");
                continue;
            }

            long? txHz = null;
            string txRaw = Get(row, Columns.TxFrequency);
            if (!string.IsNullOrWhiteSpace(txRaw))
            {
                if (TryParseFrequencyHz(txRaw) is { } parsedTx) txHz = parsedTx;
                else warnings.Add($"Row {rowNum}: could not read TX frequency '{txRaw}' — left as simplex.");
            }

            double? rxTone = ParseTone(Get(row, Columns.RxTone), rowNum, "RX", warnings);
            double? txTone = ParseTone(Get(row, Columns.TxTone), rowNum, "TX", warnings);

            string mode = MapMode(Get(row, Columns.Mode), rowNum, warnings);

            string name = FirstNonEmpty(
                Get(row, Columns.ChannelName),
                Get(row, Columns.Function),
                Get(row, Columns.Assignment));
            if (string.IsNullOrWhiteSpace(name)) name = $"ICS205-{rowNum}";

            // Channel number: use the plan's if present and valid, else auto-assign.
            int channelNumber;
            string chRaw = Get(row, Columns.Channel);
            if (!string.IsNullOrWhiteSpace(chRaw) &&
                int.TryParse(new string(chRaw.Where(char.IsDigit).ToArray()), out int planCh) &&
                planCh is >= 1 and <= 99)
            {
                channelNumber = planCh;
                if (!usedNumbers.Add(channelNumber))
                    warnings.Add($"Row {rowNum}: channel {channelNumber} is used more than once in the plan.");
            }
            else
            {
                while (nextAuto <= 99 && usedNumbers.Contains(nextAuto)) nextAuto++;
                if (nextAuto > 99)
                {
                    warnings.Add($"Row {rowNum}: more than 99 channels — '{name}' not imported (radio holds 1-99).");
                    continue;
                }
                channelNumber = nextAuto;
                usedNumbers.Add(channelNumber);
                nextAuto++;
            }

            channels.Add(new MemoryChannel(channelNumber, rxHz, mode, name, txHz, rxTone, txTone));
        }

        if (channels.Count == 0 && warnings.Count == 0)
            warnings.Add("No channels were found to import.");

        return new Ics205ImportResult(channels, warnings);
    }

    // ── PDF (fillable AcroForm; best-effort, tuned per template) ──────────────

    public static Ics205ImportResult ImportPdfFile(string path, int startChannel = 1)
    {
        List<IReadOnlyDictionary<string, string>> rows;
        var warnings = new List<string>();
        try
        {
            rows = Ics205PdfReader.ReadRows(path, warnings);
        }
        catch (Exception ex)
        {
            return Fail($"Could not read PDF '{Path.GetFileName(path)}': {ex.Message}");
        }

        if (rows.Count == 0)
        {
            warnings.Add("No fillable ICS-205 form fields could be read from this PDF. " +
                         "It may be a scanned/flattened form. Please export the plan as CSV instead " +
                         "(see the User Manual for the template).");
            return new Ics205ImportResult(Array.Empty<MemoryChannel>(), warnings);
        }

        var result = MapRows(rows, startChannel);
        warnings.AddRange(result.Warnings);
        return new Ics205ImportResult(result.Channels, warnings);
    }

    // ── Parsing helpers ───────────────────────────────────────────────────────

    /// Parses a frequency string into Hz. Accepts MHz (e.g. "146.5200", the
    /// ICS-205 convention) or raw Hz. Strips trailing width letters (N/W) and
    /// other non-numeric trailer text. Returns null if no number is present.
    internal static long? TryParseFrequencyHz(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        // Keep leading numeric portion (digits and one decimal point).
        var sb = new StringBuilder();
        bool seenDot = false;
        foreach (char c in raw.Trim())
        {
            if (char.IsDigit(c)) sb.Append(c);
            else if (c == '.' && !seenDot) { sb.Append(c); seenDot = true; }
            else if (sb.Length > 0) break; // stop at first trailer (e.g. " N")
        }
        if (sb.Length == 0) return null;
        if (!double.TryParse(sb.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double v))
            return null;
        if (v <= 0) return null;
        // < 100000 is MHz (146.52); larger is already Hz (146520000).
        long hz = v < 100_000 ? (long)Math.Round(v * 1_000_000.0) : (long)Math.Round(v);
        return hz;
    }

    /// Parses a CTCSS tone (e.g. "156.7", "100.0 Hz"). DCS codes (D023, "023 DPL")
    /// and P25 NAC values are NOT CTCSS — they're noted as a warning and dropped.
    internal static double? ParseTone(string raw, int rowNum, string which, List<string> warnings)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        string t = raw.Trim();
        // DCS / digital squelch indicators.
        if (t.StartsWith("D", StringComparison.OrdinalIgnoreCase) ||
            t.Contains("DPL", StringComparison.OrdinalIgnoreCase) ||
            t.Contains("DCS", StringComparison.OrdinalIgnoreCase) ||
            t.Contains("NAC", StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add($"Row {rowNum}: {which} tone '{t}' is DCS/NAC (digital), not stored — only CTCSS tones are kept.");
            return null;
        }
        var sb = new StringBuilder();
        bool seenDot = false;
        foreach (char c in t)
        {
            if (char.IsDigit(c)) sb.Append(c);
            else if (c == '.' && !seenDot) { sb.Append(c); seenDot = true; }
            else if (sb.Length > 0) break;
        }
        if (sb.Length == 0) return null;
        if (double.TryParse(sb.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && v > 0)
            return v;
        return null;
    }

    /// Maps an ICS-205 mode field to a radio mode string.
    /// A = analog (FM), D = digital (DV/D-STAR, IC-705 only), M = mixed (FM).
    /// A named mode (USB/LSB/CW/FM/AM/RTTY/DV) passes through if recognized.
    internal static string MapMode(string raw, int rowNum, List<string> warnings)
    {
        string m = (raw ?? string.Empty).Trim();
        if (m.Length == 0) return "FM"; // ICS-205 channels are overwhelmingly FM

        string upper = m.ToUpperInvariant();
        switch (upper)
        {
            case "A": return "FM";
            case "M":
                warnings.Add($"Row {rowNum}: mode 'M' (mixed) imported as FM — adjust if needed.");
                return "FM";
            case "D":
                warnings.Add($"Row {rowNum}: mode 'D' (digital) imported as DV/D-STAR (IC-705 only); " +
                             "other digital modes (P25/DMR/NXDN) aren't supported by these radios.");
                return "DV";
        }

        var known = new[] { "LSB", "USB", "AM", "CW", "RTTY", "FM", "CW-R", "RTTY-R", "DV" };
        if (known.Contains(upper)) return upper;
        if (upper is "FMN" or "NFM") return "FM";

        warnings.Add($"Row {rowNum}: unrecognized mode '{m}' imported as FM — adjust if needed.");
        return "FM";
    }

    // ── Column name matching ──────────────────────────────────────────────────

    /// Canonical column keys (already normalized) and the accepted header spellings.
    internal static class Columns
    {
        public static readonly string[] Channel     = { "channel", "ch", "chno", "channelnumber", "no", "num" };
        public static readonly string[] Function    = { "function", "func" };
        public static readonly string[] ChannelName = { "channelname", "name", "channelnametalkgroup", "channelnametrunkedradiosystemtalkgroup", "talkgroup" };
        public static readonly string[] Assignment  = { "assignment", "assign" };
        public static readonly string[] RxFrequency = { "rxfrequency", "rxfreq", "rx", "receivefrequency", "frequency", "freq", "rxfrequencynorw" };
        public static readonly string[] RxTone      = { "rxtone", "rxtonenac", "receivetone", "rxtonedcs", "tone" };
        public static readonly string[] TxFrequency = { "txfrequency", "txfreq", "tx", "transmitfrequency", "txfrequencynorw" };
        public static readonly string[] TxTone      = { "txtone", "txtonenac", "transmittone", "txtonedcs" };
        public static readonly string[] Mode        = { "mode", "modeadm", "modeanalogdigital" };
        public static readonly string[] Remarks     = { "remarks", "remark", "comment", "comments", "notes" };

        public static readonly string[][] All =
            { Channel, Function, ChannelName, Assignment, RxFrequency, RxTone, TxFrequency, TxTone, Mode, Remarks };
    }

    private static bool IsKnownColumn(string normalizedKey) =>
        Columns.All.Any(set => set.Contains(normalizedKey));

    private static string Get(IReadOnlyDictionary<string, string> row, string[] aliases)
    {
        foreach (var a in aliases)
            if (row.TryGetValue(a, out var v) && !string.IsNullOrWhiteSpace(v))
                return v;
        return string.Empty;
    }

    // ── Low-level helpers ─────────────────────────────────────────────────────

    /// Normalize a header/field name: lowercase, drop everything but a-z0-9.
    internal static string Normalize(string s)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        var sb = new StringBuilder(s.Length);
        foreach (char c in s)
            if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
        return sb.ToString();
    }

    private static string FirstNonEmpty(params string[] values) =>
        values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim() ?? string.Empty;

    private static Ics205ImportResult Fail(string warning) =>
        new(Array.Empty<MemoryChannel>(), new[] { warning });

    /// Minimal RFC-4180-ish delimited parser: handles quoted fields with embedded
    /// commas, quotes ("") and newlines. Auto-detects comma vs tab by the header.
    internal static List<List<string>> ParseDelimited(TextReader reader)
    {
        string all = reader.ReadToEnd();
        char delim = GuessDelimiter(all);
        var rows = new List<List<string>>();
        var field = new StringBuilder();
        var row = new List<string>();
        bool inQuotes = false;

        for (int i = 0; i < all.Length; i++)
        {
            char c = all[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < all.Length && all[i + 1] == '"') { field.Append('"'); i++; }
                    else inQuotes = false;
                }
                else field.Append(c);
            }
            else
            {
                if (c == '"') inQuotes = true;
                else if (c == delim) { row.Add(field.ToString()); field.Clear(); }
                else if (c == '\r') { /* ignore; handled by \n */ }
                else if (c == '\n') { row.Add(field.ToString()); field.Clear(); rows.Add(row); row = new List<string>(); }
                else field.Append(c);
            }
        }
        // Last field/row if the file didn't end with a newline.
        if (field.Length > 0 || row.Count > 0) { row.Add(field.ToString()); rows.Add(row); }
        return rows;
    }

    private static char GuessDelimiter(string text)
    {
        int nl = text.IndexOf('\n');
        string firstLine = nl >= 0 ? text.Substring(0, nl) : text;
        return firstLine.Count(c => c == '\t') > firstLine.Count(c => c == ',') ? '\t' : ',';
    }
}

/// <summary>Result of an ICS-205 import: the channels, plus any warnings.</summary>
public record Ics205ImportResult(
    IReadOnlyList<MemoryChannel> Channels,
    IReadOnlyList<string> Warnings)
{
    public bool Any => Channels.Count > 0;
}
