namespace IcomRigControl.Services;

/// <summary>
/// One of the 18 NCDXF/IARU International Beacon Project stations. <paramref name="Grid"/>
/// is the station's Maidenhead locator (grounded against the Wikipedia "International Beacon
/// Project" station list, never-guess rule); Latitude/Longitude are derived from it so no
/// coordinate is hand-typed.
/// </summary>
public sealed record NcdxfBeacon(int Slot, string Callsign, string Location, string Region, string Grid)
{
    private (double Lat, double Lon)? LatLon => MaidenheadLocator.ToLatLon(Grid);

    /// <summary>Station latitude in degrees (from <see cref="Grid"/>), or 0 if the grid is bad.</summary>
    public double Latitude => LatLon?.Lat ?? 0.0;

    /// <summary>Station longitude in degrees (from <see cref="Grid"/>), or 0 if the grid is bad.</summary>
    public double Longitude => LatLon?.Lon ?? 0.0;
}

/// <summary>One of the five beacon transmitting frequencies.</summary>
public sealed record NcdxfBand(int Index, string Label, long FrequencyHz);

/// <summary>
/// The NCDXF/IARU International Beacon Project schedule — a deterministic, UTC-synced
/// rotation of 18 beacons across five bands, so you can tell exactly which beacon is
/// transmitting on a given band at any instant and use it to read propagation.
///
/// GROUNDED against ncdxf.org's own schedule (2026-12-04; never-guess rule):
///   * Five frequencies: 14.100, 18.110, 21.150, 24.930, 28.200 MHz.
///   * 18 beacons, in the slot order below (4U1UN first).
///   * Each beacon transmits 10 seconds on a band, then steps to the next higher band
///     while the next beacon takes its place; every beacon is back on a given band once
///     every 3 minutes (180 s). The callsign is sent at 22 WPM then four 1-second
///     dashes at 100 W / 10 W / 1 W / 100 mW.
///   * Anchor: the cycle aligns to the top of the hour, and since 180 s divides 3600 s
///     and 86400 s evenly, aligning to midnight UTC (TimeOfDay) is equivalent.
/// Stepping rule, verified against three real table cells (YV5B at 00:00 on 18.110,
/// OA4B at 00:00 on 21.150, VR2B at 01:20 on 14.100): the beacon on band b (0=20m) at
/// 10-second slot s (0..17) is (s - b) mod 18; a beacon i is on band b at slot
/// (i + b) mod 18. The band labels (20/17/15/12/10 m) are the standard names for those
/// frequencies; the frequencies themselves are the authoritative part.
/// </summary>
public static class NcdxfBeacons
{
    public const int SlotSeconds = 10;
    public const int BeaconCount = 18;
    public const int CycleSeconds = SlotSeconds * BeaconCount; // 180

    public static IReadOnlyList<NcdxfBeacon> All { get; } = new[]
    {
        new NcdxfBeacon(0,  "4U1UN",  "United Nations", "North America", "FN30as"),
        new NcdxfBeacon(1,  "VE8AT",  "Canada",         "North America", "CP38gh"),
        new NcdxfBeacon(2,  "W6WX",   "United States",  "North America", "CM97bd"),
        new NcdxfBeacon(3,  "KH6RS",  "Hawaii",         "Oceania",       "BL10ts"),
        new NcdxfBeacon(4,  "ZL6B",   "New Zealand",    "Oceania",       "RE78tw"),
        new NcdxfBeacon(5,  "VK6RBP", "Australia",      "Oceania",       "OF87av"),
        new NcdxfBeacon(6,  "JA2IGY", "Japan",          "Asia",          "PM84jk"),
        new NcdxfBeacon(7,  "RR9O",   "Russia",         "Asia",          "NO14kx"),
        new NcdxfBeacon(8,  "VR2B",   "Hong Kong",      "Asia",          "OL72bg"),
        new NcdxfBeacon(9,  "4S7B",   "Sri Lanka",      "Asia",          "MJ96wv"),
        new NcdxfBeacon(10, "ZS6DN",  "South Africa",   "Africa",        "KG44dc"),
        new NcdxfBeacon(11, "5Z4B",   "Kenya",          "Africa",        "KI88ks"),
        new NcdxfBeacon(12, "4X6TU",  "Israel",         "Asia",          "KM72jb"),
        new NcdxfBeacon(13, "OH2B",   "Finland",        "Europe",        "KP20eh"),
        new NcdxfBeacon(14, "CS3B",   "Madeira",        "Africa",        "IM12or"),
        new NcdxfBeacon(15, "LU4AA",  "Argentina",      "South America", "GF05tj"),
        new NcdxfBeacon(16, "OA4B",   "Peru",           "South America", "FH17mw"),
        new NcdxfBeacon(17, "YV5B",   "Venezuela",      "South America", "FJ69cc"),
    };

    public static IReadOnlyList<NcdxfBand> Bands { get; } = new[]
    {
        new NcdxfBand(0, "20m", 14_100_000),
        new NcdxfBand(1, "17m", 18_110_000),
        new NcdxfBand(2, "15m", 21_150_000),
        new NcdxfBand(3, "12m", 24_930_000),
        new NcdxfBand(4, "10m", 28_200_000),
    };

    /// Seconds (0..179) into the current 3-minute cycle at <paramref name="utc"/>.
    public static int SecondsIntoCycle(DateTime utc)
    {
        // Use the UTC time-of-day; the cycle aligns to midnight UTC (see class remarks).
        double sod = utc.ToUniversalTime().TimeOfDay.TotalSeconds;
        int s = (int)Math.Floor(sod) % CycleSeconds;
        return s < 0 ? s + CycleSeconds : s;
    }

    /// The current 10-second slot index (0..17) at <paramref name="utc"/>.
    public static int SlotAt(DateTime utc) => SecondsIntoCycle(utc) / SlotSeconds;

    /// Which beacon is transmitting on <paramref name="bandIndex"/> (0=20m..4=10m) right
    /// now: slot minus band, wrapped into 0..17.
    public static NcdxfBeacon CurrentBeacon(int bandIndex, DateTime utc)
    {
        int slot = SlotAt(utc);
        int beacon = ((slot - bandIndex) % BeaconCount + BeaconCount) % BeaconCount;
        return All[beacon];
    }

    /// Whole seconds left in the current 10-second slot (1..10).
    public static int SecondsLeftInSlot(DateTime utc) =>
        SlotSeconds - (SecondsIntoCycle(utc) % SlotSeconds);

    /// The UTC time of the next transmission of <paramref name="beaconSlot"/> on
    /// <paramref name="bandIndex"/>, at or after <paramref name="fromUtc"/>.
    public static DateTime NextTransmission(int beaconSlot, int bandIndex, DateTime fromUtc)
    {
        DateTime utc = fromUtc.ToUniversalTime();
        // Offset (seconds into each cycle) at which this beacon starts on this band.
        int offset = ((beaconSlot + bandIndex) % BeaconCount) * SlotSeconds;
        // Start of the current cycle (floor to a 180 s boundary from midnight UTC).
        double sod = utc.TimeOfDay.TotalSeconds;
        double cycleStartSod = Math.Floor(sod / CycleSeconds) * CycleSeconds;
        DateTime midnight = utc.Date;
        DateTime candidate = midnight.AddSeconds(cycleStartSod + offset);
        if (candidate < utc) candidate = candidate.AddSeconds(CycleSeconds);
        return DateTime.SpecifyKind(candidate, DateTimeKind.Utc);
    }
}
