namespace IcomRigControl.CivEngine.IcomLan;

/// <summary>
/// The obfuscation Icom's network remote protocol applies to the user name and
/// password in the login packet (and to the user name in the stream request).
/// It is a fixed substitution table, not encryption.
///
/// SOURCE (community — Icom has never published this protocol): the table and the
/// "character + position, wrap above 126" rule are identical in wfview
/// (include/icomudpbase.h, passcode(); GPLv3) and kappanhang (passcode.go; MIT),
/// two independent reverse-engineering efforts. IcomLanPasscodeTests checks a
/// known vector from each.
/// </summary>
public static class IcomLanPasscode
{
    /// The protocol carries at most 16 encoded characters per field.
    public const int MaxLength = 16;

    // Index = (printable ASCII code + position), 32..126. Entries below 32 are unused.
    private static readonly byte[] Table =
    {
        0x47, 0x5d, 0x4c, 0x42, 0x66, 0x20, 0x23, 0x46, 0x4e, 0x57, 0x45, 0x3d, 0x67, 0x76, 0x60, 0x41,
        0x62, 0x39, 0x59, 0x2d, 0x68, 0x7e, 0x7c, 0x65, 0x7d, 0x49, 0x29, 0x72, 0x73, 0x78, 0x21, 0x6e,
        0x5a, 0x5e, 0x4a, 0x3e, 0x71, 0x2c, 0x2a, 0x54, 0x3c, 0x3a, 0x63, 0x4f, 0x43, 0x75, 0x27, 0x79,
        0x5b, 0x35, 0x70, 0x48, 0x6b, 0x56, 0x6f, 0x34, 0x32, 0x6c, 0x30, 0x61, 0x6d, 0x7b, 0x2f, 0x4b,
        0x64, 0x38, 0x2b, 0x2e, 0x50, 0x40, 0x3f, 0x55, 0x33, 0x37, 0x25, 0x77, 0x24, 0x26, 0x74, 0x6a,
        0x28, 0x53, 0x4d, 0x69, 0x22, 0x5c, 0x44, 0x31, 0x36, 0x58, 0x3b, 0x7a, 0x51, 0x5f, 0x52,
    };
    private const int TableStart = 32;
    private const int TableEnd = 126;

    /// Encode a user name or password into the 16-byte field the radio expects
    /// (zero-padded; anything past 16 characters is dropped, as the radio does).
    public static byte[] Encode(string text)
    {
        var result = new byte[MaxLength];
        for (int i = 0; i < text.Length && i < MaxLength; i++)
        {
            int p = (text[i] & 0xff) + i;
            if (p > TableEnd)
                p = TableStart + p % (TableEnd + 1);
            // Characters outside printable ASCII cannot be typed on the radio's
            // Network User screen; encode them as 0 rather than throw.
            result[i] = p is >= TableStart and <= TableEnd ? Table[p - TableStart] : (byte)0;
        }
        return result;
    }
}
