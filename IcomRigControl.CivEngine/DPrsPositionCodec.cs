using System;

namespace IcomRigControl.CivEngine;

/// <summary>
/// The radio's own GPS fix (command 23 00).
/// </summary>
public record MyPosition(
    double? Latitude,
    double? Longitude,
    double? AltitudeMeters,
    int? CourseDegrees,
    double? SpeedKmh,
    DateTime? TimestampUtc,
    bool HasFix);

/// <summary>
/// A D-PRS station received over DV (command 20 03, data number 00/01/02 =
/// Position / Object / Item — all share the leading call sign + symbol + position).
/// </summary>
public record DPrsStation(
    string Callsign,
    string Symbol,
    double? Latitude,
    double? Longitude,
    double? AltitudeMeters,
    int? CourseDegrees,
    double? SpeedKmh,
    DateTime? TimestampUtc,
    bool HasData);

/// <summary>
/// Decodes the IC-705's packed-BCD position fields for GPS/D-PRS. All byte layouts
/// are grounded nibble-by-nibble on the IC-705 CI-V Reference "Manually entered
/// position data" / "MY position data" (23 00) and "GPS/D-PRS data" (20 03) blocks
/// (pp. 23-25) — not assumed. A field the radio could not fill is sent as all-"FF"
/// and decodes to null; the decoders never throw.
///
/// Latitude  (5 bytes, dd°mm.mmm): [deg10 deg1][min10 min1][.1 .01][.001 0][0 sign]
///           sign nibble S=0 / N=1.
/// Longitude (6 bytes, ddd°mm.mmm): [0 deg100][deg10 deg1][min10 min1][.1 .01][.001 0][0 sign]
///           sign nibble W=0 / E=1.
/// Altitude  (4 bytes, 0.1 m):     [m10000 m1000][m100 m10][m1 .1][0 sign]  sign +=0 / -=1.
/// Course    (2 bytes, 1°): BCD.    Speed (3 bytes, 0.1 km/h): BCD / 10.
/// Date      (7 bytes): BCD yyyymmddHHMMSS, UTC.
/// </summary>
public static class DPrsPositionCodec
{
    private static int Hi(byte b) => (b >> 4) & 0x0F;
    private static int Lo(byte b) => b & 0x0F;
    private static int Bcd(byte b) => Hi(b) * 10 + Lo(b);

    private static bool AllFf(ReadOnlySpan<byte> b)
    {
        foreach (byte x in b) if (x != 0xFF) return false;
        return true;
    }

    /// <summary>Latitude in signed decimal degrees (N positive), or null if absent (all-FF).</summary>
    public static double? DecodeLatitude(ReadOnlySpan<byte> b)
    {
        if (b.Length < 5 || AllFf(b.Slice(0, 5))) return null;
        int degrees = Hi(b[0]) * 10 + Lo(b[0]);
        int minInt  = Hi(b[1]) * 10 + Lo(b[1]);
        int frac    = Hi(b[2]) * 100 + Lo(b[2]) * 10 + Hi(b[3]);   // .mmm (3 digits)
        int sign    = Lo(b[4]);                                     // S=0 / N=1
        double val = degrees + (minInt + frac / 1000.0) / 60.0;
        return sign == 1 ? val : -val;
    }

    /// <summary>Longitude in signed decimal degrees (E positive), or null if absent.</summary>
    public static double? DecodeLongitude(ReadOnlySpan<byte> b)
    {
        if (b.Length < 6 || AllFf(b.Slice(0, 6))) return null;
        int degrees = Lo(b[0]) * 100 + Hi(b[1]) * 10 + Lo(b[1]);
        int minInt  = Hi(b[2]) * 10 + Lo(b[2]);
        int frac    = Hi(b[3]) * 100 + Lo(b[3]) * 10 + Hi(b[4]);   // .mmm
        int sign    = Lo(b[5]);                                     // W=0 / E=1
        double val = degrees + (minInt + frac / 1000.0) / 60.0;
        return sign == 1 ? val : -val;
    }

    /// <summary>Altitude in meters (signed), or null if absent.</summary>
    public static double? DecodeAltitudeMeters(ReadOnlySpan<byte> b)
    {
        if (b.Length < 4 || AllFf(b.Slice(0, 4))) return null;
        double m = Hi(b[0]) * 10000 + Lo(b[0]) * 1000 + Hi(b[1]) * 100 + Lo(b[1]) * 10
                 + Hi(b[2]) + Lo(b[2]) * 0.1;
        int sign = Lo(b[3]);   // +=0 / -=1
        return sign == 1 ? -m : m;
    }

    /// <summary>Course over ground in whole degrees, or null if absent.</summary>
    public static int? DecodeCourseDegrees(ReadOnlySpan<byte> b)
    {
        if (b.Length < 2 || AllFf(b.Slice(0, 2))) return null;
        return Bcd(b[0]) * 100 + Bcd(b[1]);
    }

    /// <summary>Speed over ground in km/h, or null if absent.</summary>
    public static double? DecodeSpeedKmh(ReadOnlySpan<byte> b)
    {
        if (b.Length < 3 || AllFf(b.Slice(0, 3))) return null;
        return (Bcd(b[0]) * 10000 + Bcd(b[1]) * 100 + Bcd(b[2])) / 10.0;
    }

    /// <summary>UTC timestamp from the 7-byte yyyymmddHHMMSS BCD field, or null if absent/invalid.</summary>
    public static DateTime? DecodeDateUtc(ReadOnlySpan<byte> b)
    {
        if (b.Length < 7 || AllFf(b.Slice(0, 7))) return null;
        int year = Bcd(b[0]) * 100 + Bcd(b[1]);
        int month = Bcd(b[2]), day = Bcd(b[3]);
        int hour = Bcd(b[4]), minute = Bcd(b[5]), second = Bcd(b[6]);
        try
        {
            return new DateTime(year, month, day, hour, minute, second, DateTimeKind.Utc);
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;   // out-of-range field → treat as no valid fix
        }
    }

    /// <summary>
    /// Decode the radio's own GPS fix from the 23 00 payload: latitude(5) longitude(6)
    /// altitude(4) course(2) speed(3) date(7) = 27 bytes. Missing trailing fields are
    /// tolerated (the radio may send fewer bytes when it has no fix).
    /// </summary>
    public static MyPosition DecodeMyPosition(ReadOnlySpan<byte> data)
    {
        double? lat = data.Length >= 5 ? DecodeLatitude(data.Slice(0, 5)) : null;
        double? lon = data.Length >= 11 ? DecodeLongitude(data.Slice(5, 6)) : null;
        double? alt = data.Length >= 15 ? DecodeAltitudeMeters(data.Slice(11, 4)) : null;
        int? course = data.Length >= 17 ? DecodeCourseDegrees(data.Slice(15, 2)) : null;
        double? speed = data.Length >= 20 ? DecodeSpeedKmh(data.Slice(17, 3)) : null;
        DateTime? when = data.Length >= 27 ? DecodeDateUtc(data.Slice(20, 7)) : null;
        bool hasFix = lat.HasValue && lon.HasValue;
        return new MyPosition(lat, lon, alt, course, speed, when, hasFix);
    }

    // ── Encode side (for transmitting a manually-entered position, 1A 05 0286) ──
    // The exact inverse of the latitude/longitude/altitude decoders above, same
    // nibble layout. Degrees-minutes with .mmm minutes; altitude in 0.1 m steps.

    private static byte Pack(int hiNibble, int loNibble) =>
        (byte)(((hiNibble & 0x0F) << 4) | (loNibble & 0x0F));

    /// <summary>Encode a signed latitude (N positive) as the 5-byte dd°mm.mmm field.</summary>
    public static byte[] EncodeLatitude(double latitude)
    {
        int sign = latitude >= 0 ? 1 : 0;                 // S=0 / N=1
        SplitDegMin(Math.Abs(latitude), out int deg, out int minInt, out int frac);
        return new[]
        {
            Pack(deg / 10, deg % 10),
            Pack(minInt / 10, minInt % 10),
            Pack(frac / 100, (frac / 10) % 10),
            Pack(frac % 10, 0),
            Pack(0, sign),
        };
    }

    /// <summary>Encode a signed longitude (E positive) as the 6-byte ddd°mm.mmm field.</summary>
    public static byte[] EncodeLongitude(double longitude)
    {
        int sign = longitude >= 0 ? 1 : 0;                // W=0 / E=1
        SplitDegMin(Math.Abs(longitude), out int deg, out int minInt, out int frac);
        return new[]
        {
            Pack(0, deg / 100),
            Pack((deg / 10) % 10, deg % 10),
            Pack(minInt / 10, minInt % 10),
            Pack(frac / 100, (frac / 10) % 10),
            Pack(frac % 10, 0),
            Pack(0, sign),
        };
    }

    /// <summary>Encode a signed altitude in meters as the 4-byte 0.1 m field.</summary>
    public static byte[] EncodeAltitudeMeters(double meters)
    {
        int sign = meters >= 0 ? 0 : 1;                   // +=0 / -=1
        double m = Math.Abs(meters);
        int whole = (int)Math.Floor(m);
        int tenths = (int)Math.Round((m - whole) * 10);
        if (tenths == 10) { tenths = 0; whole += 1; }
        return new[]
        {
            Pack((whole / 10000) % 10, (whole / 1000) % 10),
            Pack((whole / 100) % 10, (whole / 10) % 10),
            Pack(whole % 10, tenths),
            Pack(0, sign),
        };
    }

    /// <summary>
    /// Build the 15-byte "Manually entered position data" payload (1A 05 0286):
    /// latitude(5) longitude(6) altitude(4). With no altitude the 4 altitude bytes
    /// are sent as "FF" (as the reference specifies).
    /// </summary>
    public static byte[] EncodeManualPosition(double latitude, double longitude, double? altitudeMeters)
    {
        var buf = new byte[15];
        EncodeLatitude(latitude).CopyTo(buf, 0);
        EncodeLongitude(longitude).CopyTo(buf, 5);
        if (altitudeMeters is { } alt)
            EncodeAltitudeMeters(alt).CopyTo(buf, 11);
        else
            for (int i = 11; i < 15; i++) buf[i] = 0xFF;
        return buf;
    }

    // degrees + minutes(.mmm) split, with carry so 59.9996' rounds cleanly to the
    // next degree rather than producing an out-of-range minute.
    private static void SplitDegMin(double absDegrees, out int deg, out int minInt, out int frac)
    {
        deg = (int)Math.Floor(absDegrees);
        double minutes = (absDegrees - deg) * 60.0;
        minInt = (int)Math.Floor(minutes);
        frac = (int)Math.Round((minutes - minInt) * 1000.0);
        if (frac == 1000) { frac = 0; minInt += 1; }
        if (minInt == 60) { minInt = 0; deg += 1; }
    }

    /// <summary>
    /// Decode a received D-PRS Position/Object/Item record (the bytes after the
    /// 20 03 data-number): call sign(9) symbol(2) latitude(5) longitude(6) altitude(4)
    /// course(2) speed(3) [date(7)]. HasData is false for an empty (all-FF) call sign.
    /// </summary>
    public static DPrsStation DecodeDPrsStation(ReadOnlySpan<byte> record)
    {
        if (record.Length < 22)
            return new DPrsStation("", "", null, null, null, null, null, null, false);

        string call = DStarCodec.DecodeAscii(record.Slice(0, 9));
        string symbol = DStarCodec.DecodeAscii(record.Slice(9, 2));
        double? lat = DecodeLatitude(record.Slice(11, 5));
        double? lon = DecodeLongitude(record.Slice(16, 6));
        double? alt = record.Length >= 26 ? DecodeAltitudeMeters(record.Slice(22, 4)) : null;
        int? course = record.Length >= 28 ? DecodeCourseDegrees(record.Slice(26, 2)) : null;
        double? speed = record.Length >= 31 ? DecodeSpeedKmh(record.Slice(28, 3)) : null;
        DateTime? when = record.Length >= 38 ? DecodeDateUtc(record.Slice(31, 7)) : null;
        bool hasData = !string.IsNullOrWhiteSpace(call);
        return new DPrsStation(call, symbol, lat, lon, alt, course, speed, when, hasData);
    }
}
