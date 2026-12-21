namespace IcomRigControl.CivEngine;

public static class BcdCodec
{
    public static byte[] EncodeFrequency(long frequencyHz)
    {
        var result = new byte[5];
        long remaining = frequencyHz;
        for (int i = 0; i < 5; i++)
        {
            int lo = (int)(remaining % 10); remaining /= 10;
            int hi = (int)(remaining % 10); remaining /= 10;
            result[i] = (byte)((hi << 4) | lo);
        }
        return result;
    }

    public static long DecodeFrequency(ReadOnlySpan<byte> bcd)
    {
        long freq = 0;
        long multiplier = 1;
        for (int i = 0; i < 5; i++)
        {
            freq += (bcd[i] & 0x0F) * multiplier;
            multiplier *= 10;
            freq += ((bcd[i] >> 4) & 0x0F) * multiplier;
            multiplier *= 10;
        }
        return freq;
    }

    /// Encode a RIT / delta-TX offset frequency (command 21 00) as the Icom
    /// 3-byte field: two little-endian BCD bytes holding the magnitude in Hz
    /// (1 Hz, 10 Hz, 100 Hz, 1 kHz digits — the low two bytes of the standard
    /// frequency BCD), then a sign byte (00 = +, 01 = -). The offset is clamped
    /// to ±9999 Hz. Grounded on the IC-705/7300MK2/7300 CI-V references
    /// ("RIT frequency settings", command 21 00). Examples: +1230 Hz -> 30 12 00;
    /// -50 Hz -> 50 00 01; +9999 Hz -> 99 99 00.
    public static byte[] EncodeRitOffset(int offsetHz)
    {
        int clamped = Math.Clamp(offsetHz, -9999, 9999);
        int magnitude = Math.Abs(clamped);
        var freq = EncodeFrequency(magnitude); // 5-byte BCD; low two bytes are 0-9999 Hz
        return new[] { freq[0], freq[1], (byte)(clamped < 0 ? 0x01 : 0x00) };
    }

    /// Decode a RIT / delta-TX offset frequency (command 21 00 reply) back to a
    /// signed value in Hz. Needs at least 3 bytes (2 BCD magnitude + sign).
    public static int DecodeRitOffset(ReadOnlySpan<byte> bcd)
    {
        int magnitude = (bcd[0] & 0x0F)
                      + ((bcd[0] >> 4) & 0x0F) * 10
                      + (bcd[1] & 0x0F) * 100
                      + ((bcd[1] >> 4) & 0x0F) * 1000;
        return bcd.Length >= 3 && bcd[2] == 0x01 ? -magnitude : magnitude;
    }

    /// Encode a duplex offset (commands 0C / 0D, IC-705) as its 3-byte field, read
    /// nibble by nibble off the IC-705 CI-V reference p.16 ("Duplex Offset frequency
    /// setting"): byte 1 = 1 kHz | 100 Hz, byte 2 = 100 kHz | 10 kHz, byte 3 = 10 MHz
    /// (fixed 0) | 1 MHz. So the offset is 0 to 9.9999 MHz in 100 Hz steps.
    /// Examples: 600 kHz -> 00 60 00; 5 MHz -> 00 00 05; 1.6 MHz -> 00 60 01.
    public static byte[] EncodeDuplexOffset(long offsetHz)
    {
        long hundreds = Math.Clamp(offsetHz, 0, 9_999_900) / 100; // in 100 Hz units
        int d100 = (int)(hundreds % 10);
        int d1k = (int)(hundreds / 10 % 10);
        int d10k = (int)(hundreds / 100 % 10);
        int d100k = (int)(hundreds / 1000 % 10);
        int d1M = (int)(hundreds / 10000 % 10);
        return new[] { (byte)((d1k << 4) | d100), (byte)((d100k << 4) | d10k), (byte)d1M };
    }

    /// Decode the 3-byte duplex offset field (command 0C reply) to Hz.
    public static long DecodeDuplexOffset(ReadOnlySpan<byte> bcd)
    {
        if (bcd.Length < 3) return 0;
        return (bcd[0] & 0x0F) * 100L
             + ((bcd[0] >> 4) & 0x0F) * 1_000L
             + (bcd[1] & 0x0F) * 10_000L
             + ((bcd[1] >> 4) & 0x0F) * 100_000L
             + (bcd[2] & 0x0F) * 1_000_000L
             + ((bcd[2] >> 4) & 0x0F) * 10_000_000L;
    }

    /// Encode a signed split offset (Set-menu "SPLIT Offset" / "FM SPLIT Offset": IC-705
    /// 1A 05 0046, IC-7300MK2 1A 05 0034 / 0035) as its 4-byte field, read off the IC-705
    /// CI-V reference p.19 and the MK2 reference p.20 (the same diagram): byte 1 = 1 kHz |
    /// 100 Hz (fixed 0), byte 2 = 100 kHz | 10 kHz, byte 3 = 10 MHz (fixed 0) | 1 MHz,
    /// byte 4 = direction (00 = +, 01 = −). Range −9.999 to +9.999 MHz in 1 kHz steps.
    /// Examples: +600 kHz -> 00 60 00 00; −1.234 MHz -> 40 23 01 01.
    public static byte[] EncodeSplitOffsetKhz(int offsetKhz)
    {
        int v = Math.Clamp(offsetKhz, -9999, 9999);
        int m = Math.Abs(v);
        int d1k = m % 10, d10k = m / 10 % 10, d100k = m / 100 % 10, d1M = m / 1000 % 10;
        return new[]
        {
            (byte)(d1k << 4), (byte)((d100k << 4) | d10k), (byte)d1M, (byte)(v < 0 ? 0x01 : 0x00),
        };
    }

    /// Decode the 4-byte split-offset field back to signed kHz. Null if too short.
    public static int? DecodeSplitOffsetKhz(ReadOnlySpan<byte> bcd)
    {
        if (bcd.Length < 4) return null;
        int m = ((bcd[0] >> 4) & 0x0F)
              + (bcd[1] & 0x0F) * 10
              + ((bcd[1] >> 4) & 0x0F) * 100
              + (bcd[2] & 0x0F) * 1000;
        return bcd[3] == 0x01 ? -m : m;
    }

    /// One byte of two-digit BCD (0-99), as used by the tuning step (10) and the AGC time
    /// constant (1A 04): 13 -> 0x13.
    public static byte EncodeBcdByte(int n)
    {
        n = Math.Clamp(n, 0, 99);
        return (byte)(((n / 10) << 4) | (n % 10));
    }

    /// Decode one two-digit BCD byte: 0x13 -> 13.
    public static int DecodeBcdByte(byte b) => ((b >> 4) & 0x0F) * 10 + (b & 0x0F);

    /// Encode a 0-255 level value as the Icom 2-byte BCD used by command 14
    /// (level set/read): byte0 = the hundreds digit (0, 1 or 2), byte1 = the
    /// remaining two digits as BCD. Examples: 0 -&gt; 00 00; 40 -&gt; 00 40;
    /// 128 -&gt; 01 28; 255 -&gt; 02 55. This is the exact inverse of
    /// MeterDecoder.DecodeRawLevel. Values are clamped to 0-255.
    public static byte[] EncodeLevel(int raw)
    {
        if (raw < 0) raw = 0;
        if (raw > 255) raw = 255;
        int hundreds = raw / 100;       // 0, 1 or 2
        int rem      = raw % 100;
        int tens     = rem / 10;
        int ones     = rem % 10;
        return new byte[]
        {
            (byte)hundreds,
            (byte)((tens << 4) | ones),
        };
    }

    /// Decode a 2-byte command-14 level reply back to its 0-255 raw value
    /// (mirror of EncodeLevel; same math as MeterDecoder.DecodeRawLevel).
    public static int DecodeLevel(ReadOnlySpan<byte> bcd)
    {
        if (bcd.Length < 2) throw new ArgumentException("Level data must be at least 2 bytes.");
        int hi = ((bcd[0] >> 4) & 0x0F) * 10 + (bcd[0] & 0x0F);
        int lo = ((bcd[1] >> 4) & 0x0F) * 10 + (bcd[1] & 0x0F);
        return hi * 100 + lo;
    }

    /// Encode a CTCSS (PL) tone frequency, in Hz, as the Icom 3-byte BCD used by
    /// command 1B 00 (repeater tone) and 1B 01 (tone squelch). Byte layout, per
    /// the official IC-705 / IC-7300 CI-V reference (extracted from the reference
    /// PDF, not assumed): byte0 = 0x00 (two fixed leading zero digits),
    /// byte1 = (100 Hz digit &lt;&lt; 4) | 10 Hz digit, byte2 = (1 Hz digit &lt;&lt; 4) | 0.1 Hz
    /// digit. Examples: 88.5 Hz -&gt; 00 08 85; 100.0 Hz -&gt; 00 10 00; 156.7 Hz -&gt;
    /// 00 15 67; 254.1 Hz -&gt; 00 25 41.
    public static byte[] EncodeCtcssTone(double toneHz)
    {
        int tenths = (int)Math.Round(toneHz * 10.0, MidpointRounding.AwayFromZero);
        if (tenths < 0) tenths = 0;
        int hundreds = (tenths / 1000) % 10; // 100 Hz digit
        int tens     = (tenths / 100) % 10;  // 10 Hz digit
        int ones     = (tenths / 10) % 10;   // 1 Hz digit
        int dtenths  = tenths % 10;          // 0.1 Hz digit
        return new byte[]
        {
            0x00,
            (byte)((hundreds << 4) | tens),
            (byte)((ones << 4) | dtenths),
        };
    }

    /// Encode a DTCS (digital tone squelch) code and polarity as the 3-byte field for
    /// command 1B 02. Byte layout grounded VISUALLY on the IC-705 CI-V reference p.22
    /// "DTCS code and polarity setting" diagram (three circled bytes), NOT assumed:
    ///   byte0 = (TX polarity &lt;&lt; 4) | RX polarity   (0 = Normal, 1 = Reverse)
    ///   byte1 = 0 (fixed, high nibble) | first octal digit
    ///   byte2 = (second octal digit &lt;&lt; 4) | third octal digit
    /// The code is a 3-digit octal number, each digit 0..7 (e.g. "023" -&gt; 00 00 23,
    /// "754" with TX reverse -&gt; 10 07 54).
    public static byte[] EncodeDtcs(string code, bool txReverse, bool rxReverse)
    {
        code = (code ?? "").Trim();
        if (code.Length != 3) throw new ArgumentException("DTCS code must be 3 octal digits.", nameof(code));
        int d1 = code[0] - '0', d2 = code[1] - '0', d3 = code[2] - '0';
        if ((uint)d1 > 7 || (uint)d2 > 7 || (uint)d3 > 7)
            throw new ArgumentException("DTCS code digits must each be 0..7.", nameof(code));
        return new byte[]
        {
            (byte)(((txReverse ? 1 : 0) << 4) | (rxReverse ? 1 : 0)),
            (byte)d1,
            (byte)((d2 << 4) | d3),
        };
    }

    /// Decode a 3-byte DTCS field (command 1B 02) back to (code, txReverse, rxReverse).
    public static (string Code, bool TxReverse, bool RxReverse) DecodeDtcs(ReadOnlySpan<byte> data)
    {
        bool tx = ((data[0] >> 4) & 0x0F) != 0;
        bool rx = (data[0] & 0x0F) != 0;
        int d1 = data[1] & 0x0F;
        int d2 = (data[2] >> 4) & 0x0F;
        int d3 = data[2] & 0x0F;
        return ($"{d1}{d2}{d3}", tx, rx);
    }

    /// Decode a 3-byte Icom CTCSS tone BCD (command 1B 00 / 1B 01) back to Hz.
    public static double DecodeCtcssTone(ReadOnlySpan<byte> bcd)
    {
        int hundreds = (bcd[1] >> 4) & 0x0F;
        int tens     = bcd[1] & 0x0F;
        int ones     = (bcd[2] >> 4) & 0x0F;
        int dtenths  = bcd[2] & 0x0F;
        return (hundreds * 100 + tens * 10 + ones) + dtenths / 10.0;
    }

    /// Encode a Center-mode spectrum-scope span value, in Hz, as the Icom 6-byte
    /// field used by command 27 15 ("Scope span settings (in the Center mode
    /// Scope)"). Byte layout, grounded nibble-by-nibble on the IC-705 CI-V
    /// reference p.28 "Command formats" diagram (six circled bytes ①..⑥, NOT
    /// assumed): byte0 = 0x00 (two fixed leading zero digits), then bytes 1..5 are
    /// exactly the standard 5-byte little-endian operating-frequency BCD of the
    /// span value — byte1 = (10 Hz &lt;&lt; 4) | 1 Hz, byte2 = (1 kHz &lt;&lt; 4) | 100 Hz,
    /// byte3 = (100 kHz &lt;&lt; 4) | 10 kHz, byte4 = (10 MHz &lt;&lt; 4) | 1 MHz,
    /// byte5 = (1 GHz &lt;&lt; 4) | 100 MHz. The value is the radio's ± half-span, so the
    /// eight selectable spans encode as: 2500 (±2.5 kHz) -&gt; 00 00 25 00 00 00,
    /// 5000 -&gt; 00 00 50 00 00 00, 10000 -&gt; 00 00 00 01 00 00,
    /// 25000 -&gt; 00 00 50 02 00 00, 50000 -&gt; 00 00 00 05 00 00,
    /// 100000 -&gt; 00 00 00 10 00 00, 250000 -&gt; 00 00 00 25 00 00,
    /// 500000 -&gt; 00 00 00 50 00 00.
    public static byte[] EncodeScopeSpanHz(long spanHz)
    {
        if (spanHz < 0) spanHz = 0;
        var freq = EncodeFrequency(spanHz); // 5-byte little-endian BCD (bytes ②..⑥)
        return new byte[] { 0x00, freq[0], freq[1], freq[2], freq[3], freq[4] };
    }

    /// Decode a command-27-15 scope-span reply (the 6-byte field: a fixed 0x00
    /// pad byte followed by the standard 5-byte little-endian frequency BCD) back
    /// to the radio's ± half-span in Hz. Inverse of EncodeScopeSpanHz. Tolerant of
    /// a short reply by decoding whatever frequency bytes follow the pad.
    public static long DecodeScopeSpanHz(ReadOnlySpan<byte> bcd)
    {
        if (bcd.Length < 2) return 0;
        // Skip the leading 0x00 pad byte; the rest is little-endian frequency BCD.
        var freq = bcd.Slice(1);
        long hz = 0, multiplier = 1;
        foreach (var b in freq)
        {
            hz += (b & 0x0F) * multiplier;
            multiplier *= 10;
            hz += ((b >> 4) & 0x0F) * multiplier;
            multiplier *= 10;
        }
        return hz;
    }

    /// Encode a spectrum-scope reference level, in dB, as the Icom 4-byte field
    /// used by command 27 19 ("Scope Reference level settings"). Byte layout,
    /// grounded nibble-by-nibble on the IC-705 CI-V reference p.27 "Command
    /// formats" diagram (eight nibbles, NOT assumed): byte0 = 0x00 (two fixed
    /// zero digits); byte1 = (10 dB digit &lt;&lt; 4) | 1 dB digit; byte2 = (0.1 dB
    /// digit &lt;&lt; 4) | 0 (the 0.01 dB digit is fixed 0); byte3 = sign
    /// (0x00 = + / 0x01 = -). Adjustable range -20.0 dB .. +20.0 dB in 0.5 dB
    /// steps, so the value is clamped and snapped to the nearest 0.5 dB.
    /// Examples: +12.5 -&gt; 00 12 50 00; -20.0 -&gt; 00 20 00 01; 0.0 -&gt; 00 00 00 00;
    /// +5.5 -&gt; 00 05 50 00.
    public static byte[] EncodeScopeRefLevel(double db)
    {
        // Clamp to the adjustable range and snap to the 0.5 dB grid.
        if (db < -20.0) db = -20.0;
        if (db > 20.0) db = 20.0;
        double snapped = Math.Round(db * 2.0, MidpointRounding.AwayFromZero) / 2.0;
        byte sign = snapped < 0 ? (byte)0x01 : (byte)0x00;
        double mag = Math.Abs(snapped);
        int whole = (int)mag;                 // 0..20
        int tens = (whole / 10) % 10;         // 10 dB digit: 0, 1, 2
        int ones = whole % 10;                // 1 dB digit: 0..9
        int tenths = (int)Math.Round((mag - whole) * 10.0, MidpointRounding.AwayFromZero) % 10; // 0 or 5
        return new byte[]
        {
            0x00,
            (byte)((tens << 4) | ones),
            (byte)(tenths << 4),
            sign,
        };
    }

    /// Decode a command-27-19 scope reference-level reply (the 4-byte field) back
    /// to dB. Inverse of EncodeScopeRefLevel. Tolerant of a short reply.
    public static double DecodeScopeRefLevel(ReadOnlySpan<byte> bcd)
    {
        if (bcd.Length < 4) return 0;
        int tens = (bcd[1] >> 4) & 0x0F;
        int ones = bcd[1] & 0x0F;
        int tenths = (bcd[2] >> 4) & 0x0F;
        double mag = tens * 10 + ones + tenths / 10.0;
        return bcd[3] == 0x01 ? -mag : mag;
    }

    /// Decode a 5-byte scope edge/center frequency as it appears inside the
    /// command 27 00 waveform-data header (Fixed/Scroll modes send a lower and a
    /// higher edge; Center modes send a center frequency). Standard little-endian
    /// frequency BCD, EXCEPT the top nibble (the 1 GHz digit) may be 0xF, which
    /// per the IC-705/IC-7300 CI-V reference p.26 means "the lower edge frequency
    /// is a negative value" — it is a sign flag, not a digit, so the magnitude is
    /// decoded with that nibble treated as 0 and the result negated. Grounded on
    /// the reference, not assumed.
    public static long DecodeScopeEdgeFrequency(ReadOnlySpan<byte> bcd)
    {
        if (bcd.Length < 5) return 0;
        bool negative = ((bcd[4] >> 4) & 0x0F) == 0x0F;
        long hz = 0, multiplier = 1;
        for (int i = 0; i < 5; i++)
        {
            int lo = bcd[i] & 0x0F;
            int hi = (bcd[i] >> 4) & 0x0F;
            if (i == 4 && negative) hi = 0; // the 0xF is a sign flag, not a digit
            hz += lo * multiplier; multiplier *= 10;
            hz += hi * multiplier; multiplier *= 10;
        }
        return negative ? -hz : hz;
    }

    // ── Clock / date / UTC-offset (command 1A 05 Time-Set group) ─────────────────
    // Every field is packed as plain BCD of the human-readable value, grounded on the
    // IC-705 and IC-7300MK2 CI-V references (Time Set group) and the long-used IC-7300
    // community tooling. The per-radio ITEM NUMBERS differ and live in Transceiver;
    // these encoders only produce the data bytes, which are identical across the three.

    /// One byte of BCD for a value 0-99 (tens in the high nibble, ones in the low).
    private static byte Bcd2(int value)
    {
        if (value < 0) value = 0;
        if (value > 99) value = 99;
        return (byte)(((value / 10) << 4) | (value % 10));
    }

    /// Encode a date as 4 BCD bytes YYYY MM DD, e.g. 2026-12-08 -&gt; 20 26 12 08.
    /// This is the data for the Time-Set "Date" item (IC-7300 1A 05 0094,
    /// IC-7300MK2 1A 05 0132, IC-705 1A 05 0165).
    public static byte[] EncodeDate(int year, int month, int day) => new[]
    {
        Bcd2(year / 100),   // century (20)
        Bcd2(year % 100),   // year within century (26)
        Bcd2(month),
        Bcd2(day),
    };

    /// Decode a 4-byte YYYYMMDD BCD date back to (year, month, day).
    public static (int Year, int Month, int Day) DecodeDate(ReadOnlySpan<byte> bcd)
    {
        if (bcd.Length < 4) return (0, 0, 0);
        int century = ((bcd[0] >> 4) & 0x0F) * 10 + (bcd[0] & 0x0F);
        int yy      = ((bcd[1] >> 4) & 0x0F) * 10 + (bcd[1] & 0x0F);
        int month   = ((bcd[2] >> 4) & 0x0F) * 10 + (bcd[2] & 0x0F);
        int day     = ((bcd[3] >> 4) & 0x0F) * 10 + (bcd[3] & 0x0F);
        return (century * 100 + yy, month, day);
    }

    /// Encode a 24-hour time as 2 BCD bytes HH MM, e.g. 13:05 -&gt; 13 05.
    /// Data for the Time-Set "Time" item (IC-7300 0095, MK2 0133, IC-705 0166).
    public static byte[] EncodeTime(int hour, int minute) => new[]
    {
        Bcd2(hour),
        Bcd2(minute),
    };

    /// Decode a 2-byte HHMM BCD time back to (hour, minute).
    public static (int Hour, int Minute) DecodeTime(ReadOnlySpan<byte> bcd)
    {
        if (bcd.Length < 2) return (0, 0);
        int hour   = ((bcd[0] >> 4) & 0x0F) * 10 + (bcd[0] & 0x0F);
        int minute = ((bcd[1] >> 4) & 0x0F) * 10 + (bcd[1] & 0x0F);
        return (hour, minute);
    }

    /// Encode a UTC offset as 3 bytes: HH MM (BCD of the absolute offset) then a sign
    /// byte — 0x00 = + (ahead of UTC / east), 0x01 = − (behind UTC / west). Grounded
    /// verbatim on the IC-705 and IC-7300MK2 CI-V reference UTC-offset format diagrams
    /// ("00=+ (plus), 01=- (minus)"). Data for the "UTC Offset" item (IC-7300 0096,
    /// MK2 0136, IC-705 0170). Offset range per the reference is 00:00 ~ 14:00.
    public static byte[] EncodeUtcOffset(TimeSpan offset)
    {
        bool negative = offset < TimeSpan.Zero;
        TimeSpan abs = negative ? offset.Negate() : offset;
        int hours = abs.Hours;
        int minutes = abs.Minutes;
        if (hours > 14) { hours = 14; minutes = 0; } // reference caps at 14:00
        return new[]
        {
            Bcd2(hours),
            Bcd2(minutes),
            negative ? (byte)0x01 : (byte)0x00,
        };
    }

    /// Decode a 3-byte HHMM+sign UTC offset back to a TimeSpan (sign byte 0x01 = minus).
    public static TimeSpan DecodeUtcOffset(ReadOnlySpan<byte> bcd)
    {
        if (bcd.Length < 3) return TimeSpan.Zero;
        int hours   = ((bcd[0] >> 4) & 0x0F) * 10 + (bcd[0] & 0x0F);
        int minutes = ((bcd[1] >> 4) & 0x0F) * 10 + (bcd[1] & 0x0F);
        var ts = new TimeSpan(hours, minutes, 0);
        return bcd[2] == 0x01 ? ts.Negate() : ts;
    }
}
