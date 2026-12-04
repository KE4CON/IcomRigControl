using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class ContestCatalogExpandedTests
{
    private static ContestDefinition Def(string name) =>
        ContestCatalog.BuiltInRules.First(r => r.Name == name).ToDefinition();

    private static QsoRecord Q(string call, string band, string mode, string exch = "", string? grid = null) => new(
        Callsign: call, FrequencyMHz: 14.0, Band: band, Mode: mode,
        DateTimeUtc: DateTime.UtcNow, RstSent: "59", RstReceived: "59",
        GridSquare: grid, ContestExchangeReceived: string.IsNullOrEmpty(exch) ? null : exch);

    [Fact]
    public void BuiltInCatalog_HasAllTiers_WithVerifiedRulesMetadata()
    {
        var names = ContestCatalog.BuiltInRules.Select(r => r.Name).ToList();
        foreach (var expected in new[]
        {
            "ARRL Field Day", "ARRL RTTY Roundup", "ARRL 10-Meter", "ARRL VHF (Jan/Jun/Sep)",
            "Winter Field Day", "ARRL International DX", "Illinois QSO Party", "CQ WW DX", "CQ WPX"
        })
            Assert.Contains(expected, names);

        // Every built-in must carry an official URL and a verified date (never guess).
        Assert.All(ContestCatalog.BuiltInRules, r =>
        {
            Assert.False(string.IsNullOrWhiteSpace(r.OfficialRulesUrl));
            Assert.False(string.IsNullOrWhiteSpace(r.RulesVerifiedOn));
        });
    }

    [Fact]
    public void TenMeter_PhoneTwoPoints_CwFourPoints()
    {
        var c = Def("ARRL 10-Meter");
        Assert.Equal(2, c.PointsForMode("USB"));
        Assert.Equal(4, c.PointsForMode("CW"));
        Assert.Equal(4, c.PointsForMode("RTTY"));
    }

    [Fact]
    public void TenMeter_MultipliersCountedPerMode()
    {
        var c = Def("ARRL 10-Meter");
        var qsos = new List<QsoRecord>
        {
            Q("W1AW", "10M", "USB", "59 IL"),
            Q("K1ABC", "10M", "CW", "599 IL"), // same state, different mode → a new mult
        };
        var r = ContestScoreCalculator.CalculateScore(c, qsos);
        Assert.Equal(2, r.Multipliers.Count);     // IL counts once per mode
        Assert.True(r.ClaimedScoreValid());
        Assert.Equal((2 + 4) * 2, r.ClaimedScore); // (2 phone + 4 cw) pts × 2 mults
    }

    [Fact]
    public void ArrlDx_CountryMultiplierPerBand_ExcludesHomeEntities()
    {
        var c = Def("ARRL International DX");
        var qsos = new List<QsoRecord>
        {
            Q("DL1ABC", "20M", "CW"),
            Q("DL1ABC", "40M", "CW"), // same entity, different band → a new mult
            Q("W1AW", "20M", "CW"),   // USA → not a multiplier for a W/VE op
        };
        var r = ContestScoreCalculator.CalculateScore(c, qsos);
        Assert.Equal(2, r.Multipliers.Count);   // Germany on 20M and 40M
        Assert.Equal(9, r.TotalPoints);         // 3 QSOs × 3 pts
        Assert.Equal(9 * 2, r.ClaimedScore);
    }

    [Fact]
    public void Vhf_GridMultiplierPerBand()
    {
        var c = Def("ARRL VHF (Jan/Jun/Sep)");
        var qsos = new List<QsoRecord>
        {
            Q("W1AW", "6M", "USB", "EN52"),
            Q("W1AW", "2M", "USB", "EN52"), // same grid, different band → new mult
        };
        var r = ContestScoreCalculator.CalculateScore(c, qsos);
        Assert.Equal(2, r.Multipliers.Count);
        Assert.Null(r.ClaimedScore);   // VHF points vary by band — no fabricated score
    }

    [Fact]
    public void CqWpx_CountsDistinctPrefixes_NoClaimedScore()
    {
        var c = Def("CQ WPX");
        var qsos = new List<QsoRecord>
        {
            Q("K5ZD", "20M", "CW", "59 001"),
            Q("W1AW/4", "20M", "CW", "59 002"),
            Q("K5ZD", "40M", "CW", "59 003"), // same prefix K5 on another band → still one prefix (Total scope)
        };
        var r = ContestScoreCalculator.CalculateScore(c, qsos);
        Assert.Equal(2, r.Multipliers.Count); // K5, W4
        Assert.Null(r.ClaimedScore);          // per-QSO points need continent/band geography
        Assert.Contains("continent", r.ScoreNote);
    }

    [Fact]
    public void CqWw_ZoneAndCountryPerBand()
    {
        var c = Def("CQ WW DX");
        var qsos = new List<QsoRecord>
        {
            Q("DL1ABC", "20M", "CW", "59 14"), // zone 14 + Germany
        };
        var r = ContestScoreCalculator.CalculateScore(c, qsos);
        Assert.Equal(2, r.Multipliers.Count); // one zone + one country
        Assert.Null(r.ClaimedScore);
    }

    [Fact]
    public void IllinoisQsoParty_PointsAndClaimedScore()
    {
        var c = Def("Illinois QSO Party");
        var qsos = new List<QsoRecord>
        {
            Q("W9XYZ", "40M", "USB", "59 COOK"), // phone 1 pt, county COOK
            Q("K9ABC", "40M", "CW", "599 DUPG"), // cw 2 pt, county DUPG
        };
        var r = ContestScoreCalculator.CalculateScore(c, qsos);
        Assert.Equal(3, r.TotalPoints);        // 1 + 2
        Assert.Equal(2, r.Multipliers.Count);  // COOK, DUPG
        Assert.Equal(6, r.ClaimedScore);       // 3 × 2
    }

    [Fact]
    public void Load_SeedsFileThenReadsIt_AndInvalidFileFallsBackToBuiltIns()
    {
        var dir = Path.Combine(Path.GetTempPath(), "IRC_Contests_" + Guid.NewGuid());
        var path = Path.Combine(dir, "contests.json");
        try
        {
            // First load seeds the file from built-ins, then reads it.
            var loaded = ContestCatalog.Load(path);
            Assert.True(File.Exists(path));
            Assert.Equal(ContestCatalog.BuiltInRules.Count, loaded.Count);

            // A corrupt file must fall back to the built-ins, never throw.
            File.WriteAllText(path, "{ this is not valid json");
            var fallback = ContestCatalog.Load(path);
            Assert.Equal(ContestCatalog.BuiltInRules.Count, fallback.Count);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public void FieldDay_DupeIsPerBandRegardlessOfMode_TenMeterIsPerMode()
    {
        var fd = Def("ARRL Field Day");
        var existing = new[] { Q("W1AW", "20M", "USB") };
        Assert.True(fd.IsDuplicate(existing, "W1AW", "20M", "CW")); // FD: any mode on the band is a dupe

        var tenM = Def("ARRL 10-Meter");
        var existing10 = new[] { Q("W1AW", "10M", "USB") };
        Assert.False(tenM.IsDuplicate(existing10, "W1AW", "10M", "CW")); // 10M: phone and CW are separate
        Assert.True(tenM.IsDuplicate(existing10, "W1AW", "10M", "LSB"));  // another phone QSO is a dupe
    }
}

internal static class ContestScoreResultTestExtensions
{
    // Small readability helper mirroring the definition's flag for the assertions above.
    public static bool ClaimedScoreValid(this ContestScoreResult r) => r.ClaimedScore != null;
}
