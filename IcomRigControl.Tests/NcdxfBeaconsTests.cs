using System;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// The NCDXF/IARU beacon schedule is deterministic and UTC-synced, so it is fully
/// testable with no hardware. These pin the data (18 beacons, 5 bands) and the slot
/// math against three real cells from ncdxf.org's published schedule:
///   * 4U1UN on 14.100 (20m) at 00:00:00  -> first beacon, band 0
///   * YV5B  on 18.110 (17m) at 00:00:00  -> (0 - 1) mod 18 = 17 = YV5B
///   * OA4B  on 21.150 (15m) at 00:00:00  -> (0 - 2) mod 18 = 16 = OA4B
///   * VR2B  on 14.100 (20m) at 00:01:20  -> slot 8, band 0 = VR2B
/// </summary>
public class NcdxfBeaconsTests
{
    [Fact]
    public void Data_Has18BeaconsAnd5Bands()
    {
        Assert.Equal(18, NcdxfBeacons.All.Count);
        Assert.Equal(5, NcdxfBeacons.Bands.Count);
        Assert.Equal("4U1UN", NcdxfBeacons.All[0].Callsign);
        Assert.Equal("YV5B", NcdxfBeacons.All[17].Callsign);
        Assert.Equal(14_100_000, NcdxfBeacons.Bands[0].FrequencyHz);
        Assert.Equal(28_200_000, NcdxfBeacons.Bands[4].FrequencyHz);
    }

    static DateTime Utc(int h, int m, int s) =>
        new DateTime(2026, 12, 4, h, m, s, DateTimeKind.Utc);

    [Theory]
    [InlineData(0, 0, 0, 0, "4U1UN")]   // 20m at the top of the cycle
    [InlineData(0, 0, 0, 1, "YV5B")]    // 17m at the top of the cycle
    [InlineData(0, 0, 0, 2, "OA4B")]    // 15m at the top of the cycle
    [InlineData(0, 1, 20, 0, "VR2B")]   // 20m at 00:01:20 -> slot 8
    public void CurrentBeacon_MatchesPublishedSchedule(int h, int m, int s, int band, string call) =>
        Assert.Equal(call, NcdxfBeacons.CurrentBeacon(band, Utc(h, m, s)).Callsign);

    [Fact]
    public void SlotAndCycle_AdvanceEvery10Seconds()
    {
        Assert.Equal(0, NcdxfBeacons.SlotAt(Utc(0, 0, 0)));
        Assert.Equal(0, NcdxfBeacons.SlotAt(Utc(0, 0, 9)));
        Assert.Equal(1, NcdxfBeacons.SlotAt(Utc(0, 0, 10)));
        Assert.Equal(17, NcdxfBeacons.SlotAt(Utc(0, 2, 50)));
        // 180 s cycle wraps back to slot 0.
        Assert.Equal(0, NcdxfBeacons.SlotAt(Utc(0, 3, 0)));
    }

    [Fact]
    public void SecondsLeftInSlot_CountsDownFrom10()
    {
        Assert.Equal(10, NcdxfBeacons.SecondsLeftInSlot(Utc(0, 0, 0)));
        Assert.Equal(1, NcdxfBeacons.SecondsLeftInSlot(Utc(0, 0, 9)));
        Assert.Equal(10, NcdxfBeacons.SecondsLeftInSlot(Utc(0, 0, 10)));
    }

    [Fact]
    public void AllBands_CycleThroughEveryBeaconOverOneCycle()
    {
        // Over a full 180 s cycle, band 0 must show all 18 distinct beacons.
        var seen = new System.Collections.Generic.HashSet<string>();
        for (int slot = 0; slot < 18; slot++)
            seen.Add(NcdxfBeacons.CurrentBeacon(0, Utc(0, 0, 0).AddSeconds(slot * 10)).Callsign);
        Assert.Equal(18, seen.Count);
    }

    [Fact]
    public void NextTransmission_IsInTheFutureAndOnSchedule()
    {
        // 4U1UN (slot 0) on 20m (band 0) transmits at cycle offset 0.
        DateTime from = Utc(0, 0, 5); // 5 s into the cycle, just missed it
        DateTime next = NcdxfBeacons.NextTransmission(0, 0, from);
        Assert.True(next > from);
        Assert.Equal(Utc(0, 3, 0), next); // next cycle boundary
        // At that instant, 4U1UN really is the 20m beacon.
        Assert.Equal("4U1UN", NcdxfBeacons.CurrentBeacon(0, next).Callsign);
    }

    [Fact]
    public void NextTransmission_ReturnsNowWhenBeaconIsCurrentlyUp()
    {
        // YV5B (slot 17) on 17m (band 1) is up exactly at 00:00:00.
        DateTime at = Utc(0, 0, 0);
        DateTime next = NcdxfBeacons.NextTransmission(17, 1, at);
        Assert.Equal(at, next);
    }
}
