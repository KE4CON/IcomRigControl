using System;
using IcomRigControl.Services.Satellites;
using Xunit;

namespace IcomRigControl.Tests;

public class SatelliteTrackerTests
{
    private const string L1 = "1 28057U 03049A   06177.78615833  .00000060  00000-0  35940-4 0  1836";
    private const string L2 = "2 28057  98.4283 247.6961 0000884  88.1964 271.9322 14.35478080140550";

    private static Tle SampleTle() => Tle.Parse(L1, L2, "SO-50");

    private static AmateurSatellite Fm(long up, long down) =>
        new("TEST-FM", "Test FM bird", new[] { "SO-50" }, up, down, "FM", "FM", 67.0, SatTransponder.FmVoice, "");

    [Fact]
    public void SampleAt_ProducesLookAngleAndDopplerFrequencies()
    {
        var tle = SampleTle();
        var sat = Fm(145_850_000L, 436_795_000L);
        var obs = new GeodeticObserver(40.0, -88.0, 0); // central Illinois-ish
        var tracker = new SatelliteTracker(sat, tle, obs);

        // Use the TLE epoch so the propagation is well-conditioned.
        DateTime t = DateTime.SpecifyKind(new DateTime(2006, 6, 26, 18, 52, 4), DateTimeKind.Utc);
        var s = tracker.SampleAt(t);

        Assert.NotNull(s.DownlinkTunedHz);
        Assert.NotNull(s.UplinkTunedHz);
        Assert.InRange(s.Look.AzimuthDeg, 0, 360);
        Assert.InRange(s.Look.ElevationDeg, -90, 90);
    }

    [Fact]
    public void Doppler_DownlinkMovesOppositeToUplink()
    {
        var tle = SampleTle();
        var sat = Fm(145_850_000L, 436_795_000L);
        var obs = new GeodeticObserver(40.0, -88.0, 0);
        var tracker = new SatelliteTracker(sat, tle, obs);

        DateTime t = DateTime.SpecifyKind(new DateTime(2006, 6, 26, 19, 0, 0), DateTimeKind.Utc);
        var s = tracker.SampleAt(t);

        // When receding, the downlink tune is below nominal and the uplink tune is above
        // nominal (the two corrections always have opposite sign) — and vice-versa.
        double dnErr = s.DownlinkTunedHz!.Value - sat.DownlinkHz!.Value;
        double upErr = s.UplinkTunedHz!.Value - sat.UplinkHz!.Value;
        Assert.True(Math.Sign(dnErr) == -Math.Sign(upErr),
            $"Downlink and uplink corrections should have opposite sign (dn {dnErr:0.0}, up {upErr:0.0})");
    }

    [Fact]
    public void Doppler_RecedingLowersDownlink_ApproachingRaisesIt()
    {
        var tle = SampleTle();
        var sat = Fm(145_850_000L, 436_795_000L);
        var obs = new GeodeticObserver(40.0, -88.0, 0);
        var tracker = new SatelliteTracker(sat, tle, obs);

        DateTime t = DateTime.SpecifyKind(new DateTime(2006, 6, 26, 19, 0, 0), DateTimeKind.Utc);
        var s = tracker.SampleAt(t);

        double dnErr = s.DownlinkTunedHz!.Value - sat.DownlinkHz!.Value;
        if (s.Look.RangeRateKmPerSec > 0)
            Assert.True(dnErr < 0, "Receding should lower the downlink tune frequency.");
        else
            Assert.True(dnErr > 0, "Approaching should raise the downlink tune frequency.");
    }

    [Fact]
    public void NullDirection_YieldsNullCorrection()
    {
        var tle = SampleTle();
        // An APRS-style simplex bird with only a downlink (uplink null).
        var sat = new AmateurSatellite("TEST", "", new[] { "SO-50" }, null, 145_825_000L,
            "FM", "FM", null, SatTransponder.Aprs, "");
        var obs = new GeodeticObserver(40.0, -88.0, 0);
        var tracker = new SatelliteTracker(sat, tle, obs);

        var s = tracker.SampleAt(DateTime.SpecifyKind(new DateTime(2006, 6, 26, 19, 0, 0), DateTimeKind.Utc));
        Assert.NotNull(s.DownlinkTunedHz);
        Assert.Null(s.UplinkTunedHz);
    }

    [Fact]
    public void Constructor_NullArguments_Throw()
    {
        var tle = SampleTle();
        var obs = new GeodeticObserver(0, 0, 0);
        Assert.Throws<ArgumentNullException>(() => new SatelliteTracker(null!, tle, obs));
        Assert.Throws<ArgumentNullException>(() => new SatelliteTracker(Fm(1, 2), null!, obs));
    }
}
