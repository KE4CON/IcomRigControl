namespace IcomRigControl.CivEngine;

/// <summary>The call signs decoded from a received DV transmission (command 20 00 xx).</summary>
public sealed record DvRxCall(
    string Caller, string CallerNote, string Called, string Rpt1, string Rpt2, bool HasData);

/// <summary>The short text message from a received DV transmission (command 20 01 xx).</summary>
public sealed record DvRxMessage(string Message, string Caller, bool HasData);

/// <summary>
/// Decodes the IC-705's received-DV data blocks. Byte layout grounded on the IC-705
/// CI-V Reference "Command formats" (pp. 22-23):
///   RX call signs: [flag1][flag2][caller 8][note 4][called 8][R1 8][R2 8]  (38 bytes)
///   RX message:    [message 20][caller 8][note 4]                          (32 bytes)
/// The caller field is all 0xFF when nothing has been received since power-on. Pure and
/// defensive — short/garbled blocks yield "no data" rather than throwing.
/// </summary>
public static class DStarRxDecoder
{
    /// <paramref name="block"/> is the payload AFTER the two sub-command bytes (i.e. it
    /// starts at the first header-flag byte).
    public static DvRxCall DecodeCall(ReadOnlySpan<byte> block)
    {
        // 2 flag bytes + caller(8) + note(4) + called(8) + R1(8) + R2(8) = 38.
        if (block.Length < 38 || IsNoData(block.Slice(2, CivCommands.DvCallLength)))
            return new DvRxCall("", "", "", "", "", false);

        int i = 2; // skip the two header-flag bytes
        string caller = DStarCodec.DecodeAscii(block.Slice(i, 8)); i += 8;
        string note = DStarCodec.DecodeAscii(block.Slice(i, 4)); i += 4;
        string called = DStarCodec.DecodeAscii(block.Slice(i, 8)); i += 8;
        string rpt1 = DStarCodec.DecodeAscii(block.Slice(i, 8)); i += 8;
        string rpt2 = DStarCodec.DecodeAscii(block.Slice(i, 8));
        return new DvRxCall(caller, note, called, rpt1, rpt2, true);
    }

    /// <paramref name="block"/> is the payload AFTER the two sub-command bytes (i.e. it
    /// starts at the first message byte).
    public static DvRxMessage DecodeMessage(ReadOnlySpan<byte> block)
    {
        // message(20) + caller(8) + note(4) = 32; message alone is also acceptable.
        if (block.Length < CivCommands.DvMessageLength || IsNoData(block.Slice(0, 1)))
            return new DvRxMessage("", "", false);

        string message = DStarCodec.DecodeAscii(block.Slice(0, CivCommands.DvMessageLength));
        string caller = block.Length >= 28
            ? DStarCodec.DecodeAscii(block.Slice(CivCommands.DvMessageLength, 8))
            : "";
        return new DvRxMessage(message, caller, true);
    }

    private static bool IsNoData(ReadOnlySpan<byte> field)
    {
        foreach (byte b in field) if (b != 0xFF) return false;
        return true;
    }
}
