using System;
using System.Linq;
using IcomRigControl.Services.Satellites;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Tests the topocentric look-angle geometry, the Doppler tuning math, and the pass
/// predictor. The look-angle tests are constructed so their expected answers are known
/// from geometry (a satellite on the observer's radial is at zenith; one toward the
/// celestial pole sits on an equatorial observer's horizon due north).
/// </summary>
public class SatelliteObserverTests
{
    private const double EarthRadiusKm = 6378.135;

    [Fact]
    public void Observe_SatelliteAtZenith_GivesNinetyDegrees()
    {
        // Equatorial observer (geodetic normal is radial), satellite 500 km straight up.
        double jd = 2451545.5;
        double theta = Sgp4Propagator.GsTime(jd); // local sidereal time at lon 0
        double rSat = EarthRadiusKm + 500.0;
        var sat = new TemeState(rSat * Math.Cos(theta), rSat * Math.Sin(theta), 0, 0, 0, 0);
        var obs = new GeodeticObserver(0.0, 0.0, 0.0);

        var la = SatelliteObserver.Observe(sat, obs, jd);

        Assert.Equal(90.0, la.ElevationDeg, 2);
        Assert.Equal(500.0, la.RangeKm, 1);
    }

    [Fact]
    public void Observe_SatelliteTowardCelestialPole_IsOnHorizonDueNorth()
    {
        double jd = 2451545.5;
        // Far along +Z (ECI north). For an equatorial observer this is on the horizon, due north.
        var sat = new TemeState(0, 0, 500000.0, 0, 0, 0);
        var obs = new GeodeticObserver(0.0, 0.0, 0.0);

        var la = SatelliteObserver.Observe(sat, obs, jd);

        Assert.True(Math.Abs(la.ElevationDeg) < 1.0, $"elevation {la.ElevationDeg} not near horizon");
        double az = la.AzimuthDeg;
        double distFromNorth = Math.Min(az, 360.0 - az);
        Assert.True(distFromNorth < 2.0, $"azimuth {az} not near north");
    }

    [Fact]
    public void Doppler_Approaching_RaisesReceivedFrequency()
    {
        double f = 145_900_000.0; // 2 m downlink
        double rrApproaching = -5.0; // km/s toward observer
        double rrReceding = 5.0;

        double tuneApproach = SatelliteObserver.DownlinkTuneHz(f, rrApproaching);
        double tuneRecede = SatelliteObserver.DownlinkTuneHz(f, rrReceding);

        Assert.True(tuneApproach > f, "approaching downlink should appear higher");
        Assert.True(tuneRecede < f, "receding downlink should appear lower");

        // Magnitude: 5 km/s / 299792.458 km/s * 145.9 MHz ~= 2.43 kHz
        double shift = SatelliteObserver.DopplerShiftHz(f, rrApproaching);
        Assert.Equal(2433.0, shift, 0); // within ~0.5 Hz
        Assert.True(shift > 0);
    }

    [Fact]
    public void Doppler_Uplink_IsOppositeCorrection()
    {
        double fUp = 435_000_000.0; // 70 cm uplink
        double rr = -4.0;           // approaching
        double tx = SatelliteObserver.UplinkTuneHz(fUp, rr);
        // Approaching: transmit LOWER so the satellite still receives fUp.
        Assert.True(tx < fUp);
    }

    [Fact]
    public void FindPasses_ReturnsWellFormedPasses()
    {
        // Sun-sync LEO; observer in central Illinois (KE4CON's area).
        var tle = Tle.Parse(
            "1 28057U 03049A   06177.78615833  .00000060  00000-0  35940-4 0  1836",
            "2 28057  98.4283 247.6961 0000884  88.1964 271.9322 14.35478080140550");
        var prop = new Sgp4Propagator(tle);
        var obs = new GeodeticObserver(40.1, -88.2, 200.0);

        // Start at the TLE epoch, scan 24 hours.
        DateTime start = EpochUtc(tle);
        var passes = PassPredictor.FindPasses(prop, obs, start, TimeSpan.FromHours(24), minMaxElevationDeg: 1.0);

        Assert.NotEmpty(passes);
        foreach (var p in passes)
        {
            // AOS before max before LOS.
            Assert.True(p.AosUtc < p.MaxUtc, "AOS must precede max");
            Assert.True(p.MaxUtc < p.LosUtc, "max must precede LOS");
            // Peak above horizon; endpoints near horizon.
            Assert.True(p.MaxElevationDeg > 0.0);
            var aosEl = SatelliteObserver.ObserveAt(prop, obs, p.AosUtc).ElevationDeg;
            var losEl = SatelliteObserver.ObserveAt(prop, obs, p.LosUtc).ElevationDeg;
            Assert.True(Math.Abs(aosEl) < 1.0, $"AOS elevation {aosEl} not near horizon");
            Assert.True(Math.Abs(losEl) < 1.0, $"LOS elevation {losEl} not near horizon");
            // Reasonable LEO pass duration.
            Assert.True(p.Duration > TimeSpan.FromMinutes(1) && p.Duration < TimeSpan.FromMinutes(20),
                $"pass duration {p.Duration} out of range");
            // Azimuths in range.
            Assert.InRange(p.AosAzimuthDeg, 0.0, 360.0);
            Assert.InRange(p.LosAzimuthDeg, 0.0, 360.0);
        }

        // Passes should be time-ordered and non-overlapping.
        for (int i = 1; i < passes.Count; i++)
            Assert.True(passes[i].AosUtc > passes[i - 1].LosUtc, "passes must not overlap");
    }

    private static DateTime EpochUtc(Tle tle)
    {
        // JulianEpoch -> UTC DateTime.
        double jd = tle.JulianEpoch;
        double unixDays = jd - 2440587.5;
        return DateTimeOffset.FromUnixTimeMilliseconds((long)(unixDays * 86400.0 * 1000.0)).UtcDateTime;
    }
}
