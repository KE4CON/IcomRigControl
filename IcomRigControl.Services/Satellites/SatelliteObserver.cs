using System;

namespace IcomRigControl.Services.Satellites;

/// <summary>An observer's location on the earth (WGS geodetic).</summary>
public readonly record struct GeodeticObserver(double LatitudeDeg, double LongitudeDeg, double AltitudeMeters);

/// <summary>
/// The point on the earth's surface directly beneath a satellite (its sub-satellite point),
/// plus its height above the surface. Longitude is normalized to [-180, 180].
/// </summary>
public readonly record struct SubSatellitePoint(double LatitudeDeg, double LongitudeDeg, double AltitudeKm);

/// <summary>
/// Where a satellite appears in the observer's sky at one instant: azimuth and elevation
/// in degrees, slant range in km, and range-rate in km/s (positive = moving away, which
/// lowers the received frequency).
/// </summary>
public readonly record struct LookAngle(double AzimuthDeg, double ElevationDeg, double RangeKm, double RangeRateKmPerSec)
{
    /// <summary>True when the satellite is above the horizon (elevation &gt; 0).</summary>
    public bool IsVisible => ElevationDeg > 0.0;
}

/// <summary>
/// Converts an SGP4 TEME state into topocentric look angles for a ground observer, and
/// computes Doppler-corrected tuning frequencies. Pure geometry, no I/O. The observer→ECI
/// conversion and the topocentric (SEZ) transform follow T.S. Kelso's "Computing Satellite
/// Look Angles" (Celestrak), using the WGS72 earth model that matches the SGP4 propagator.
/// </summary>
public static class SatelliteObserver
{
    private const double Deg2Rad = Math.PI / 180.0;
    private const double Rad2Deg = 180.0 / Math.PI;
    private const double TwoPi = 2.0 * Math.PI;

    private const double RadiusEarthKm = 6378.135;     // WGS72, matches SGP4
    private const double Flattening = 1.0 / 298.26;    // WGS72
    private const double EarthRotRadPerSec = 7.29211510e-5; // sidereal rotation

    /// <summary>Speed of light, km/s (for Doppler).</summary>
    public const double SpeedOfLightKmPerSec = 299792.458;

    /// <summary>
    /// Compute the look angle (az/el/range/range-rate) of a satellite TEME state as seen
    /// from <paramref name="obs"/> at the given Julian date (UT1).
    /// </summary>
    public static LookAngle Observe(TemeState sat, GeodeticObserver obs, double jdUt1)
    {
        double latRad = obs.LatitudeDeg * Deg2Rad;
        double lonRad = obs.LongitudeDeg * Deg2Rad;
        double altKm = obs.AltitudeMeters / 1000.0;

        // Local mean sidereal time = GMST + east longitude.
        double theta = (Sgp4Propagator.GsTime(jdUt1) + lonRad) % TwoPi;
        if (theta < 0.0) theta += TwoPi;

        double sinLat = Math.Sin(latRad);
        double cosLat = Math.Cos(latRad);
        double sinTheta = Math.Sin(theta);
        double cosTheta = Math.Cos(theta);

        // Observer position in ECI (km) on the oblate earth.
        double c = 1.0 / Math.Sqrt(1.0 + Flattening * (Flattening - 2.0) * sinLat * sinLat);
        double s = (1.0 - Flattening) * (1.0 - Flattening) * c;
        double achcp = (RadiusEarthKm * c + altKm) * cosLat;
        double ox = achcp * cosTheta;
        double oy = achcp * sinTheta;
        double oz = (RadiusEarthKm * s + altKm) * sinLat;

        // Observer velocity from earth rotation (km/s): omega x r.
        double ovx = -EarthRotRadPerSec * oy;
        double ovy = EarthRotRadPerSec * ox;
        double ovz = 0.0;

        // Range vector (satellite - observer), ECI.
        double rx = sat.X - ox;
        double ry = sat.Y - oy;
        double rz = sat.Z - oz;
        double rvx = sat.Vx - ovx;
        double rvy = sat.Vy - ovy;
        double rvz = sat.Vz - ovz;

        double range = Math.Sqrt(rx * rx + ry * ry + rz * rz);

        // Topocentric south-east-zenith components.
        double topS = sinLat * cosTheta * rx + sinLat * sinTheta * ry - cosLat * rz;
        double topE = -sinTheta * rx + cosTheta * ry;
        double topZ = cosLat * cosTheta * rx + cosLat * sinTheta * ry + sinLat * rz;

        double elRad = Math.Asin(topZ / range);
        double azRad = Math.Atan2(-topE, topS) + Math.PI; // 0 = north, clockwise
        if (azRad < 0.0) azRad += TwoPi;
        if (azRad >= TwoPi) azRad -= TwoPi;

        double rangeRate = (rx * rvx + ry * rvy + rz * rvz) / range;

        return new LookAngle(azRad * Rad2Deg, elRad * Rad2Deg, range, rangeRate);
    }

    /// <summary>
    /// The frequency to tune the receiver to, to hear a satellite DOWNLINK transmitting on
    /// <paramref name="downlinkHz"/>, given the current range-rate (positive = receding).
    /// Receding lowers the received frequency.
    /// </summary>
    public static double DownlinkTuneHz(double downlinkHz, double rangeRateKmPerSec) =>
        downlinkHz * (1.0 - rangeRateKmPerSec / SpeedOfLightKmPerSec);

    /// <summary>
    /// The frequency to transmit on, so a satellite UPLINK expecting <paramref name="uplinkHz"/>
    /// receives it on frequency, given the current range-rate (positive = receding).
    /// </summary>
    public static double UplinkTuneHz(double uplinkHz, double rangeRateKmPerSec) =>
        uplinkHz / (1.0 - rangeRateKmPerSec / SpeedOfLightKmPerSec);

    /// <summary>The Doppler shift (Hz) of a received signal: observed minus nominal.</summary>
    public static double DopplerShiftHz(double frequencyHz, double rangeRateKmPerSec) =>
        -frequencyHz * rangeRateKmPerSec / SpeedOfLightKmPerSec;

    /// <summary>
    /// The sub-satellite point (latitude/longitude on the ground directly below the satellite)
    /// and its height, from a TEME state and the Julian date. Converts the ECI position to
    /// geodetic coordinates on the WGS72 oblate earth (the standard iterative method, matching
    /// the propagator's earth model), then removes earth rotation (GMST) to get longitude.
    /// </summary>
    public static SubSatellitePoint SubPoint(TemeState sat, double jdUt1)
    {
        double x = sat.X, y = sat.Y, z = sat.Z;
        double theta = Math.Atan2(y, x);                 // right ascension of the position
        double lonRad = (theta - Sgp4Propagator.GsTime(jdUt1)) % TwoPi;
        // Normalize to [-pi, pi].
        lonRad %= TwoPi;
        if (lonRad > Math.PI) lonRad -= TwoPi;
        if (lonRad < -Math.PI) lonRad += TwoPi;

        double r = Math.Sqrt(x * x + y * y);
        double e2 = Flattening * (2.0 - Flattening);     // first eccentricity squared
        double latRad = Math.Atan2(z, r);
        double c = 1.0;
        for (int i = 0; i < 10; i++)                      // converges in a few iterations
        {
            double sinLat = Math.Sin(latRad);
            c = 1.0 / Math.Sqrt(1.0 - e2 * sinLat * sinLat);
            double newLat = Math.Atan2(z + RadiusEarthKm * c * e2 * sinLat, r);
            if (Math.Abs(newLat - latRad) < 1e-10) { latRad = newLat; break; }
            latRad = newLat;
        }
        double altKm = r / Math.Cos(latRad) - RadiusEarthKm * c;

        return new SubSatellitePoint(latRad * Rad2Deg, lonRad * Rad2Deg, altKm);
    }

    /// <summary>
    /// The angular radius (degrees of arc, from the earth's center) of a satellite's footprint —
    /// the circle on the ground from which the satellite is at or above the horizon — for a given
    /// height above the surface. 0 at the surface, approaching 90° as height grows.
    /// </summary>
    public static double FootprintRadiusDeg(double altitudeKm)
    {
        if (altitudeKm <= 0) return 0.0;
        double ratio = RadiusEarthKm / (RadiusEarthKm + altitudeKm);
        return Math.Acos(Math.Clamp(ratio, -1.0, 1.0)) * Rad2Deg;
    }

    /// <summary>Julian date (UT1) from a UTC DateTime.</summary>
    public static double JulianDate(DateTime utc)
    {
        var u = utc.ToUniversalTime();
        return Tle.Jday(u.Year, u.Month, u.Day, u.Hour, u.Minute, u.Second + u.Millisecond / 1000.0);
    }

    /// <summary>
    /// Observe a satellite at a UTC time: converts the time to minutes-since-epoch, propagates,
    /// and computes the look angle. Convenience wrapper over <see cref="Observe"/>.
    /// </summary>
    public static LookAngle ObserveAt(Sgp4Propagator sat, GeodeticObserver obs, DateTime utc)
    {
        double jd = JulianDate(utc);
        double tsinceMin = (jd - sat.Tle.JulianEpoch) * 1440.0;
        TemeState state = sat.Propagate(tsinceMin);
        return Observe(state, obs, jd);
    }
}
