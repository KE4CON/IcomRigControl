using System.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.AcroForms;
using UglyToad.PdfPig.AcroForms.Fields;

namespace IcomRigControl.Services;

/// <summary>
/// Reads a fillable ICS-205 PDF's AcroForm fields and groups them into rows for
/// <see cref="Ics205Importer"/>. Field names vary between agency templates, so
/// this is deliberately flexible: it reads every text field, splits each field
/// name into a column part + a trailing row index, normalizes the column part,
/// and groups cells by row index. The result is a list of row dictionaries keyed
/// the same way CSV headers are, so both formats share one mapping path.
///
/// This is best-effort: a scanned/flattened PDF (no form fields) yields no rows,
/// and the importer then tells the operator to use CSV. Everything is wrapped so
/// a malformed PDF produces warnings, never a crash.
/// </summary>
internal static class Ics205PdfReader
{
    public static List<IReadOnlyDictionary<string, string>> ReadRows(string path, List<string> warnings)
    {
        var rows = new List<IReadOnlyDictionary<string, string>>();

        using var document = PdfDocument.Open(path);
        if (!document.TryGetForm(out AcroForm? form) || form is null)
            return rows; // no fillable fields

        // Collect (fieldName -> value) for every text field.
        var named = new List<(string Name, string Value)>();
        foreach (AcroFieldBase field in form.Fields)
        {
            string? name = field.Information.PartialName;
            if (string.IsNullOrWhiteSpace(name)) continue;
            if (field is AcroTextField text && !string.IsNullOrWhiteSpace(text.Value))
                named.Add((name!, text.Value.Trim()));
        }

        if (named.Count == 0)
            return rows;

        // Group by the trailing row index embedded in each field name
        // (e.g. "RX Freq 3" / "rx_freq_3" -> column "rxfreq", row 3).
        var byRow = new SortedDictionary<int, Dictionary<string, string>>();
        int noIndexCount = 0;
        foreach (var (name, value) in named)
        {
            var (colPart, rowIndex) = SplitTrailingIndex(name);
            string key = Ics205Importer.Normalize(colPart);
            if (key.Length == 0) continue;

            if (rowIndex is { } idx)
            {
                if (!byRow.TryGetValue(idx, out var row))
                    byRow[idx] = row = new Dictionary<string, string>();
                row[key] = value;
            }
            else
            {
                noIndexCount++;
            }
        }

        if (byRow.Count == 0)
        {
            warnings.Add($"This PDF has {named.Count} form field(s) but none use a per-row " +
                         "naming pattern this importer recognizes, so rows couldn't be reconstructed. " +
                         "Please export the plan as CSV, or share a sample so the PDF mapping can be tuned.");
            return rows;
        }
        if (noIndexCount > 0)
            warnings.Add($"{noIndexCount} PDF field(s) without a row number were ignored.");

        foreach (var row in byRow.Values)
            rows.Add(row);
        return rows;
    }

    /// Splits a field name into its column part and an optional trailing row
    /// index. "RX Frequency 3" -> ("RX Frequency", 3); "Mode_12" -> ("Mode", 12);
    /// "Channel Name" -> ("Channel Name", null).
    internal static (string Column, int? RowIndex) SplitTrailingIndex(string name)
    {
        int end = name.Length;
        int i = end;
        while (i > 0 && char.IsDigit(name[i - 1])) i--;
        if (i == end || i == 0)
            return (name, null); // no trailing digits, or all digits
        if (!int.TryParse(name.AsSpan(i), out int idx))
            return (name, null);
        string column = name.Substring(0, i).TrimEnd(' ', '_', '-', '.', '#', ':');
        if (column.Length == 0) return (name, null);
        return (column, idx);
    }
}
