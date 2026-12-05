using System;
using IcomRigControl.Services.Satellites;
using Xunit;

namespace IcomRigControl.Tests;

public class SatelliteWorldMapTests
{
    private const string L1 = "1 28057U 03049A   06177.78615833  .00000060  00000-0  35940-4 0  1836";
    private const string L2 = "2 28057  98.4283 247.6961 0000884  88.1964 271.9322 14.35478080140550";

    private static Tle SampleTle() => Tle.Parse(L1, L2, "TEST");

    [Fact]
    public void SubPoint_FedBackAsObserver_SeesSatelliteNearZenith()
    {
        // Independent cross-check (never-guess): an observer standing at the sub-satellite point
        // must see the satellite almost straight up. This validates SubPoint against the
        // separately-derived look-angle path.
        var prop = new Sgp4Propagator(SampleTle());
        DateTime utc = DateTime.SpecifyKind(new DateTime(2006, 6, 26, 19, 30, 0), DateTimeKind.Utc);
        double jd = SatelliteObserver.JulianDate(utc);
        double tsince = (jd - prop.Tle.JulianEpoch) * 1440.0;
        TemeState state = prop.Propagate(tsince);

        SubSatellitePoint sub = SatelliteObserver.SubPoint(state, jd);
        var obs = new GeodeticObserver(sub.LatitudeDeg, sub.LongitudeDeg, 0);
        LookAngle la = SatelliteObserver.Observe(state, obs, jd);

        Assert.True(la.ElevationDeg > 88.5, $"Expected ~90° elevation at the sub-point, got {la.ElevationDeg:0.00}°");
    }

    [Fact]
    public void SubPoint_RangesAndAltitudeAreSane()
    {
        var prop = new Sgp4Propagator(SampleTle());
        double jd = prop.Tle.JulianEpoch;
        TemeState state = prop.Propagate(0);
        SubSatellitePoint sub = SatelliteObserver.SubPoint(state, jd);

        Assert.InRange(sub.LatitudeDeg, -90.0, 90.0);
        Assert.InRange(sub.LongitudeDeg, -180.0, 180.0);
        Assert.InRange(sub.AltitudeKm, 300.0, 1000.0); // NOAA-17-class sun-sync LEO (~810 km)
    }

    [Fact]
    public void FootprintRadius_ZeroAtSurface_GrowsWithAltitude_StaysUnder90()
    {
        Assert.Equal(0.0, SatelliteObserver.FootprintRadiusDeg(0));
        double low = SatelliteObserver.FootprintRadiusDeg(400);
        double high = SatelliteObserver.FootprintRadiusDeg(1500);
        Assert.True(high > low);
        Assert.InRange(high, 0.0, 90.0);
        // ~800 km LEO footprint half-angle is ~27-28°.
        Assert.InRange(SatelliteObserver.FootprintRadiusDeg(800), 25.0, 30.0);
    }

    [Fact]
    public void GroundTrack_SamplesAcrossThePeriod()
    {
        var sat = new AmateurSatellite("T", "", new[] { "TEST" }, 145_000_000L, 435_000_000L,
            "LSB", "USB", null, SatTransponder.LinearInverting, "");
        var tracker = new SatelliteTracker(sat, SampleTle(), new GeodeticObserver(40, -88, 0));

        var track = tracker.GroundTrack(DateTime.UtcNow, TimeSpan.FromMinutes(100), TimeSpan.FromMinutes(1));
        Assert.True(track.Count >= 100, $"Expected ~101 points, got {track.Count}");
        foreach (var p in track)
        {
            Assert.InRange(p.LatitudeDeg, -90.0, 90.0);
            Assert.InRange(p.LongitudeDeg, -180.0, 180.0);
        }
    }

    [Fact]
    public void PeriodMinutes_IsLeoOrbit()
    {
        var sat = new AmateurSatellite("T", "", new[] { "TEST" }, null, 435_000_000L,
            "FM", "FM", null, SatTransponder.FmVoice, "");
        var tracker = new SatelliteTracker(sat, SampleTle(), new GeodeticObserver(0, 0, 0));
        Assert.InRange(tracker.PeriodMinutes, 95.0, 105.0); // ~100 min for this sun-sync bird
    }
}
