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

    /// Decode a 3-byte Icom CTCSS tone BCD (command 1B 00 / 1B 01) back to Hz.
    public static double DecodeCtcssTone(ReadOnlySpan<byte> bcd)
    {
        int hundreds = (bcd[1] >> 4) & 0x0F;
        int tens     = bcd[1] & 0x0F;
        int ones     = (bcd[2] >> 4) & 0x0F;
        int dtenths  = bcd[2] & 0x0F;
        return (hundreds * 100 + tens * 10 + ones) + dtenths / 10.0;
    }
}
