using System;

namespace IcomRigControl.CivEngine;

/// <summary>A decoded standard WSPR message: callsign + 4-char grid + power in dBm.</summary>
public sealed record WsprMessage(string Callsign, string Grid, int PowerDbm)
{
    public override string ToString() => $"{Callsign} {Grid} {PowerDbm}";
}

/// <summary>
/// Turns the bytes the Fano decoder recovers back into a human message — the exact inverse of
/// <see cref="WsprEncoder"/>. Two stages:
///   1. Unpick the 28-bit callsign value N and the 22-bit grid+power value M from the first message
///      bytes, reversing the encoder's documented bit layout.
///   2. Reverse the base-arithmetic packing (WSJT-X pack_call / pack_grid4_power) to recover the
///      six callsign characters, the four grid characters, and the power.
///
/// Grounded on the WSJT-X / TLeconte wsprd unpack routines (unpackcall / unpackgrid), and the grid
/// algebra is re-derived directly from this project's own verified pack formula, so it is checked
/// two independent ways (see the tests, which round-trip the published W8ZLW / K1ABC vectors).
/// Only "type 1" messages (plain callsign) are produced here, matching our encoder; a packed value
/// that is not a plain type-1 message is reported as unsupported rather than mis-decoded.
/// </summary>
public static class WsprMessageUnpack
{
    // WSJT-X callsign/grid character set: 0-9, A-Z, space (index 36).
    private const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ ";

    // Largest valid packed callsign value: 37 * 36 * 10 * 27 * 27 * 27.
    private const uint MaxCall = 37u * 36u * 10u * 27u * 27u * 27u; // 262177560

    /// <summary>
    /// Unpack the decoder's message bytes (as produced by <see cref="WsprFanoDecoder.Decode"/>)
    /// into a <see cref="WsprMessage"/>, or null if the bytes are not a valid plain WSPR message.
    /// </summary>
    public static WsprMessage? Unpack(byte[] data)
    {
        if (data is null || data.Length < 7) return null;

        // Reverse WsprEncoder's bit layout of N (28 bits) and M (22 bits).
        uint n = ((uint)data[0] << 20) | ((uint)data[1] << 12) | ((uint)data[2] << 4) | ((uint)data[3] >> 4);
        uint m = (((uint)data[3] & 0x0F) << 18) | ((uint)data[4] << 10) | ((uint)data[5] << 2) | ((uint)data[6] >> 6);

        string? call = UnpackCall(n);
        if (call is null) return null;

        var grid = UnpackGridPower(m);
        if (grid is null) return null;

        return new WsprMessage(call, grid.Value.Grid, grid.Value.Power);
    }

    /// <summary>Reverse pack_call: 28-bit value → plain callsign, or null if out of range.</summary>
    public static string? UnpackCall(uint n)
    {
        if (n >= MaxCall) return null;
        var c = new char[6];
        c[5] = Alphabet[(int)(n % 27) + 10]; n /= 27;
        c[4] = Alphabet[(int)(n % 27) + 10]; n /= 27;
        c[3] = Alphabet[(int)(n % 27) + 10]; n /= 27;
        c[2] = Alphabet[(int)(n % 10)]; n /= 10;
        c[1] = Alphabet[(int)(n % 36)]; n /= 36;
        c[0] = Alphabet[(int)n];
        string call = new string(c).Trim();
        return call.Length == 0 ? null : call;
    }

    /// <summary>
    /// Reverse pack_grid4_power: 22-bit value → 4-char grid + power (dBm), or null if it is not a
    /// plain type-1 message. Derived from this project's pack formula
    /// <c>m = (179 - 10*g0 - g2)*180 + 10*g1 + g3; m = m*128 + power + 64</c>.
    /// </summary>
    public static (string Grid, int Power)? UnpackGridPower(uint m)
    {
        int power = (int)(m & 127) - 64;
        if (power < 0 || power > 60) return null; // type 2/3 (hashed/compound) — not produced here

        uint gfull = m >> 7;
        if (gfull >= 180u * 180u) return null;

        int q = (int)(gfull / 180); // = 179 - 10*g0 - g2
        int r = (int)(gfull % 180); // = 10*g1 + g3
        int t = 179 - q;            // = 10*g0 + g2
        int g0 = t / 10, g2 = t % 10;
        int g1 = r / 10, g3 = r % 10;
        if (g0 < 0 || g0 > 17 || g1 < 0 || g1 > 17) return null;

        string grid = $"{(char)('A' + g0)}{(char)('A' + g1)}{g2}{g3}";
        return (grid, power);
    }
}
