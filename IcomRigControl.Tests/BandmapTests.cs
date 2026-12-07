using System;
using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class BandmapTests
{
    private static readonly DateTime T0 = new(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Visible_SortsByFrequencyAscending_AndFiltersBand()
    {
        var map = new Bandmap();
        map.Add("K1ABC", 14_075_000, "W9XYZ", "FT8", T0, false);
        map.Add("JA1AA", 14_010_000, "DL1AA", "CW", T0, false);
        map.Add("G0XYZ", 7_120_000, "F5AA", "SSB", T0, false); // 40M, filtered out

        var twenty = map.Visible("20M");
        Assert.Equal(2, twenty.Count);
        Assert.Equal("JA1AA", twenty[0].Callsign);   // 14.010 before 14.075
        Assert.Equal("K1ABC", twenty[1].Callsign);
        Assert.All(twenty, e => Assert.Equal("20M", e.Band));
    }

    [Fact]
    public void Add_DedupesByCallsign_NewestWins()
    {
        var map = new Bandmap();
        map.Add("K1ABC", 14_074_000, "W9XYZ", "first", T0, false);
        map.Add("K1ABC", 14_075_000, "N0AA", "moved", T0.AddMinutes(1), true); // same call, later, new freq

        Assert.Equal(1, map.Count);
        var e = map.All().Single();
        Assert.Equal(14_075_000, e.FrequencyHz);
        Assert.Equal("moved", e.Comment);
        Assert.True(e.IsNew);
    }

    [Fact]
    public void Add_OlderDuplicate_IsIgnored()
    {
        var map = new Bandmap();
        map.Add("K1ABC", 14_075_000, "N0AA", "newer", T0.AddMinutes(1), false);
        map.Add("K1ABC", 14_074_000, "W9XYZ", "older", T0, false); // arrives out of order, older

        var e = map.All().Single();
        Assert.Equal(14_075_000, e.FrequencyHz);
        Assert.Equal("newer", e.Comment);
    }

    [Fact]
    public void Add_IgnoresBlankCallOrNonPositiveFrequency()
    {
        var map = new Bandmap();
        map.Add("", 14_074_000, "W9XYZ", "", T0, false);
        map.Add("   ", 14_074_000, "W9XYZ", "", T0, false);
        map.Add("K1ABC", 0, "W9XYZ", "", T0, false);
        map.Add("K1ABC", -5, "W9XYZ", "", T0, false);
        Assert.Equal(0, map.Count);
    }

    [Fact]
    public void Prune_RemovesStale_KeepsFresh()
    {
        var map = new Bandmap { Retention = TimeSpan.FromMinutes(30) };
        map.Add("OLD", 14_050_000, "s", "", T0, false);
        map.Add("NEW", 14_060_000, "s", "", T0.AddMinutes(25), false);

        int removed = map.Prune(T0.AddMinutes(31)); // OLD is 31 min, NEW is 6 min
        Assert.Equal(1, removed);
        var remaining = map.All().Single();
        Assert.Equal("NEW", remaining.Callsign);
    }

    [Fact]
    public void Nearest_FindsClosestOnBand()
    {
        var map = new Bandmap();
        map.Add("LOW", 14_070_000, "s", "", T0, false);
        map.Add("MID", 14_074_500, "s", "", T0, false);
        map.Add("HIGH", 14_200_000, "s", "", T0, false);
        map.Add("OTHER", 7_040_000, "s", "", T0, false); // 40M

        var near = map.Nearest("20M", 14_074_000);
        Assert.NotNull(near);
        Assert.Equal("MID", near!.Callsign);
        Assert.Null(map.Nearest("15M", 21_000_000)); // nothing on 15M
    }
}
