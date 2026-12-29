namespace IcomRigControl.CivEngine;

/// <summary>
/// The Olivia / Contestia error-correcting code: one character per bit of the tone number, each spread
/// over a whole block as a Walsh function, scrambled, and moved to the next bit at every symbol.
/// Constants and order of operations are from fldigi's pj_mfsk.h and pj_fht.h (see
/// <see cref="OliviaProfile"/>); OliviaTests holds blocks made by that code.
/// </summary>
public static class OliviaCode
{
    private const ulong OliviaScramble = 0xE257E6D0291574EC;
    private const ulong ContestiaScramble = 0xEDB88320;
    private const int OliviaShift = 13;
    private const int ContestiaShift = 5;

    private const byte ContestiaSpace = 59, ContestiaReturn = 60, ContestiaBackspace = 61;
    private const int AsciiOffset = 32;

    /// Turns a block of characters (one per bit of a tone number, 0 = idle) into tone numbers, lowest tone 0.
    public static int[] EncodeBlock(OliviaProfile p, ReadOnlySpan<byte> characters)
    {
        int bits = p.BitsPerSymbol, length = p.SymbolsPerBlock;
        var symbols = new int[length];
        var walsh = new double[length];
        for (int bit = 0; bit < bits; bit++)
        {
            int code = p.Contestia ? ToContestia(characters[bit]) : characters[bit] & 0x7F;
            Array.Clear(walsh);
            walsh[code % length] = code < length ? 1 : -1;
            InverseWalsh(walsh);
            for (int t = 0; t < length; t++)
                if (walsh[t] < 0 != IsScrambled(p, bit, t))
                    symbols[t] |= 1 << ((bit + t) % bits);
        }
        for (int t = 0; t < length; t++) symbols[t] ^= symbols[t] >> 1; // Gray code: neighbors differ by one bit
        return symbols;
    }

    /// Decodes one character from soft bits (positive = 0). <paramref name="history"/> is a ring of
    /// whole symbols, oldest at <paramref name="oldest"/>. Adds to the signal and noise totals.
    internal static byte DecodeCharacter(OliviaProfile p, double[] history, int oldest, int bit, double[] work,
        ref double signal, ref double noise)
    {
        int bits = p.BitsPerSymbol, length = p.SymbolsPerBlock;
        for (int t = 0; t < length; t++)
        {
            double value = history[(oldest + t) % length * bits + (bit + t) % bits];
            work[t] = IsScrambled(p, bit, t) ? -value : value;
        }
        Walsh(work);

        double peak = 0, squares = 0;
        int position = 0;
        for (int t = 0; t < length; t++)
        {
            squares += work[t] * work[t];
            if (Math.Abs(work[t]) > Math.Abs(peak)) { peak = work[t]; position = t; }
        }
        signal += Math.Abs(peak);
        noise += (squares - peak * peak) / (length - 1);

        int code = peak < 0 ? position + length : position;
        return p.Contestia ? FromContestia(code) : (byte)code;
    }

    private static bool IsScrambled(OliviaProfile p, int bit, int time)
    {
        int position = (bit * (p.Contestia ? ContestiaShift : OliviaShift) + time) % p.SymbolsPerBlock;
        return ((p.Contestia ? ContestiaScramble : OliviaScramble) >> position & 1) != 0;
    }

    private static int ToContestia(byte c)
    {
        if (c is >= (byte)'a' and <= (byte)'z') c -= 'a' - 'A';
        return c switch
        {
            (byte)' ' => ContestiaSpace,
            (byte)'\r' => ContestiaReturn,
            (byte)'\b' => ContestiaBackspace,
            0 or (byte)'\n' => 0,
            >= 33 and <= 90 => c - AsciiOffset,
            _ => '?' - AsciiOffset,
        };
    }

    private static byte FromContestia(int code) => code switch
    {
        0 => 0,
        ContestiaSpace => (byte)' ',
        ContestiaReturn => (byte)'\r',
        ContestiaBackspace => (byte)'\b',
        _ => (byte)(code + AsciiOffset),
    };

    private static void Walsh(double[] data)
    {
        for (int step = 1; step < data.Length; step *= 2)
            for (int start = 0; start < data.Length; start += 2 * step)
                for (int i = start; i < start + step; i++)
                {
                    double a = data[i], b = data[i + step];
                    data[i] = b + a;
                    data[i + step] = b - a;
                }
    }

    private static void InverseWalsh(double[] data)
    {
        for (int step = data.Length / 2; step > 0; step /= 2)
            for (int start = 0; start < data.Length; start += 2 * step)
                for (int i = start; i < start + step; i++)
                {
                    double a = data[i], b = data[i + step];
                    data[i] = a - b;
                    data[i + step] = a + b;
                }
    }
}
