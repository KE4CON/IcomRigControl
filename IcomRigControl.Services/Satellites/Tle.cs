using System;
using System.Globalization;

namespace IcomRigControl.Services.Satellites;

/// <summary>
/// A parsed two-line element set (TLE). Angles are stored in radians, mean motion in
/// radians/minute, and the epoch as both a human year/day and a Julian date, matching
/// the quantities SGP4 needs. Field column positions follow the rigid NORAD/Celestrak
/// TLE format; the exponent fields (B*, n-dot-dot) use the implied-decimal "±NNNNN±E"
/// convention. Pure parsing — no I/O, no guessing.
/// </summary>
public sealed class Tle
{
    private const double Deg2Rad = Math.PI / 180.0;
    private const double TwoPi = 2.0 * Math.PI;

    public string Name { get; init; } = "";
    public string Line1 { get; init; } = "";
    public string Line2 { get; init; } = "";

    public int SatelliteNumber { get; init; }
    public int EpochYear { get; init; }              // full 4-digit year
    public double EpochDay { get; init; }            // day of year, 1.0-based, with fraction
    public double JulianEpoch { get; init; }         // Julian date of the epoch (UT1)

    public double BStar { get; init; }               // drag term (1/earth-radii)
    public double InclinationRad { get; init; }
    public double RaanRad { get; init; }             // right ascension of ascending node
    public double Eccentricity { get; init; }
    public double ArgPerigeeRad { get; init; }
    public double MeanAnomalyRad { get; init; }
    public double MeanMotionRadPerMin { get; init; }
    public double MeanMotionRevPerDay { get; init; }
    public int RevolutionNumber { get; init; }

    /// <summary>Orbital period in minutes (1440 / revs-per-day).</summary>
    public double PeriodMinutes => MeanMotionRevPerDay > 0 ? 1440.0 / MeanMotionRevPerDay : double.PositiveInfinity;

    /// <summary>
    /// True for a deep-space orbit (period ≥ 225 minutes). This propagator implements
    /// the near-earth SGP4 path only; deep-space (SDP4) satellites are rejected rather
    /// than propagated with wrong numbers. Essentially all workable amateur LEO
    /// satellites are near-earth.
    /// </summary>
    public bool IsDeepSpace => PeriodMinutes >= 225.0;

    /// <summary>
    /// Parse a TLE from its two element lines (and optional name line). Throws
    /// FormatException if the lines are malformed.
    /// </summary>
    public static Tle Parse(string line1, string line2, string? name = null)
    {
        if (line1 is null || line2 is null) throw new FormatException("TLE lines must not be null.");
        line1 = line1.TrimEnd();
        line2 = line2.TrimEnd();
        if (line1.Length < 63 || line1[0] != '1')
            throw new FormatException("TLE line 1 is too short or does not begin with '1'.");
        if (line2.Length < 63 || line2[0] != '2')
            throw new FormatException("TLE line 2 is too short or does not begin with '2'.");

        int satNum = ParseInt(line1.Substring(2, 5));
        int epochYear2 = ParseInt(line1.Substring(18, 2));
        int fullYear = epochYear2 < 57 ? 2000 + epochYear2 : 1900 + epochYear2;
        double epochDay = ParseDouble(line1.Substring(20, 12));
        double bstar = ParseExp(line1.Substring(53, 8));

        double inclDeg = ParseDouble(line2.Substring(8, 8));
        double raanDeg = ParseDouble(line2.Substring(17, 8));
        double ecc = ParseDouble("0." + line2.Substring(26, 7).Trim());
        double argpDeg = ParseDouble(line2.Substring(34, 8));
        double maDeg = ParseDouble(line2.Substring(43, 8));
        double meanMotionRev = ParseDouble(line2.Substring(52, 11));
        int revNum = ParseIntSafe(line2.Length >= 68 ? line2.Substring(63, 5) : "0");

        // Julian date of the epoch: JD of Jan 1 0h of the year, plus (dayOfYear - 1).
        double jdJan1 = Jday(fullYear, 1, 1, 0, 0, 0.0);
        double jdEpoch = jdJan1 + (epochDay - 1.0);

        return new Tle
        {
            Name = (name ?? $"NORAD {satNum}").Trim(),
            Line1 = line1,
            Line2 = line2,
            SatelliteNumber = satNum,
            EpochYear = fullYear,
            EpochDay = epochDay,
            JulianEpoch = jdEpoch,
            BStar = bstar,
            InclinationRad = inclDeg * Deg2Rad,
            RaanRad = raanDeg * Deg2Rad,
            Eccentricity = ecc,
            ArgPerigeeRad = argpDeg * Deg2Rad,
            MeanAnomalyRad = maDeg * Deg2Rad,
            MeanMotionRevPerDay = meanMotionRev,
            MeanMotionRadPerMin = meanMotionRev * TwoPi / 1440.0,
            RevolutionNumber = revNum,
        };
    }

    private static int ParseInt(string s) =>
        int.Parse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture);

    private static int ParseIntSafe(string s) =>
        int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : 0;

    private static double ParseDouble(string s) =>
        double.Parse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture);

    /// Parse a TLE implied-decimal exponent field, e.g. " 28098-4" → 0.28098e-4,
    /// "-11606-4" → -0.11606e-4, "00000-0" → 0.
    private static double ParseExp(string field)
    {
        field = field.Trim();
        if (field.Length == 0) return 0.0;
        int sign = 1;
        if (field[0] == '-') { sign = -1; field = field.Substring(1); }
        else if (field[0] == '+') { field = field.Substring(1); }
        if (field.Length == 0) return 0.0;

        int expSignPos = field.LastIndexOfAny(new[] { '+', '-' });
        string mantissa;
        int exp;
        if (expSignPos <= 0)
        {
            mantissa = field;
            exp = 0;
        }
        else
        {
            mantissa = field.Substring(0, expSignPos);
            exp = int.Parse(field.Substring(expSignPos), NumberStyles.Integer, CultureInfo.InvariantCulture);
        }
        double mant = double.Parse("0." + mantissa, NumberStyles.Float, CultureInfo.InvariantCulture);
        return sign * mant * Math.Pow(10.0, exp);
    }

    /// Julian date from a civil date/time (Vallado's jday).
    internal static double Jday(int year, int mon, int day, int hr, int minute, double sec) =>
        367.0 * year
        - Math.Floor(7.0 * (year + Math.Floor((mon + 9.0) / 12.0)) * 0.25)
        + Math.Floor(275.0 * mon / 9.0)
        + day + 1721013.5
        + ((sec / 60.0 + minute) / 60.0 + hr) / 24.0;
}
