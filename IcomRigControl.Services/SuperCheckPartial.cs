namespace IcomRigControl.Services;

/// <summary>
/// Super-Check-Partial (SCP): as the operator types part of a callsign, suggest the
/// full callsigns that contain what has been typed so far, so a weak or fragmentary
/// copy can be completed from stations that are known to be on (your own log) or that
/// commonly show up (an optional MASTER.SCP master list — see <see cref="MasterScpStore"/>).
///
/// This is the standard contest-logging aid. It is a pure matcher over a candidate
/// set — no I/O — so it is deterministic and unit tested. Ranking, best first:
///   1. an exact match of the whole fragment,
///   2. a callsign that STARTS WITH the fragment,
///   3. a callsign that merely CONTAINS the fragment,
/// and within each rank, shorter callsigns first, then alphabetical. Results are
/// uppercased and de-duplicated. A fragment shorter than two characters returns
/// nothing (one letter would match almost everything and is not useful).
/// </summary>
public static class SuperCheckPartial
{
    public static IReadOnlyList<string> Match(string? fragment, IEnumerable<string> candidates, int max = 20)
    {
        string frag = (fragment ?? "").Trim().ToUpperInvariant();
        if (frag.Length < 2) return System.Array.Empty<string>();

        var seen = new HashSet<string>(System.StringComparer.Ordinal);
        var scored = new List<(string Call, int Rank)>();

        foreach (var raw in candidates)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            string call = raw.Trim().ToUpperInvariant();
            int idx = call.IndexOf(frag, System.StringComparison.Ordinal);
            if (idx < 0) continue;
            if (!seen.Add(call)) continue;

            int rank = call == frag ? 0 : idx == 0 ? 1 : 2;
            scored.Add((call, rank));
        }

        return scored
            .OrderBy(s => s.Rank)
            .ThenBy(s => s.Call.Length)
            .ThenBy(s => s.Call, System.StringComparer.Ordinal)
            .Take(max)
            .Select(s => s.Call)
            .ToList();
    }
}
