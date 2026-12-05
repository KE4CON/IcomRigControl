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
}
