using System;
using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// The live propagation estimator is a transparent rule of thumb (grounded in hamqsl's
/// SFI ladder + NOAA's K-index wording + standard day/night band behaviour). These tests
/// pin the behavioural invariants that must hold — higher flux never hurts a high band,
/// a storm never helps, low bands prefer night, high bands prefer day, the SFI ladder
/// matches hamqsl's published cutoffs — rather than exact magic numbers.
/// </summary>
public class PropagationForecastTests
{
    private static BandOpening Rate(double mhz, double sfi, int k, bool day,
        bool grey = false, double km = 4000, bool polar = false)
        => PropagationForecast.Rate("x", mhz, sfi, k, day, grey, km, polar).Opening;

    [Theory]
    [InlineData(60, 10.1)]   // < 70  -> barely 30m
    [InlineData(80, 14.5)]   // 70-90 -> up through 20m
    [InlineData(100, 21.5)]  // 90-120 -> up through 15m
    [InlineData(130, 28.5)]  // 120-150 -> 10m possible
    [InlineData(180, 30.0)]  // >= 150 -> 10m excellent
    public void SfiCeiling_MatchesHamqslLadder(double sfi, double ceiling)
        => Assert.Equal(ceiling, PropagationForecast.SfiCeilingMhz(sfi));

    [Fact]
    public void LowSfi_Closes10m_InDaylight()
        => Assert.True(Rate(28.3, sfi: 65, k: 0, day: true) <= BandOpening.Poor);

    [Fact]
    public void HighSfi_Opens10m_InDaylight()
        => Assert.Equal(BandOpening.Good, Rate(28.3, sfi: 180, k: 0, day: true));

    [Fact]
    public void HighBands_ShutAfterDark()
        => Assert.True(Rate(21.1, sfi: 150, k: 0, day: false) <= BandOpening.Poor);

    [Fact]
    public void LowBand_BetterAtNightThanInDaytime()
    {
        BandOpening day = Rate(3.6, sfi: 100, k: 0, day: true);
        BandOpening night = Rate(3.6, sfi: 100, k: 0, day: false);
        Assert.True(night > day);
    }

    [Fact]
    public void HigherSfi_NeverLowersAHighBand()
    {
        for (int sfi = 70; sfi <= 200; sfi += 10)
            Assert.True(Rate(28.3, sfi, 0, day: true) >= Rate(28.3, sfi - 10, 0, day: true));
    }

    [Fact]
    public void GeomagneticStorm_NeverHelps_AndHurtsPolarLowBands()
    {
        BandOpening quiet = Rate(7.1, sfi: 120, k: 0, day: false, polar: true);
        BandOpening storm = Rate(7.1, sfi: 120, k: 8, day: false, polar: true);
        Assert.True(storm < quiet);
    }

    [Fact]
    public void GreyLine_LiftsALowBand()
    {
        BandOpening plain = Rate(3.6, sfi: 90, k: 0, day: true, grey: false);
        BandOpening grey = Rate(3.6, sfi: 90, k: 0, day: true, grey: true);
        Assert.True(grey >= plain);
    }

    [Fact]
    public void ShortNvisPath_KeepsLowBandUsableByDay()
    {
        BandOpening nvis = Rate(3.6, sfi: 90, k: 0, day: true, km: 300);
        Assert.True(nvis >= BandOpening.Fair);
    }

    [Fact]
    public void ForecastAt_CoversAllHfBands()
    {
        PropagationSnapshot s = PropagationForecast.ForecastAt(
            41.0, -88.0, null, null, sfi: 120, kIndex: 2,
            new DateTime(2024, 6, 21, 18, 0, 0, DateTimeKind.Utc));
        Assert.Equal(PropagationForecast.HfBands.Count, s.Bands.Count);
        Assert.Contains(s.Bands, b => b.Band == "20m");
    }

    [Fact]
    public void Outlook_Returns24HourlySnapshots()
    {
        var o = PropagationForecast.Outlook(41.0, -88.0, null, null, 120, 2,
            new DateTime(2024, 3, 1, 0, 0, 0, DateTimeKind.Utc), 24);
        Assert.Equal(24, o.Count);
        Assert.All(o, s => Assert.Equal(PropagationForecast.HfBands.Count, s.Bands.Count));
    }

    [Theory]
    [InlineData("", 70)]
    [InlineData("abc", 70)]
    [InlineData("145", 145)]
    public void ParseSfi_HandlesBlankAndGarbage(string s, double expected)
        => Assert.Equal(expected, PropagationForecast.ParseSfi(s));

    [Theory]
    [InlineData("", 0)]
    [InlineData("4", 4)]
    [InlineData("99", 9)]   // clamped to 0..9
    public void ParseK_ParsesAndClamps(string s, int expected)
        => Assert.Equal(expected, PropagationForecast.ParseK(s));
}

/// <summary>Day/night, including the polar-day/night fallback, from the grounded sun math.</summary>
public class GreyLineDaylightTests
{
    [Fact]
    public void London_IsDaylightAtMiddayAndDarkAtMidnight_MidSummer()
    {
        // 2024-06-21 near London (51.5N, 0.1W).
        Assert.True(GreyLine.IsDaylight(51.5, -0.13, new DateTime(2024, 6, 21, 12, 0, 0, DateTimeKind.Utc)));
        Assert.False(GreyLine.IsDaylight(51.5, -0.13, new DateTime(2024, 6, 21, 1, 0, 0, DateTimeKind.Utc)));
    }

    [Fact]
    public void PolarLatitude_IsDaylightInSummer_DarkInWinter()
    {
        // 80°N: sun never sets near the June solstice, never rises near the December one.
        Assert.True(GreyLine.IsDaylight(80, 0, new DateTime(2024, 6, 21, 3, 0, 0, DateTimeKind.Utc)));
        Assert.False(GreyLine.IsDaylight(80, 0, new DateTime(2024, 12, 21, 12, 0, 0, DateTimeKind.Utc)));
    }

    [Fact]
    public void SolarDeclination_IsPositiveInJune_NegativeInDecember()
    {
        Assert.True(GreyLine.SolarDeclinationDeg(new DateTime(2024, 6, 21)) > 20);
        Assert.True(GreyLine.SolarDeclinationDeg(new DateTime(2024, 12, 21)) < -20);
    }
}
