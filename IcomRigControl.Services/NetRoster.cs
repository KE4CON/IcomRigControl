using System;
using System.Collections.Generic;
using System.Linq;

namespace IcomRigControl.Services;

/// <summary>What one column of a roster file holds.</summary>
public enum RosterField
{
    /// <summary>Not read (a column the address book has no box for).</summary>
    Ignore = 0,
    Callsign,
    /// <summary>The whole name, or the first name when there is a separate last-name column.</summary>
    Name,
    LastName,
    Location,
    State,
    County,
    Notes,
}

/// <summary>A roster file as read, before anything is saved: its headings (if it has a heading row) and its rows.</summary>
public sealed record RosterTable(IReadOnlyList<string> Headings, IReadOnlyList<IReadOnlyList<string>> Rows, bool HasHeadingRow,
    IReadOnlyList<int> LineNumbers)
{
    /// <summary>How many columns the widest row has.</summary>
    public int ColumnCount => Math.Max(Headings.Count, Rows.Count == 0 ? 0 : Rows.Max(r => r.Count));
}

/// <summary>How a roster file was added to the member list.</summary>
public sealed record RosterMergeResult(IReadOnlyList<NetRegular> Members, int Added, int Updated);

/// <summary>
/// Loading a club roster (a CSV or tab-separated file, e.g. saved from a spreadsheet) into the
/// member list, in steps the window can show before anything is saved: <see cref="Read"/> the
/// file, <see cref="GuessFields"/> which column is which from its headings (in any order),
/// let the NCO correct that, then <see cref="Apply"/> and <see cref="Merge"/>. A file with no
/// heading row is taken in the old fixed order (call, name, location, state, county). The
/// address book's own corrections are applied after the member list, so they still win.
/// Pure text handling: no disk, no radio.
/// </summary>
public static class NetRoster
{
    /// <summary>The heading row of the blank roster file the address book offers to save.</summary>
    public const string TemplateHeadings = "Call,Name,Location,State,County,Notes";

    /// <summary>The order used for a file with no heading row (the order Net Control has always read).</summary>
    public static IReadOnlyList<RosterField> NoHeadingOrder { get; } =
        new[] { RosterField.Callsign, RosterField.Name, RosterField.Location, RosterField.State, RosterField.County, RosterField.Notes };

    /// <summary>The choices for a column, in the order the window lists them, with the words it shows.</summary>
    public static IReadOnlyList<(RosterField Field, string Label)> Choices { get; } = new[]
    {
        (RosterField.Ignore, "(don't use)"),
        (RosterField.Callsign, "Call"),
        (RosterField.Name, "Name (or first name)"),
        (RosterField.LastName, "Last name"),
        (RosterField.Location, "Location (city)"),
        (RosterField.State, "State"),
        (RosterField.County, "County"),
        (RosterField.Notes, "Notes"),
    };

    // Heading words matched to each field (compared without spaces, dots, dashes or underscores, any case).
    private static readonly (RosterField Field, string[] Words)[] HeadingWords =
    {
        (RosterField.Callsign, new[] { "call", "callsign", "calls", "station", "stationcall", "amateurcall", "ham call" }),
        (RosterField.LastName, new[] { "lastname", "last", "surname", "familyname" }),
        (RosterField.Name, new[] { "name", "firstname", "first", "fullname", "operator", "op", "opname", "givenname", "nickname", "handle" }),
        (RosterField.Location, new[] { "location", "city", "town", "qth", "place" }),
        (RosterField.State, new[] { "state", "st", "province", "prov" }),
        (RosterField.County, new[] { "county", "parish", "cnty" }),
        (RosterField.Notes, new[] { "notes", "note", "comment", "comments", "remarks", "remark", "info" }),
    };

    private static string Key(string heading) =>
        new string((heading ?? "").Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

    /// <summary>
    /// Reads the file's rows (commas or tabs, "quoted, fields" allowed). Blank lines and lines
    /// starting with # are skipped. The first row is a heading row unless its first field looks
    /// like a callsign and none of its fields is a known heading.
    /// </summary>
    public static RosterTable Read(string? text)
    {
        var rows = new List<IReadOnlyList<string>>();
        var lineNumbers = new List<int>();
        string[] lines = (text ?? "").TrimStart('\uFEFF').Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        for (int n = 0; n < lines.Length; n++)
        {
            string line = lines[n].Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;
            rows.Add(NetLog.SplitListLine(line));
            lineNumbers.Add(n + 1);
        }
        if (rows.Count == 0) return new RosterTable(Array.Empty<string>(), rows, false, lineNumbers);
        var first = rows[0];
        bool anyHeading = first.Any(f => FieldForHeading(f) != RosterField.Ignore);
        bool firstIsCall = first.Count > 0 && NetLog.LooksLikeCallsign(first[0]);
        bool heading = anyHeading || !firstIsCall;
        return heading
            ? new RosterTable(first, rows.Skip(1).ToList(), true, lineNumbers.Skip(1).ToList())
            : new RosterTable(Array.Empty<string>(), rows, false, lineNumbers);
    }

    /// <summary>The field a heading names, or Ignore when it is not one the address book knows.</summary>
    public static RosterField FieldForHeading(string? heading)
    {
        string k = Key(heading ?? "");
        if (k.Length == 0) return RosterField.Ignore;
        foreach (var (field, words) in HeadingWords)
            if (words.Any(w => Key(w) == k)) return field;
        return RosterField.Ignore;
    }

    /// <summary>
    /// The best guess at what each column holds: from the headings when the file has them (each
    /// field used once, first column wins), else <see cref="NoHeadingOrder"/>. When a heading row
    /// names no call column, the first column whose values look like callsigns is used.
    /// </summary>
    public static IReadOnlyList<RosterField> GuessFields(RosterTable table)
    {
        int n = table.ColumnCount;
        var fields = new RosterField[n];
        if (!table.HasHeadingRow)
        {
            for (int i = 0; i < n; i++) fields[i] = i < NoHeadingOrder.Count ? NoHeadingOrder[i] : RosterField.Ignore;
            return fields;
        }
        var used = new HashSet<RosterField>();
        for (int i = 0; i < n; i++)
        {
            var f = i < table.Headings.Count ? FieldForHeading(table.Headings[i]) : RosterField.Ignore;
            fields[i] = f != RosterField.Ignore && used.Add(f) ? f : RosterField.Ignore;
        }
        if (!used.Contains(RosterField.Callsign))
        {
            for (int i = 0; i < n; i++)
            {
                var values = table.Rows.Select(r => i < r.Count ? r[i] : "").Where(v => v.Trim().Length > 0).ToList();
                if (fields[i] == RosterField.Ignore && values.Count > 0 && values.Count(NetLog.LooksLikeCallsign) * 2 > values.Count)
                {
                    fields[i] = RosterField.Callsign;
                    break;
                }
            }
        }
        return fields;
    }

    /// <summary>
    /// Why the chosen columns can't be used, or null when they can: there must be exactly one
    /// Call column, and no other field may be chosen twice.
    /// </summary>
    public static string? CheckFields(IReadOnlyList<RosterField> fields)
    {
        int calls = fields.Count(f => f == RosterField.Callsign);
        if (calls == 0) return "Pick which column holds the callsigns (set one column to Call).";
        var twice = fields.Where(f => f != RosterField.Ignore).GroupBy(f => f).FirstOrDefault(g => g.Count() > 1);
        if (twice is not null) return $"Two columns are set to {Label(twice.Key)}. Set one of them to something else, or to (don't use).";
        return null;
    }

    public static string Label(RosterField f) => Choices.First(c => c.Field == f).Label;

    /// <summary>
    /// Turns the rows into stations using the chosen columns. A row whose call doesn't look like a
    /// callsign, or a call listed twice (the first one is kept), is skipped and named in the
    /// problems, so nothing is dropped silently. State is kept in capitals; a first and last name
    /// are joined with a space.
    /// </summary>
    public static (IReadOnlyList<NetRegular> Members, IReadOnlyList<string> Problems) Apply(RosterTable table, IReadOnlyList<RosterField> fields)
    {
        var members = new List<NetRegular>();
        var problems = new List<string>();
        if (CheckFields(fields) is string bad) { problems.Add(bad); return (members, problems); }
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int n = 0; n < table.Rows.Count; n++)
        {
            var row = table.Rows[n];
            string Get(RosterField f)
            {
                int i = IndexOf(fields, f);
                return i >= 0 && i < row.Count ? row[i].Trim() : "";
            }
            string rawCall = Get(RosterField.Callsign);
            string call = NetLog.NormalizeCall(rawCall);
            if (!NetLog.LooksLikeCallsign(call))
            {
                problems.Add($"Line {table.LineNumbers[n]}: \"{rawCall}\" is not a callsign, so the line was skipped.");
                continue;
            }
            if (!seen.Add(call))
            {
                problems.Add($"Line {table.LineNumbers[n]}: {call} is listed twice; the first line was kept.");
                continue;
            }
            string name = string.Join(" ", new[] { Get(RosterField.Name), Get(RosterField.LastName) }.Where(x => x.Length > 0));
            members.Add(new NetRegular(call, name, Get(RosterField.Location), Get(RosterField.State).ToUpperInvariant(),
                Get(RosterField.County), Notes: Get(RosterField.Notes)));
        }
        return (members, problems);
    }

    private static int IndexOf(IReadOnlyList<RosterField> fields, RosterField f)
    {
        for (int i = 0; i < fields.Count; i++) if (fields[i] == f) return i;
        return -1;
    }

    /// <summary>
    /// Adds the stations read from a file to the member list, or replaces the list with them.
    /// When adding, a station already on the list takes the file's details where the file has a
    /// value and keeps its own where the file's box is blank (a second club's roster with fewer
    /// columns never wipes anything out). The list comes back sorted by callsign.
    /// </summary>
    public static RosterMergeResult Merge(IReadOnlyList<NetRegular> existing, IReadOnlyList<NetRegular> incoming, bool replace)
    {
        if (replace)
            return new RosterMergeResult(incoming.OrderBy(m => m.Callsign, StringComparer.Ordinal).ToList(), incoming.Count, 0);
        var map = new Dictionary<string, NetRegular>(StringComparer.Ordinal);
        foreach (var m in existing) map[NetLog.NormalizeCall(m.Callsign)] = m;
        int added = 0, updated = 0;
        foreach (var m in incoming)
        {
            string call = NetLog.NormalizeCall(m.Callsign);
            if (map.TryGetValue(call, out var old))
            {
                map[call] = old with
                {
                    Name = Keep(m.Name, old.Name),
                    Location = Keep(m.Location, old.Location),
                    State = Keep(m.State, old.State),
                    County = Keep(m.County, old.County),
                    Notes = Keep(m.Notes, old.Notes),
                };
                updated++;
            }
            else
            {
                map[call] = m with { Callsign = call };
                added++;
            }
        }
        return new RosterMergeResult(map.Values.OrderBy(m => m.Callsign, StringComparer.Ordinal).ToList(), added, updated);
    }

    private static string Keep(string? newer, string older) => string.IsNullOrWhiteSpace(newer) ? older : newer.Trim();
}
