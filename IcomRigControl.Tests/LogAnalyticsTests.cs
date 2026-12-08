using System;
using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// LogAnalytics is a pure tally over QsoRecords — no radio, no I/O. These tests pin
/// the band/mode breakdowns, QSOs-over-time (including gap years), UTC active-hours
/// histogram, DXCC entity count + cumulative growth, and the unique-callsign/state/
/// grid totals. DxccResolver is used with no cty.dat loaded, so entities come from the
/// curated table (deterministic here).
/// </summary>
// Uses DxccResolver (process-wide LoadedCty), so serialize with the other DXCC tests.
[Collection("DxccGlobal")]
public class LogAnalyticsTests
{
    private static QsoRecord Qso(string call, string band, string mode, DateTime utc,
        string? grid = null, string? state = null) =>
        new(call, 14.074, band, mode, utc, "59", "59", GridSquare: grid, State: state);

    [Fact]
    public void Empty_ReturnsEmptyReport_WithValidHourHistogram()
    {
        AnalyticsReport r = LogAnalytics.Analyze(Array.Empty<QsoRecord>());
        Assert.Equal(0, r.TotalQsos);
        Assert.Null(r.FirstQso);
        Assert.Equal(24, r.ByUtcHour.Count);
        Assert.All(r.ByUtcHour, h => Assert.Equal(0, h));
        Assert.Empty(r.ByBand);
        // Day-of-week and month histograms are always present and full-length, even empty.
        Assert.Equal(7, r.ByDayOfWeek.Count);
        Assert.Equal("Sunday", r.ByDayOfWeek[0].Label);
        Assert.All(r.ByDayOfWeek, d => Assert.Equal(0, d.Count));
        Assert.Equal(12, r.ByMonthOfYear.Count);
        Assert.Equal("January", r.ByMonthOfYear[0].Label);
        Assert.Equal("December", r.ByMonthOfYear[11].Label);
        // Operating records are all zero/null with no QSOs.
        Assert.Equal(0, r.ActiveDays);
        Assert.Null(r.BestDay);
        Assert.Equal(0, r.LongestDailyStreak);
        Assert.Equal(0.0, r.AvgQsosPerActiveDay);
    }

    [Fact]
    public void Null_ReturnsEmptyReport() =>
        Assert.Equal(0, LogAnalytics.Analyze(null).TotalQsos);

    [Fact]
    public void BandAndMode_AreTalliedAndRankedByCount()
    {
        var qsos = new[]
        {
            Qso("W1AW", "20M", "SSB", new DateTime(2024, 1, 1, 12, 0, 0, DateTimeKind.Utc)),
            Qso("K5XYZ", "20M", "CW",  new DateTime(2024, 1, 1, 13, 0, 0, DateTimeKind.Utc)),
            Qso("N0ABC", "40M", "SSB", new DateTime(2024, 1, 1, 14, 0, 0, DateTimeKind.Utc)),
            Qso("G3ABC", "20M", "SSB", new DateTime(2024, 1, 1, 15, 0, 0, DateTimeKind.Utc)),
        };
        AnalyticsReport r = LogAnalytics.Analyze(qsos);

        Assert.Equal(4, r.TotalQsos);
        // 20M (3) ranks before 40M (1).
        Assert.Equal("20M", r.ByBand[0].Label);
        Assert.Equal(3, r.ByBand[0].Count);
        Assert.Equal("40M", r.ByBand[1].Label);
        // SSB (3) before CW (1).
        Assert.Equal("SSB", r.ByMode[0].Label);
        Assert.Equal(3, r.ByMode[0].Count);
    }

    [Fact]
    public void QsosOverTime_FillsGapYearsWithZero()
    {
        var qsos = new[]
        {
            Qso("W1AW", "20M", "SSB", new DateTime(2022, 6, 1, 0, 0, 0, DateTimeKind.Utc)),
            Qso("K5XYZ", "20M", "SSB", new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc)),
        };
        AnalyticsReport r = LogAnalytics.Analyze(qsos);

        // 2022, 2023 (gap), 2024 — three entries, the middle one zero.
        Assert.Equal(3, r.ByYear.Count);
        Assert.Equal(new[] { 2022, 2023, 2024 }, r.ByYear.Select(y => y.Year));
        Assert.Equal(new[] { 1, 0, 1 }, r.ByYear.Select(y => y.Count));
    }

    [Fact]
    public void ActiveHours_CountByUtcHour()
    {
        var qsos = new[]
        {
            Qso("W1AW", "20M", "SSB", new DateTime(2024, 1, 1, 14, 30, 0, DateTimeKind.Utc)),
            Qso("K5XYZ", "20M", "SSB", new DateTime(2024, 1, 2, 14, 5, 0, DateTimeKind.Utc)),
            Qso("N0ABC", "20M", "SSB", new DateTime(2024, 1, 1, 2, 0, 0, DateTimeKind.Utc)),
        };
        AnalyticsReport r = LogAnalytics.Analyze(qsos);
        Assert.Equal(2, r.ByUtcHour[14]);
        Assert.Equal(1, r.ByUtcHour[2]);
        Assert.Equal(0, r.ByUtcHour[0]);
    }

    [Fact]
    public void Entities_CountedDistinct_AndGrowCumulatively()
    {
        var qsos = new[]
        {
            Qso("W1AW",  "20M", "SSB", new DateTime(2022, 1, 1, 0, 0, 0, DateTimeKind.Utc)), // US
            Qso("K5XYZ", "20M", "SSB", new DateTime(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc)), // US again
            Qso("G3ABC", "20M", "SSB", new DateTime(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc)), // England
            Qso("DL1AB", "20M", "SSB", new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)), // Germany
        };
        AnalyticsReport r = LogAnalytics.Analyze(qsos);

        Assert.Equal(3, r.DxccEntities);                 // US, England, Germany
        // Cumulative: 2022 -> 1 (US), 2023 -> 2 (+England), 2024 -> 3 (+Germany).
        Assert.Equal(new[] { 1, 2, 3 }, r.EntityGrowthByYear.Select(y => y.Count));
        Assert.Equal("United States", r.TopEntities[0].Label);
        Assert.Equal(2, r.TopEntities[0].Count);
    }

    [Fact]
    public void Totals_UniqueCallsStatesGrids()
    {
        var qsos = new[]
        {
            Qso("W1AW", "20M", "SSB", new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc), "FN31pr", "CT"),
            Qso("W1AW", "40M", "CW",  new DateTime(2024, 1, 2, 0, 0, 0, DateTimeKind.Utc), "FN31", "CT"),  // dup call/grid/state
            Qso("K5XYZ", "20M", "SSB", new DateTime(2024, 1, 3, 0, 0, 0, DateTimeKind.Utc), "EM12", "TX"),
            Qso("N0ABC", "20M", "SSB", new DateTime(2024, 1, 4, 0, 0, 0, DateTimeKind.Utc), null, "ZZ"),   // ZZ not a US state
        };
        AnalyticsReport r = LogAnalytics.Analyze(qsos);

        Assert.Equal(3, r.UniqueCallsigns);  // W1AW, K5XYZ, N0ABC
        Assert.Equal(2, r.StatesWorked);     // CT, TX (ZZ ignored)
        Assert.Equal(2, r.GridsWorked);      // FN31 (normalized from FN31pr+FN31), EM12
    }

    [Fact]
    public void DayOfWeekAndMonth_AreTalliedByUtc()
    {
        var qsos = new[]
        {
            // 2024-01-01 is a Monday (UTC); 2024-01-06 is a Saturday.
            Qso("W1AW",  "20M", "SSB", new DateTime(2024, 1, 1, 12, 0, 0, DateTimeKind.Utc)), // Mon, Jan
            Qso("K5XYZ", "20M", "SSB", new DateTime(2024, 1, 1, 13, 0, 0, DateTimeKind.Utc)), // Mon, Jan
            Qso("N0ABC", "20M", "SSB", new DateTime(2024, 1, 6, 14, 0, 0, DateTimeKind.Utc)), // Sat, Jan
            Qso("G3ABC", "20M", "SSB", new DateTime(2024, 3, 2, 14, 0, 0, DateTimeKind.Utc)), // Sat, Mar
        };
        AnalyticsReport r = LogAnalytics.Analyze(qsos);

        // Monday is index 1 (Sunday=0); Saturday is index 6.
        Assert.Equal("Monday", r.ByDayOfWeek[1].Label);
        Assert.Equal(2, r.ByDayOfWeek[1].Count);
        Assert.Equal("Saturday", r.ByDayOfWeek[6].Label);
        Assert.Equal(2, r.ByDayOfWeek[6].Count);
        Assert.Equal(0, r.ByDayOfWeek[0].Count);  // no Sunday QSOs

        // January index 0 has three, March index 2 has one.
        Assert.Equal(3, r.ByMonthOfYear[0].Count);
        Assert.Equal(1, r.ByMonthOfYear[2].Count);
        Assert.Equal(0, r.ByMonthOfYear[1].Count); // no February QSOs
    }

    [Fact]
    public void OperatingRecords_ActiveDaysBestDayStreakAndAverage()
    {
        var qsos = new[]
        {
            // Jan 1: 3 QSOs (the best day). Jan 2: 1. Jan 3: 1. -> a 3-day streak.
            Qso("A1", "20M", "SSB", new DateTime(2024, 1, 1, 1, 0, 0, DateTimeKind.Utc)),
            Qso("A2", "20M", "SSB", new DateTime(2024, 1, 1, 2, 0, 0, DateTimeKind.Utc)),
            Qso("A3", "20M", "SSB", new DateTime(2024, 1, 1, 3, 0, 0, DateTimeKind.Utc)),
            Qso("B1", "20M", "SSB", new DateTime(2024, 1, 2, 1, 0, 0, DateTimeKind.Utc)),
            Qso("C1", "20M", "SSB", new DateTime(2024, 1, 3, 1, 0, 0, DateTimeKind.Utc)),
            // Jan 10: 1 (a gap breaks the streak).
            Qso("D1", "20M", "SSB", new DateTime(2024, 1, 10, 1, 0, 0, DateTimeKind.Utc)),
        };
        AnalyticsReport r = LogAnalytics.Analyze(qsos);

        Assert.Equal(4, r.ActiveDays);                       // Jan 1,2,3,10
        Assert.Equal(new DateTime(2024, 1, 1), r.BestDay);
        Assert.Equal(3, r.BestDayCount);
        Assert.Equal(3, r.LongestDailyStreak);               // Jan 1-2-3
        Assert.Equal(6.0 / 4.0, r.AvgQsosPerActiveDay, 3);   // 6 QSOs / 4 active days
    }
}
