namespace IcomRigControl.Services;

/// <summary>
/// Pure clock math for the "Set Radio Clock" feature: turn a known UTC instant into the
/// LOCAL wall-clock time plus the UTC offset to store in the radio (the radio keeps a
/// local clock + a separate UTC offset, and we want both right). Kept pure/zone-injectable
/// so it is unit-testable without touching the machine's real time zone. The actual CI-V
/// write lives in Transceiver.SetClockAsync; the source wiring lives in RadioClockService.
/// </summary>
public static class RadioClock
{
    /// <summary>
    /// For a UTC instant and a time zone, return the local wall-clock time and the zone's
    /// UTC offset AT that instant (so Daylight Saving Time is handled correctly — the offset
    /// is the one in effect then, not a fixed standard offset).
    /// </summary>
    public static (DateTime Local, TimeSpan Offset) LocalFor(DateTime utc, TimeZoneInfo zone)
    {
        // Normalize to a UTC-kinded instant so conversions are unambiguous.
        DateTime utcInstant = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        DateTime local = TimeZoneInfo.ConvertTimeFromUtc(utcInstant, zone);
        TimeSpan offset = zone.GetUtcOffset(utcInstant);
        return (local, offset);
    }
}
