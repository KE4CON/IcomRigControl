using System;
using System.Numerics;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Builds the 162 WSPR channel symbols (each 0-3) for a standard "type 1" message: a plain
/// callsign + a 4-character Maidenhead grid + a transmit power in dBm (e.g. "K1ABC FN42 37").
///
/// Every step is grounded on the WSJT-X WSPR encoder (lib/wsprd/wsprsim_utils.c
/// get_wspr_channel_symbols / pack_call / pack_grid4_power, and lib/wsprd fano encode), NOT
/// reconstructed from memory:
///   • Callsign → 28-bit N and grid+power → 22-bit M, packed into 50 bits + a 31-bit zero tail.
///   • Those 81 bits run through a constraint-length-32, rate-1/2 convolutional code with the
///     Layland-Lushbaugh generator polynomials 0xF2D05351 and 0xE4613C47 → 162 code bits.
///   • The 162 bits are interleaved by an 8-bit bit-reversal permutation.
///   • Each symbol = 2*codebit + sync, where sync is the fixed 162-bit pr3 pseudo-random vector.
///
/// The packing was verified independently against published values (9H1SIX → 67152074,
/// "JM75" 37 dBm → 1905381), and the whole chain against the WsprSharp end-to-end vector
/// (W8ZLW AA00 3 → 7 packed bytes F9 72 F2 8F BB 90 C0 and a known 162-symbol sequence) — see
/// WsprEncoderTests. Compound/slashed callsigns (WSPR "type 2/3" hashed messages) are out of
/// scope here; use a plain callsign. See CLAUDE.md WSPR.
/// </summary>
public static class WsprEncoder
{
    // Layland-Lushbaugh K=32, rate-1/2 generator polynomials (WSJT-X fano.c, #ifdef LL).
    private const uint Poly1 = 0xF2D05351;
    private const uint Poly2 = 0xE4613C47;

    /// The fixed 162-bit WSPR sync vector (WSJT-X get_wspr_channel_symbols pr3). Verbatim.
    public static readonly byte[] Sync =
    {
        1,1,0,0,0,0,0,0,1,0,0,0,1,1,1,0,0,0,1,0,
        0,1,0,1,1,1,1,0,0,0,0,0,0,0,1,0,0,1,0,1,
        0,0,0,0,0,0,1,0,1,1,0,0,1,1,0,1,0,0,0,1,
        1,0,1,0,0,0,0,1,1,0,1,0,1,0,1,0,1,0,0,1,
        0,0,1,0,1,1,0,0,0,1,1,0,1,0,1,0,0,0,1,0,
        0,0,0,0,1,0,0,1,0,0,1,1,1,0,1,1,0,0,1,1,
        0,1,0,0,0,1,1,1,0,0,0,0,0,1,0,1,0,0,1,1,
        0,0,0,0,0,0,0,1,1,0,1,0,1,1,0,0,0,1,1,0,
        0,0,
    };

    /// WSJT-X get_callsign_character_code: '0'-'9'→0-9, ' '→36, 'A'-'Z'→10-35, else -1.
    private static int CallCode(char ch)
    {
        if (ch >= '0' && ch <= '9') return ch - '0';
        if (ch == ' ') return 36;
        if (ch >= 'A' && ch <= 'Z') return ch - 'A' + 10;
        return -1;
    }

    /// WSJT-X get_locator_character_code: '0'-'9'→0-9, ' '→36, 'A'-'Z'→0-25, else -1.
    private static int LocCode(char ch)
    {
        if (ch >= '0' && ch <= '9') return ch - '0';
        if (ch == ' ') return 36;
        if (ch >= 'A' && ch <= 'Z') return ch - 'A';
        return -1;
    }

    /// Pack a plain callsign into the 28-bit N value (WSJT-X pack_call).
    public static uint PackCall(string callsign)
    {
        // Left-align into a 6-char field; shift right by one when position 2 isn't the digit.
        var call6 = new[] { ' ', ' ', ' ', ' ', ' ', ' ' };
        if (callsign.Length > 6) throw new ArgumentException("Callsign too long for WSPR.", nameof(callsign));
        if (callsign.Length >= 3 && char.IsDigit(callsign[2]))
        {
            for (int i = 0; i < callsign.Length; i++) call6[i] = callsign[i];
        }
        else if (callsign.Length >= 2 && char.IsDigit(callsign[1]))
        {
            for (int i = 1; i < callsign.Length + 1 && i < 6; i++) call6[i] = callsign[i - 1];
        }
        else
        {
            throw new ArgumentException(
                "WSPR needs a plain callsign with its number as the 2nd or 3rd character (e.g. K1ABC, W8ZLW). Slashed/compound calls aren't supported here.",
                nameof(callsign));
        }

        var c = new int[6];
        for (int i = 0; i < 6; i++)
        {
            c[i] = CallCode(call6[i]);
            if (c[i] < 0) throw new ArgumentException($"Callsign has an unusable character: '{call6[i]}'.", nameof(callsign));
        }
        long n = c[0];
        n = n * 36 + c[1];
        n = n * 10 + c[2];
        n = n * 27 + c[3] - 10;
        n = n * 27 + c[4] - 10;
        n = n * 27 + c[5] - 10;
        return (uint)n;
    }

    /// Pack a 4-char grid and a power (dBm) into the 22-bit M value (WSJT-X pack_grid4_power).
    public static uint PackGrid4Power(string grid4, int power)
    {
        if (grid4.Length != 4) throw new ArgumentException("Grid must be exactly 4 characters (e.g. FN42).", nameof(grid4));
        var g = new int[4];
        for (int i = 0; i < 4; i++)
        {
            g[i] = LocCode(grid4[i]);
            if (g[i] < 0) throw new ArgumentException($"Grid has an unusable character: '{grid4[i]}'.", nameof(grid4));
        }
        long m = (179 - 10 * g[0] - g[2]) * 180 + 10 * g[1] + g[3];
        m = m * 128 + power + 64;
        return (uint)m;
    }

    /// <summary>
    /// Encode a standard WSPR message to its 162 channel symbols (each 0-3).
    /// </summary>
    /// <param name="callsign">Plain callsign, e.g. "K1ABC" (upper/lower accepted).</param>
    /// <param name="grid4">4-character Maidenhead grid, e.g. "FN42".</param>
    /// <param name="powerDbm">Transmit power in dBm, 0-60.</param>
    public static byte[] Encode(string callsign, string grid4, int powerDbm)
    {
        callsign = (callsign ?? "").Trim().ToUpperInvariant();
        grid4 = (grid4 ?? "").Trim().ToUpperInvariant();
        if (callsign.Length < 3) throw new ArgumentException("Callsign is too short for WSPR.", nameof(callsign));
        if (powerDbm < 0 || powerDbm > 60) throw new ArgumentException("Power must be between 0 and 60 dBm.", nameof(powerDbm));

        uint n = PackCall(callsign);
        uint m = PackGrid4Power(grid4, powerDbm);

        // Pack 50 bits (N:28, M:22) + a 31-bit zero tail into 11 bytes (WSJT-X bit layout).
        var data = new byte[11];
        data[0] = (byte)(0xFF & (n >> 20));
        data[1] = (byte)(0xFF & (n >> 12));
        data[2] = (byte)(0xFF & (n >> 4));
        data[3] = (byte)(((n & 0x0F) << 4) + ((m >> 18) & 0x0F));
        data[4] = (byte)(0xFF & (m >> 10));
        data[5] = (byte)(0xFF & (m >> 2));
        data[6] = (byte)((m & 0x03) << 6);
        // data[7..10] are already 0 (the tail).

        byte[] code = Convolve(data);     // 162 code bits
        Interleave(code);                 // bit-reversal permutation in place

        var symbols = new byte[WsprProfile.SymbolCount];
        for (int i = 0; i < WsprProfile.SymbolCount; i++)
            symbols[i] = (byte)(2 * code[i] + Sync[i]);
        return symbols;
    }

    /// Exposes the packed 11-byte source (for verification/tests).
    public static byte[] PackMessageBytes(string callsign, string grid4, int powerDbm)
    {
        callsign = (callsign ?? "").Trim().ToUpperInvariant();
        grid4 = (grid4 ?? "").Trim().ToUpperInvariant();
        uint n = PackCall(callsign);
        uint m = PackGrid4Power(grid4, powerDbm);
        var data = new byte[11];
        data[0] = (byte)(0xFF & (n >> 20));
        data[1] = (byte)(0xFF & (n >> 12));
        data[2] = (byte)(0xFF & (n >> 4));
        data[3] = (byte)(((n & 0x0F) << 4) + ((m >> 18) & 0x0F));
        data[4] = (byte)(0xFF & (m >> 10));
        data[5] = (byte)(0xFF & (m >> 2));
        data[6] = (byte)((m & 0x03) << 6);
        return data;
    }

    /// Constraint-length-32, rate-1/2 convolution. Feeds the 88 message bits MSB-first, emits
    /// two code bits per input bit (POLY1 then POLY2), returns the first 162 (WSJT-X encode()).
    private static byte[] Convolve(byte[] data)
    {
        var outBits = new byte[data.Length * 8 * 2];
        uint reg = 0;
        int k = 0;
        for (int b = 0; b < data.Length; b++)
        {
            for (int i = 7; i >= 0; i--)
            {
                reg = (reg << 1) | (uint)((data[b] >> i) & 1);
                outBits[k++] = (byte)(BitOperations.PopCount(reg & Poly1) & 1);
                outBits[k++] = (byte)(BitOperations.PopCount(reg & Poly2) & 1);
            }
        }
        var code = new byte[WsprProfile.SymbolCount];
        Array.Copy(outBits, code, WsprProfile.SymbolCount);
        return code;
    }

    /// Reorder the 162 code bits by the 8-bit bit-reversal permutation (WSJT-X interleave()):
    /// walk indices i = 0,1,2…; for each, j = bitreverse8(i); if j < 162, place the next source
    /// bit at position j. (Published checks: i=1→j=128, i=13→j=176(skipped).)
    private static void Interleave(byte[] sym)
    {
        var tmp = new byte[WsprProfile.SymbolCount];
        int p = 0;
        int i = 0;
        while (p < WsprProfile.SymbolCount)
        {
            int j = BitReverse8(i);
            if (j < WsprProfile.SymbolCount)
            {
                tmp[j] = sym[p];
                p++;
            }
            i++;
        }
        Array.Copy(tmp, sym, WsprProfile.SymbolCount);
    }

    /// Reverse the low 8 bits of a value (so 0x01 → 0x80, 0x0D → 0xB0 = 176).
    private static int BitReverse8(int v)
    {
        int r = 0;
        for (int b = 0; b < 8; b++)
        {
            r = (r << 1) | (v & 1);
            v >>= 1;
        }
        return r;
    }
}
