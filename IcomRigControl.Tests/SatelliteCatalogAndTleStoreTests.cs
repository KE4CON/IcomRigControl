using System;
using System.IO;
using System.Linq;
using IcomRigControl.Services.Satellites;
using Xunit;

namespace IcomRigControl.Tests;

public class SatelliteCatalogAndTleStoreTests
{
    // A real sun-sync LEO TLE (NOAA 17, 28057) reused as valid element lines; the NAME line
    // is what the catalog matches on, so we relabel it per test.
    private const string L1 = "1 28057U 03049A   06177.78615833  .00000060  00000-0  35940-4 0  1836";
    private const string L2 = "2 28057  98.4283 247.6961 0000884  88.1964 271.9322 14.35478080140550";

    [Fact]
    public void Catalog_HasExpectedSatellites_WithFrequencies()
    {
        Assert.NotEmpty(SatelliteCatalog.All);
        var so50 = SatelliteCatalog.All.FirstOrDefault(s => s.Name == "SO-50");
        Assert.NotNull(so50);
        Assert.Equal(145_850_000L, so50!.UplinkHz);
        Assert.Equal(436_795_000L, so50.DownlinkHz);
        Assert.Equal(SatTransponder.FmVoice, so50.Transponder);
    }

    [Fact]
    public void Catalog_LinearEntries_AreInverting()
    {
        var rs44 = SatelliteCatalog.All.First(s => s.Name == "RS-44");
        Assert.True(rs44.IsLinear);
        Assert.True(rs44.Inverting);
    }

    // TLE name lines are the REAL Celestrak "amateur" group names (grounded 2026-12-05),
    // not invented — the AO-7/AO-73 pair in particular exercises the substring-collision fix.
    [Theory]
    [InlineData("SAUDISAT 1C (SO-50)", "SO-50")]
    [InlineData("FUNCUBE-1 (AO-73)", "AO-73")]
    [InlineData("OSCAR 7 (AO-7)", "AO-7 (Mode B)")]
    [InlineData("JAS-2 (FO-29)", "FO-29")]
    [InlineData("RADFXSAT (FOX-1B)", "AO-91")]
    [InlineData("DIWATA-2B", "PO-101")]
    [InlineData("ISS (ZARYA)", "ISS (FM repeater)")] // ISS tokens match the FM entry first
    public void MatchByTleName_FindsEntry(string tleName, string expectedName)
    {
        var hit = SatelliteCatalog.MatchByTleName(tleName);
        Assert.NotNull(hit);
        Assert.Equal(expectedName, hit!.Name);
    }

    [Fact]
    public void MatchByTleName_Unknown_ReturnsNull()
    {
        Assert.Null(SatelliteCatalog.MatchByTleName("STARLINK-9999"));
    }

    [Fact]
    public void TleStore_Apply_ParsesThreeLineBlocks()
    {
        var store = new TleStore();
        string text = $"SO-50\r\n{L1}\r\n{L2}\r\nAO-73\r\n{L1}\r\n{L2}\r\n";
        var r = store.Apply(text);

        Assert.True(r.Success);
        Assert.Equal(2, r.Count);
        Assert.Equal("SO-50", store.All[0].Name);
        Assert.Equal("AO-73", store.All[1].Name);
    }

    [Fact]
    public void TleStore_Apply_ParsesBareTwoLineForm()
    {
        var store = new TleStore();
        var r = store.Apply($"{L1}\n{L2}\n");
        Assert.True(r.Success);
        Assert.Equal(1, r.Count);
    }

    [Fact]
    public void TleStore_Apply_GarbageBetweenRealEntries_SkipsCleanly()
    {
        var store = new TleStore();
        string text = $"junk header line\r\nSO-50\r\n{L1}\r\n{L2}\r\n";
        var r = store.Apply(text);
        Assert.True(r.Success);
        Assert.Equal(1, r.Count);
        Assert.Equal("SO-50", store.All[0].Name);
    }

    [Fact]
    public void TleStore_Apply_Empty_ReportsFailureNeverThrows()
    {
        var store = new TleStore();
        var r = store.Apply("not a tle file at all\n");
        Assert.False(r.Success);
        Assert.Equal(0, r.Count);
    }

    [Fact]
    public void TleStore_FindFor_MatchesCatalogEntryByName()
    {
        var store = new TleStore();
        store.Apply($"SO-50\r\n{L1}\r\n{L2}\r\n");
        var so50 = SatelliteCatalog.All.First(s => s.Name == "SO-50");
        var tle = store.FindFor(so50);
        Assert.NotNull(tle);
    }

    [Fact]
    public void TleStore_Import_CachesAndLoads()
    {
        string tmp = Path.Combine(Path.GetTempPath(), $"irc_tle_{Guid.NewGuid():N}");
        string cache = Path.Combine(tmp, "amateur.tle");
        string src = Path.Combine(tmp, "source.tle");
        Directory.CreateDirectory(tmp);
        try
        {
            File.WriteAllText(src, $"SO-50\r\n{L1}\r\n{L2}\r\n");
            var store = new TleStore(cache);
            var r = store.Import(src);
            Assert.True(r.Success);
            Assert.True(File.Exists(cache));

            // A fresh store on the same cache loads it.
            var store2 = new TleStore(cache);
            var r2 = store2.LoadCachedIfPresent();
            Assert.True(r2.Success);
            Assert.Equal(1, store2.Count);
        }
        finally
        {
            try { Directory.Delete(tmp, true); } catch { }
        }
    }

    [Fact]
    public void TleStore_LoadCachedIfPresent_NoFile_ReportsQuietFailure()
    {
        string cache = Path.Combine(Path.GetTempPath(), $"irc_tle_{Guid.NewGuid():N}", "amateur.tle");
        var store = new TleStore(cache);
        var r = store.LoadCachedIfPresent();
        Assert.False(r.Success);
    }
}
