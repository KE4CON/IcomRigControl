using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;

namespace IcomRigControl.Services;

/// <summary>Where the time to set the radio's clock from comes from.</summary>
public enum ClockSource
{
    /// This computer's own clock (the OS clock).
    Pc,
    /// Internet time via NTP (corrects for a drifting PC clock).
    Ntp,
    /// The IC-705's built-in GPS fix (UTC straight from satellites) — IC-705 only.
    Gps,
}

/// <summary>The result of a clock-set attempt — what (if anything) was written and why.</summary>
public sealed record ClockSetResult(bool Ok, ClockSource Source, DateTime LocalSet, TimeSpan Offset, string Message);

/// <summary>
/// Sets a connected radio's internal clock from a chosen time source. Thin Layer-3 glue:
/// it resolves a trustworthy UTC instant (PC clock / NTP / the IC-705's GPS), converts it
/// to local time + UTC offset with the pure <see cref="RadioClock"/> helper, then calls
/// <see cref="Transceiver.SetClockAsync"/>. Setting the clock never keys the radio, so it is
/// safe under Receive-Only. This is the fix for an IC-7300 whose coin-cell backup battery is
/// dead (it forgets the date/time at every power-off). Nothing here throws to the caller on a
/// source failure — it returns a <see cref="ClockSetResult"/> whose Message explains the miss.
/// </summary>
public sealed class RadioClockService
{
    private readonly Transceiver _radio;
    private readonly Func<DateTime> _utcNow;
    private readonly TimeZoneInfo _zone;

    public RadioClockService(Transceiver radio, Func<DateTime>? utcNow = null, TimeZoneInfo? zone = null)
    {
        _radio = radio ?? throw new ArgumentNullException(nameof(radio));
        _utcNow = utcNow ?? (() => DateTime.UtcNow);
        _zone = zone ?? TimeZoneInfo.Local;
    }

    /// Set the clock from the given source. ntpServer is used only for the NTP source.
    public async Task<ClockSetResult> SetAsync(ClockSource source, string ntpServer = "pool.ntp.org",
                                               CancellationToken ct = default)
    {
        DateTime? utc;
        string how;
        switch (source)
        {
            case ClockSource.Ntp:
                TimeSpan? ntpOffset = await NtpClient.GetOffsetAsync(ntpServer).ConfigureAwait(false);
                if (ntpOffset is null)
                    return Fail(source, $"Could not reach the time server ({ntpServer}). Check your internet connection, or use the PC clock.");
                utc = _utcNow() + ntpOffset.Value;
                how = "internet time (NTP)";
                break;

            case ClockSource.Gps:
                if (_radio.Model != RadioModel.IC705)
                    return Fail(source, "GPS time is only available on the IC-705.");
                DateTime? gps = _radio.LastMyPosition?.TimestampUtc;
                if (gps is null)
                    return Fail(source, "No GPS time yet. Open the GPS / D-PRS window, turn the radio's GPS on, and wait for a fix.");
                utc = gps;
                how = "the IC-705's GPS";
                break;

            default: // Pc
                utc = _utcNow();
                how = "this computer's clock";
                break;
        }

        (DateTime local, TimeSpan offset) = RadioClock.LocalFor(utc.Value, _zone);
        await _radio.SetClockAsync(local, offset, ct).ConfigureAwait(false);
        string offStr = (offset < TimeSpan.Zero ? "-" : "+") + offset.Duration().ToString("hh\\:mm");
        return new ClockSetResult(true, source, local,
            offset, $"Radio clock set to {local:yyyy-MM-dd HH:mm} (UTC{offStr}) from {how}.");
    }

    private static ClockSetResult Fail(ClockSource source, string message) =>
        new(false, source, default, TimeSpan.Zero, message);
}
