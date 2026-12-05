namespace IcomRigControl.Services;

/// <summary>
/// The result of parsing a cty.dat country file: the ready-to-use database plus
/// counts and any warnings. Parsing NEVER throws — a malformed record is skipped
/// and noted as a warning, so a bad download can't crash award tracking.
/// </summary>
public sealed record CtyParseResult(
    CtyDatabase Database,
    int EntityCount,
    int PrefixCount,
    int ExactCount,
    IReadOnlyList<string> Warnings);

/// <summary>
/// A parsed AD1C cty.dat country file, used to resolve a callsign to its DXCC
/// entity (country) exactly, across all ~340 entities — the full-coverage upgrade
/// from <see cref="DxccResolver"/>'s curated ~150-entity table.
///
/// FORMAT (grounded against fldigi's src/misc/dxcc.cxx parser and a real WSJT-X
/// cty.dat, 2026-12-04 — NOT assumed; see CLAUDE.md "never guess a technical value"):
///   * The file is a series of records separated by ';'.
///   * Each record starts with a header line of eight colon-terminated fields:
///         Name : CQzone : ITUzone : Continent : Lat : Lon : GMToffset : PrimaryPrefix :
///     (the primary prefix may carry a leading '*' flag — stripped here).
///   * After the header comes a comma-separated list of prefix/callsign aliases.
///   * An alias may carry override markers we don't need for entity NAMING and so
///     strip to recover the bare prefix: '(n)' CQ-zone, '[n]' ITU-zone, '&lt;lat/lon&gt;'
///     coordinates, '{aa}' continent, '~n~' GMT offset.
///   * An alias beginning with '=' is an EXACT callsign (e.g. '=W1AW', '=NH7RO/M').
///
/// LOOKUP (also per fldigi): an exact-callsign match wins first, then the longest
/// matching prefix (drop trailing characters until a prefix hits).
/// </summary>
public sealed class CtyDatabase
{
    // Exact callsigns (the '=' entries), already uppercased, '=' removed. e.g. "W1AW".
    private readonly Dictionary<string, string> _exact;
    // Prefix -> entity, already uppercased. Longest match is chosen at lookup time.
    private readonly Dictionary<string, string> _prefix;

    private CtyDatabase(Dictionary<string, string> exact, Dictionary<string, string> prefix)
    {
        _exact = exact;
        _prefix = prefix;
    }

    /// Number of distinct exact-callsign entries.
    public int ExactCount => _exact.Count;
    /// Number of distinct prefix entries.
    public int PrefixCount => _prefix.Count;

    /// The entity for an exact callsign match, or null. <paramref name="call"/> must
    /// already be trimmed and upper-cased by the caller.
    public string? LookupExact(string call) =>
        _exact.TryGetValue(call, out string? e) ? e : null;

    /// The entity for the longest matching prefix, or null. <paramref name="call"/>
    /// must already be trimmed and upper-cased by the caller.
    public string? LookupPrefix(string call)
    {
        for (int len = call.Length; len >= 1; len--)
        {
            if (_prefix.TryGetValue(call[..len], out string? e)) return e;
        }
        return null;
    }

    // Any of these starts an override marker inside an alias; the bare prefix is the
    // text before the first one.
    private static readonly char[] MarkerStarts = ['(', '[', '<', '{', '~'];

    /// <summary>
    /// Parse cty.dat text into a <see cref="CtyDatabase"/>. Never throws; a record it
    /// can't read is skipped and reported in <see cref="CtyParseResult.Warnings"/>.
    /// </summary>
    public static CtyParseResult Parse(string? text)
    {
        var exact = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var prefix = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var warnings = new List<string>();
        int entityCount = 0;

        if (string.IsNullOrWhiteSpace(text))
        {
            warnings.Add("The country file was empty.");
            return new CtyParseResult(new CtyDatabase(exact, prefix), 0, 0, 0, warnings);
        }

        // Records are separated by ';'.
        foreach (string rawRecord in text.Split(';'))
        {
            string record = rawRecord.Trim();
            if (record.Length == 0) continue;

            // Header = the first eight ':'-delimited fields; the alias list is
            // everything after the eighth colon. Aliases never contain ':', so a
            // plain split is safe.
            string[] parts = record.Split(':');
            if (parts.Length < 9)
            {
                // Not a full header + alias list — skip, but don't fail the whole file.
                warnings.Add($"Skipped a record with too few fields: \"{Truncate(record, 40)}\"");
                continue;
            }

            string entity = parts[0].Trim();
            if (entity.Length == 0)
            {
                warnings.Add("Skipped a record with no entity name.");
                continue;
            }
            entityCount++;

            // The primary prefix (field 8) is itself a prefix for the entity; add it
            // too in case it isn't repeated in the alias list. A leading '*' is a WAE
            // flag, not part of the prefix.
            string primary = parts[7].Trim().TrimStart('*');
            AddPrefixAlias(primary, entity, prefix);

            // Alias list: everything after the 8th colon (parts[8..] rejoined, though
            // there should be no further colons).
            string aliasBlob = string.Join(':', parts[8..]);
            foreach (string rawAlias in aliasBlob.Split(','))
            {
                string alias = rawAlias.Trim();
                if (alias.Length == 0) continue;

                if (alias[0] == '=')
                {
                    // Exact callsign (keep any '/suffix'); strip trailing markers.
                    string core = StripMarkers(alias[1..]);
                    if (core.Length > 0) exact[core] = entity;
                }
                else
                {
                    AddPrefixAlias(alias, entity, prefix);
                }
            }
        }

        return new CtyParseResult(
            new CtyDatabase(exact, prefix),
            entityCount, prefix.Count, exact.Count, warnings);
    }

    private static void AddPrefixAlias(string alias, string entity, Dictionary<string, string> prefix)
    {
        string core = StripMarkers(alias);
        if (core.Length > 0) prefix[core] = entity;
    }

    // The bare prefix is the text before the first override marker.
    private static string StripMarkers(string alias)
    {
        int idx = alias.IndexOfAny(MarkerStarts);
        string core = idx >= 0 ? alias[..idx] : alias;
        return core.Trim();
    }

    private static string Truncate(string s, int max) =>
        s.Length <= max ? s : s[..max] + "…";
}
