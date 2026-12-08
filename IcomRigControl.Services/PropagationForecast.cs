namespace IcomRigControl.Services;

/// <summary>How open a band looks, worst to best.</summary>
public enum BandOpening { Closed, Poor, Fair, Good }

/// <summary>One band's estimated opening at a moment, with a plain-language reason.</summary>
public sealed record BandForecast(string Band, double Mhz, BandOpening Opening, string Reason);

/// <summary>
/// A "right now" propagation estimate for a path: the day/night state and grey-line flag
/// at the path midpoint, the path length, and a per-band opening estimate.
/// </summary>
public sealed record PropagationSnapshot(
    DateTime TimeUtc,
    double DistanceKm,
    bool DaylightAtMidpoint,
    bool GreyLineActive,
    IReadOnlyList<BandForecast> Bands);

/// <summary>
/// A lightweight, LIVE "what's open right now (and the next 24 hours)" HF propagation
/// estimator. It is deliberately NOT a VOACAP-grade monthly-median predictor: it answers
/// the at-the-radio question — "given today's real solar numbers, what bands look usable
/// from here, now?" — by combining the live solar flux and K-index with the deterministic
/// day/night geometry of the path. For forward, statistical point-to-point planning,
/// IcomRigControl points the operator at the companion ActivationPlanner (real VOACAP).
///
/// EVERYTHING here is a transparent, documented RULE OF THUMB, grounded in published
/// sources, NOT a physical ionospheric model — so its output is an ESTIMATE:
///  • The solar-flux → "highest band the F2 layer supports" ladder follows hamqsl.com's
///    own published SFI table (hamqsl.com/solar2.html) — the same source our live solar
///    numbers come from.
///  • The geomagnetic (K-index) downgrade follows NOAA SWPC's G-scale HF-impact wording
///    (swpc.noaa.gov/noaa-scales-explanation): minor HF effects at a minor storm, worse at
///    high latitude, severe in a strong storm.
///  • The daytime/nighttime band behaviour (low bands absorbed by day, high bands needing
///    daylight ionization, grey-line enhancement) is standard HF-propagation guidance
///    (e.g. qsl.net/4x4xm HF-propagation notes; ARRL propagation chapters).
/// No CCIR coefficient maps, no numeric MUF, no SNR — those need the real engine. Pure
/// computation (solar numbers + sun geometry), so it is fully unit-testable with no I/O.
/// </summary>
public static class PropagationForecast
{
    /// <summary>The HF amateur bands we estimate, low to high, with a representative MHz.</summary>
    public static readonly IReadOnlyList<(string Band, double Mhz)> HfBands = new[]
    {
        ("160m", 1.8), ("80m", 3.6), ("40m", 7.1), ("30m", 10.1), ("20m", 14.1),
        ("17m", 18.1), ("15m", 21.1), ("12m", 24.9), ("10m", 28.3),
    };

    /// <summary>
    /// The highest frequency (MHz) the daytime F2 layer reliably supports for the given
    /// solar flux index, from hamqsl.com's published SFI→band table. This is the
    /// ionization "ceiling": bands at or below it work by day, well above it are shut.
    /// </summary>
    public static double SfiCeilingMhz(double sfi) => sfi switch
    {
        < 70 => 10.1,   // poor: barely 30m; higher bands mostly shut
        < 90 => 14.5,   // "poor to fair … up through 20m"
        < 120 => 21.5,  // "fair … up through 15m"
        < 150 => 28.5,  // 10m becomes possible
        _ => 30.0,      // "excellent … up through 10m (w/ 6m openings)"
    };

    /// <summary>
    /// Estimate one band's opening on a path. All inputs are facts (live SFI/K, and
    /// deterministic geometry); the rules over them are the documented rules of thumb in
    /// the class summary. <paramref name="daylight"/> is at the path midpoint;
    /// <paramref name="polarPath"/> means the midpoint sits in the auroral zone (|lat|≥60°),
    /// where a disturbed field bites hardest.
    /// </summary>
    public static BandForecast Rate(string band, double mhz, double sfi, int kIndex,
        bool daylight, bool greyLine, double distanceKm, bool polarPath)
    {
        bool lowBand = mhz <= 7.3;     // 160/80/40m — absorption-limited, night bands
        bool highBand = mhz >= 14.0;   // 20m and up — F2 bands that need daylight
        double ceiling = SfiCeilingMhz(sfi);

        // 1) Ionization ceiling: is there enough F2 to refract this frequency at all?
        //    Low bands don't depend on solar flux this way, so they start "Good".
        int score;           // 0=Closed, 1=Poor, 2=Fair, 3=Good
        string reason;
        if (lowBand)
        {
            score = 3;
            reason = "low band — supported regardless of solar flux";
        }
        else if (mhz <= ceiling * 0.95) { score = 3; reason = $"well within the SFI {sfi:0} ceiling"; }
        else if (mhz <= ceiling) { score = 2; reason = $"near the SFI {sfi:0} ceiling"; }
        else if (mhz <= ceiling * 1.15) { score = 1; reason = $"just above the SFI {sfi:0} ceiling — marginal"; }
        else { score = 0; reason = $"above what SFI {sfi:0} supports — likely shut"; }

        // 2) Day / night. Low bands suffer daytime D-layer absorption; high bands need
        //    daylight F2. The grey line gives the low bands a lift along the terminator.
        if (lowBand)
        {
            if (daylight)
            {
                score -= (mhz <= 3.6) ? 2 : 1;   // 160/80m hit hardest by day
                reason = "daytime D-layer absorption";
            }
            else reason = "night — absorption gone";
            if (greyLine) { score += 1; reason = "grey-line enhancement"; }
        }
        else if (highBand && !daylight)
        {
            score -= (mhz >= 21.0) ? 2 : 1;      // 15m+ usually shut after dark
            reason = "night — F2 ionization faded";
        }
        // 30m (10.1 MHz) is the day/night-tolerant middle band: no adjustment.

        // 3) Geomagnetic storm (K-index), per NOAA's G-scale HF wording. A disturbed field
        //    absorbs the low bands and polar paths first and worst.
        if (kIndex >= 8) score -= 2;
        else if (kIndex >= 5) { score -= 1; if (lowBand || polarPath) score -= 1; }
        else if (kIndex >= 4 && polarPath) score -= 1;
        if (kIndex >= 5) reason = $"geomagnetic storm (K={kIndex})" + (polarPath ? ", polar path" : "");

        // 4) Path length. A very short path is ground-wave / NVIS: the low bands are solid
        //    by day or night, so don't penalize them for daytime absorption there.
        if (distanceKm < 600 && lowBand)
        {
            score = Math.Max(score, 2);
            reason = "short NVIS path";
        }

        score = Math.Clamp(score, 0, 3);
        return new BandForecast(band, mhz, (BandOpening)score, reason);
    }

    /// <summary>
    /// A "right now" snapshot for a path. <paramref name="targetLat"/>/<paramref name="targetLon"/>
    /// are optional: when null the forecast is for the operator's own location (local /
    /// omnidirectional), using a nominal short path.
    /// </summary>
    public static PropagationSnapshot ForecastAt(double obsLat, double obsLon,
        double? targetLat, double? targetLon, double sfi, int kIndex, DateTime utc)
    {
        double midLat, midLon, km;
        if (targetLat is double tLat && targetLon is double tLon)
        {
            km = GeoMath.DistanceKm(obsLat, obsLon, tLat, tLon);
            (midLat, midLon) = GeoMath.Midpoint(obsLat, obsLon, tLat, tLon);
        }
        else
        {
            km = 0;                      // local / no specific DX path
            (midLat, midLon) = (obsLat, obsLon);
        }

        bool daylight = GreyLine.IsDaylight(midLat, midLon, utc);
        bool greyLine = GreyLine.StatusAt(midLat, midLon, utc).IsActive;
        bool polar = Math.Abs(midLat) >= 60.0;

        var bands = HfBands
            .Select(b => Rate(b.Band, b.Mhz, sfi, kIndex, daylight, greyLine, km, polar))
            .ToList();

        return new PropagationSnapshot(utc, km, daylight, greyLine, bands);
    }

    /// <summary>
    /// An hour-by-hour outlook over the next <paramref name="hours"/> hours from
    /// <paramref name="startUtc"/>. Only the deterministic sun geometry advances; the live
    /// solar flux and K-index are HELD CONSTANT (we can't predict tomorrow's sun weather —
    /// that is VOACAP/forecast territory), so this shows how the openings shift purely as
    /// day and night sweep the path. Callers should label it accordingly.
    /// </summary>
    public static IReadOnlyList<PropagationSnapshot> Outlook(double obsLat, double obsLon,
        double? targetLat, double? targetLon, double sfi, int kIndex, DateTime startUtc, int hours = 24)
    {
        var list = new List<PropagationSnapshot>(hours);
        for (int h = 0; h < hours; h++)
            list.Add(ForecastAt(obsLat, obsLon, targetLat, targetLon, sfi, kIndex, startUtc.AddHours(h)));
        return list;
    }

    /// <summary>Parse a solar number that may be blank or non-numeric; returns the fallback.</summary>
    public static double ParseSfi(string? s, double fallback = 70) =>
        double.TryParse(s, out double v) ? v : fallback;

    /// <summary>Parse a K-index string (0..9), clamping; blank/garbage → 0 (quiet).</summary>
    public static int ParseK(string? s) =>
        int.TryParse(s, out int v) ? Math.Clamp(v, 0, 9) : 0;
}
