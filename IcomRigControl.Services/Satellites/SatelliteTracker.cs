using System;
using System.Collections.Generic;

namespace IcomRigControl.Services.Satellites;

/// <summary>
/// A complete snapshot of a tracked satellite at one instant: where it is in the sky, and the
/// Doppler-corrected frequencies to tune to. Everything the Satellite window and the auto-tune
/// need for one tick, computed in one place so the UI stays dumb.
/// </summary>
public readonly record struct SatelliteTrackSample(
    DateTime Utc,
    LookAngle Look,
    double? DownlinkTunedHz,
    double? UplinkTunedHz,
    double? DownlinkShiftHz,
    double? UplinkShiftHz)
{
    /// <summary>Above the horizon — workable right now.</summary>
    public bool IsUp => Look.IsVisible;
}

/// <summary>
/// Ties a catalog entry, its current TLE, and the observer together into live look angles and
/// Doppler-corrected frequencies. Pure computation — no timer, no UI, no radio — so it is fully
/// unit-testable; the Satellite window owns the clock and drives the radio from these samples.
///
/// Doppler is computed from the catalog's NOMINAL up/down frequencies and the current range-rate:
/// the DOWNLINK correction is what to set the receiver to (the satellite's transmitter is fixed;
/// Doppler moves where you hear it), and the UPLINK correction is what to transmit so the
/// satellite receives on its fixed input frequency. The two move in opposite directions, which is
/// exactly why full-duplex satellite work needs both corrected independently.
/// </summary>
public sealed class SatelliteTracker
{
    public AmateurSatellite Satellite { get; }
    public Tle Tle { get; }
    public GeodeticObserver Observer { get; }

    private readonly Sgp4Propagator _propagator;

    public SatelliteTracker(AmateurSatellite satellite, Tle tle, GeodeticObserver observer)
    {
        Satellite = satellite ?? throw new ArgumentNullException(nameof(satellite));
        Tle = tle ?? throw new ArgumentNullException(nameof(tle));
        Observer = observer;
        _propagator = new Sgp4Propagator(tle); // throws NotSupportedException for deep-space TLEs
    }

    /// <summary>Where the satellite is in the sky, and the corrected frequencies, at a UTC time.</summary>
    public SatelliteTrackSample SampleAt(DateTime utc)
    {
        LookAngle look = SatelliteObserver.ObserveAt(_propagator, Observer, utc);
        double rr = look.RangeRateKmPerSec;

        double? dnTuned = null, dnShift = null, upTuned = null, upShift = null;
        if (Satellite.DownlinkHz is { } dn)
        {
            dnTuned = SatelliteObserver.DownlinkTuneHz(dn, rr);
            dnShift = SatelliteObserver.DopplerShiftHz(dn, rr);
        }
        if (Satellite.UplinkHz is { } up)
        {
            upTuned = SatelliteObserver.UplinkTuneHz(up, rr);
            // On the uplink the correction you must apply is the negative of the shift the
            // satellite would otherwise see; report it the same signed way for the readout.
            upShift = upTuned - up;
        }

        return new SatelliteTrackSample(utc.ToUniversalTime(), look, dnTuned, upTuned, dnShift, upShift);
    }

    /// <summary>The satellite's position in the sky right now.</summary>
    public SatelliteTrackSample SampleNow() => SampleAt(DateTime.UtcNow);

    /// <summary>The sub-satellite point (ground position + height) at a UTC time.</summary>
    public SubSatellitePoint SubPointAt(DateTime utc)
    {
        double jd = SatelliteObserver.JulianDate(utc);
        double tsinceMin = (jd - Tle.JulianEpoch) * 1440.0;
        return SatelliteObserver.SubPoint(_propagator.Propagate(tsinceMin), jd);
    }

    /// <summary>
    /// A ground track: sub-satellite points sampled from <paramref name="startUtc"/> over
    /// <paramref name="span"/> at <paramref name="step"/>. One orbital period's worth draws the
    /// classic sine-wave track across a world map.
    /// </summary>
    public IReadOnlyList<SubSatellitePoint> GroundTrack(DateTime startUtc, TimeSpan span, TimeSpan step)
    {
        var pts = new List<SubSatellitePoint>();
        if (step <= TimeSpan.Zero) step = TimeSpan.FromMinutes(1);
        startUtc = startUtc.ToUniversalTime();
        DateTime end = startUtc + span;
        for (DateTime t = startUtc; t <= end; t += step)
            pts.Add(SubPointAt(t));
        return pts;
    }

    /// <summary>One orbital period in minutes (from the TLE mean motion).</summary>
    public double PeriodMinutes => Tle.PeriodMinutes;
}
