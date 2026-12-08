namespace IcomRigControl.Services;

/// <summary>A labeled count (e.g. a band or mode and how many QSOs used it).</summary>
public sealed record CategoryCount(string Label, int Count);

/// <summary>A per-year count (QSOs in that year, or cumulative entities by that year).</summary>
public sealed record YearCount(int Year, int Count);

/// <summary>
/// A snapshot of logbook statistics computed from a set of QSOs. Everything here is a
/// plain tally — no radio, no I/O — so it's fully unit-testable.
/// </summary>
public sealed record AnalyticsReport(
    int TotalQsos,
    DateTime? FirstQso,
    DateTime? LastQso,
    int UniqueCallsigns,
    int DxccEntities,
    int StatesWorked,
    int GridsWorked,
    IReadOnlyList<CategoryCount> ByBand,
    IReadOnlyList<CategoryCount> ByMode,
    IReadOnlyList<YearCount> ByYear,
    IReadOnlyList<int> ByUtcHour,              // always 24 entries, hour 0..23 UTC
    IReadOnlyList<YearCount> EntityGrowthByYear,
    IReadOnlyList<CategoryCount> TopEntities,
    IReadOnlyList<CategoryCount> ByDayOfWeek,  // always 7 entries, Sunday..Saturday (UTC)
    IReadOnlyList<CategoryCount> ByMonthOfYear,// always 12 entries, January..December (UTC)
    int ActiveDays,                            // distinct UTC calendar dates with a QSO
    DateTime? BestDay,                         // the UTC date with the most QSOs (null if none)
    int BestDayCount,                          // how many QSOs on that best day
    int LongestDailyStreak,                    // longest run of consecutive active calendar days
    double AvgQsosPerActiveDay)                // TotalQsos / ActiveDays (0 if none)
{
    // Sunday-first day names and January-first month names, so the empty report and the
    // Analyze pass share one source for the fixed-length, always-present label lists.
    internal static readonly string[] DayNames =
        { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };
    internal static readonly string[] MonthNames =
        { "January", "February", "March", "April", "May", "June",
          "July", "August", "September", "October", "November", "December" };

    /// An empty report (no QSOs), with valid fixed-length hour/day/month histograms.
    public static AnalyticsReport Empty { get; } = new(
        0, null, null, 0, 0, 0, 0,
        Array.Empty<CategoryCount>(), Array.Empty<CategoryCount>(),
        Array.Empty<YearCount>(), new int[24],
        Array.Empty<YearCount>(), Array.Empty<CategoryCount>(),
        DayNames.Select(d => new CategoryCount(d, 0)).ToArray(),
        MonthNames.Select(m => new CategoryCount(m, 0)).ToArray(),
        0, null, 0, 0, 0.0);
}

/// <summary>
/// Computes logbook analytics — QSOs over time, band/mode breakdowns, active hours
/// (by UTC), DXCC-entity growth, and totals — from the operator's own log. Pure
/// computation over the local backup-of-record, so it needs no hardware and is fully
/// testable. DXCC entities use the shared <see cref="DxccResolver"/>, so loading a
/// cty.dat makes the entity figures exact here too.
/// </summary>
public static class LogAnalytics
{
    // The 50 US states + DC, for a Worked-All-States-consistent "states worked" tally.
    private static readonly HashSet<string> UsStates = new(StringComparer.OrdinalIgnoreCase)
    {
        "AL","AK","AZ","AR","CA","CO","CT","DE","FL","GA","HI","ID","IL","IN","IA","KS",
        "KY","LA","ME","MD","MA","MI","MN","MS","MO","MT","NE","NV","NH","NJ","NM","NY",
        "NC","ND","OH","OK","OR","PA","RI","SC","SD","TN","TX","UT","VT","VA","WA","WV",
        "WI","WY","DC"
    };

    /// <summary>Compute a report from a set of QSOs. Null or empty yields an empty report.</summary>
    public static AnalyticsReport Analyze(IEnumerable<QsoRecord>? qsos)
    {
        if (qsos is null) return AnalyticsReport.Empty;
        var list = qsos as IReadOnlyList<QsoRecord> ?? qsos.ToList();
        if (list.Count == 0) return AnalyticsReport.Empty;

        var byBand = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var byMode = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var byYear = new Dictionary<int, int>();
        var byHour = new int[24];
        var byDow = new int[7];     // Sunday..Saturday (UTC)
        var byMonth = new int[12];  // January..December (UTC)
        // QSOs per distinct UTC calendar date, for active-days / best-day / streak records.
        var byDate = new Dictionary<DateTime, int>();
        var calls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var states = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var grids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var entityCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        // First year each entity was worked, for the cumulative growth curve.
        var entityFirstYear = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        DateTime first = DateTime.MaxValue, last = DateTime.MinValue;

        foreach (QsoRecord q in list)
        {
            if (q.DateTimeUtc < first) first = q.DateTimeUtc;
            if (q.DateTimeUtc > last) last = q.DateTimeUtc;

            Bump(byBand, Clean(q.Band, "(none)"));
            Bump(byMode, Clean(q.Mode, "(none)"));

            int year = q.DateTimeUtc.Year;
            byYear[year] = byYear.GetValueOrDefault(year) + 1;

            int hour = q.DateTimeUtc.Hour;
            if (hour is >= 0 and < 24) byHour[hour]++;

            byDow[(int)q.DateTimeUtc.DayOfWeek]++;   // DayOfWeek: Sunday=0..Saturday=6
            byMonth[q.DateTimeUtc.Month - 1]++;      // Month: 1..12

            DateTime date = q.DateTimeUtc.Date;
            byDate[date] = byDate.GetValueOrDefault(date) + 1;

            if (!string.IsNullOrWhiteSpace(q.Callsign))
                calls.Add(q.Callsign.Trim());

            if (!string.IsNullOrWhiteSpace(q.State) && UsStates.Contains(q.State.Trim()))
                states.Add(q.State.Trim());

            if (!string.IsNullOrWhiteSpace(q.GridSquare))
            {
                // Normalize to the 4-character field so "FN31" and "FN31pr" count once.
                string g = q.GridSquare.Trim();
                grids.Add(g.Length >= 4 ? g[..4] : g);
            }

            string entity = DxccResolver.Resolve(q.Callsign);
            if (!string.Equals(entity, "Unknown", StringComparison.OrdinalIgnoreCase))
            {
                Bump(entityCounts, entity);
                if (!entityFirstYear.TryGetValue(entity, out int fy) || year < fy)
                    entityFirstYear[entity] = year;
            }
        }

        // QSOs over time: every year from first to last, including zero years, so the
        // chart has no gaps.
        var years = new List<YearCount>();
        for (int y = first.Year; y <= last.Year; y++)
            years.Add(new YearCount(y, byYear.GetValueOrDefault(y)));

        // DXCC growth: cumulative distinct entities worked by the end of each year.
        var growth = new List<YearCount>();
        int cumulative = 0;
        for (int y = first.Year; y <= last.Year; y++)
        {
            cumulative += entityFirstYear.Count(kv => kv.Value == y);
            growth.Add(new YearCount(y, cumulative));
        }

        // Operating records over distinct active calendar dates.
        int activeDays = byDate.Count;
        DateTime? bestDay = null;
        int bestDayCount = 0;
        foreach (var kv in byDate)
        {
            // Earliest date wins a tie, so the result is deterministic.
            if (kv.Value > bestDayCount || (kv.Value == bestDayCount && (bestDay is null || kv.Key < bestDay)))
            {
                bestDayCount = kv.Value;
                bestDay = kv.Key;
            }
        }

        // Longest run of consecutive active calendar days (gaps reset the run).
        int longestStreak = 0, currentStreak = 0;
        DateTime? prevDay = null;
        foreach (DateTime day in byDate.Keys.OrderBy(d => d))
        {
            currentStreak = (prevDay is DateTime p && day == p.AddDays(1)) ? currentStreak + 1 : 1;
            if (currentStreak > longestStreak) longestStreak = currentStreak;
            prevDay = day;
        }

        return new AnalyticsReport(
            TotalQsos: list.Count,
            FirstQso: first,
            LastQso: last,
            UniqueCallsigns: calls.Count,
            DxccEntities: entityCounts.Count,
            StatesWorked: states.Count,
            GridsWorked: grids.Count,
            ByBand: Ranked(byBand),
            ByMode: Ranked(byMode),
            ByYear: years,
            ByUtcHour: byHour,
            EntityGrowthByYear: growth,
            TopEntities: Ranked(entityCounts, top: 15),
            ByDayOfWeek: AnalyticsReport.DayNames.Select((d, i) => new CategoryCount(d, byDow[i])).ToList(),
            ByMonthOfYear: AnalyticsReport.MonthNames.Select((m, i) => new CategoryCount(m, byMonth[i])).ToList(),
            ActiveDays: activeDays,
            BestDay: bestDay,
            BestDayCount: bestDayCount,
            LongestDailyStreak: longestStreak,
            AvgQsosPerActiveDay: activeDays > 0 ? (double)list.Count / activeDays : 0.0);
    }

    private static void Bump(Dictionary<string, int> d, string key) =>
        d[key] = d.GetValueOrDefault(key) + 1;

    private static string Clean(string? s, string fallback) =>
        string.IsNullOrWhiteSpace(s) ? fallback : s.Trim().ToUpperInvariant();

    // Sort by count descending, then label, for a stable, readable breakdown.
    private static IReadOnlyList<CategoryCount> Ranked(Dictionary<string, int> d, int? top = null)
    {
        IEnumerable<CategoryCount> ranked = d
            .Select(kv => new CategoryCount(kv.Key, kv.Value))
            .OrderByDescending(c => c.Count)
            .ThenBy(c => c.Label, StringComparer.OrdinalIgnoreCase);
        if (top is int n) ranked = ranked.Take(n);
        return ranked.ToList();
    }
}
