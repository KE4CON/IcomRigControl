using System.Text;

namespace IcomRigControl.CivEngine;

/// <summary>
/// ASCII encode/decode for the IC-705's D-STAR (DV) call-sign and message fields.
/// Grounded on the IC-705 CI-V Reference "Command formats" (pp. 22, 25): call signs
/// use the characters 0-9, A-Z, space and "/", each field a fixed length, space-padded
/// on the right. Messages use printable ASCII. Pure and fully unit-testable — no I/O.
/// </summary>
public static class DStarCodec
{
    /// Valid characters in a D-STAR call-sign field (per the reference). Anything else
    /// is dropped so a stray character can't shift the fixed-width field.
    private static bool IsCallChar(char c) =>
        (c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || c == '/' || c == ' ';

    /// Encode a call sign into a fixed-length (default 8) ASCII field: upper-cased,
    /// invalid characters removed, truncated or right-padded with spaces to length.
    public static byte[] EncodeCallsign(string? callsign, int length = CivCommands.DvCallLength)
    {
        var sb = new StringBuilder(length);
        foreach (char raw in (callsign ?? string.Empty).ToUpperInvariant())
        {
            if (sb.Length >= length) break;
            if (IsCallChar(raw)) sb.Append(raw);
        }
        while (sb.Length < length) sb.Append(' ');
        return Encoding.ASCII.GetBytes(sb.ToString());
    }

    /// Encode a free-text field (note, message) to a fixed-length ASCII field: printable
    /// ASCII only, truncated or right-padded with spaces.
    public static byte[] EncodeText(string? text, int length)
    {
        var sb = new StringBuilder(length);
        foreach (char c in text ?? string.Empty)
        {
            if (sb.Length >= length) break;
            sb.Append(c is >= ' ' and <= '~' ? c : ' ');
        }
        while (sb.Length < length) sb.Append(' ');
        return Encoding.ASCII.GetBytes(sb.ToString());
    }

    /// MY call-sign set payload (command 1F 00): 8-char call + 4-char note = 12 ASCII bytes.
    public static byte[] EncodeMyCall(string? call, string? note)
    {
        var payload = new byte[CivCommands.DvCallLength + CivCommands.DvNoteLength];
        EncodeCallsign(call).CopyTo(payload, 0);
        EncodeText(note, CivCommands.DvNoteLength).CopyTo(payload, CivCommands.DvCallLength);
        return payload;
    }

    /// TX call-signs set payload (command 1F 01): UR + R1 + R2, each 8 ASCII = 24 bytes.
    public static byte[] EncodeTxCalls(string? ur, string? r1, string? r2)
    {
        var payload = new byte[CivCommands.DvCallLength * 3];
        EncodeCallsign(ur).CopyTo(payload, 0);
        EncodeCallsign(r1).CopyTo(payload, CivCommands.DvCallLength);
        EncodeCallsign(r2).CopyTo(payload, CivCommands.DvCallLength * 2);
        return payload;
    }

    /// Decode an ASCII field (call sign, note, or message) to a trimmed string. Bytes
    /// of 0xFF (the reference's "no data / not received" fill) are treated as blank, and
    /// trailing spaces are trimmed.
    public static string DecodeAscii(ReadOnlySpan<byte> bytes)
    {
        var sb = new StringBuilder(bytes.Length);
        foreach (byte b in bytes)
        {
            if (b == 0xFF) continue;            // "not received" fill
            sb.Append(b is >= 0x20 and <= 0x7E ? (char)b : ' ');
        }
        return sb.ToString().TrimEnd();
    }
}
