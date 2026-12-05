using System.Text;
using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// D-STAR / DV call-sign + message encoding and the received-data decode. All byte
/// layouts are grounded on the IC-705 CI-V Reference "Command formats" (pp. 22-25);
/// these pin the ASCII fixed-width fields and the RX parse. No hardware needed.
/// </summary>
public class DStarCodecTests
{
    [Fact]
    public void EncodeCallsign_PadsToEightWithSpaces()
    {
        byte[] b = DStarCodec.EncodeCallsign("KE4CON");
        Assert.Equal(8, b.Length);
        Assert.Equal("KE4CON  ", Encoding.ASCII.GetString(b));
    }

    [Fact]
    public void EncodeCallsign_UppercasesAndDropsInvalidChars()
    {
        byte[] b = DStarCodec.EncodeCallsign("w1aw!");   // '!' is not a valid call char
        Assert.Equal("W1AW    ", Encoding.ASCII.GetString(b));
    }

    [Fact]
    public void EncodeCallsign_TruncatesOverLength()
    {
        byte[] b = DStarCodec.EncodeCallsign("VERYLONGCALL");
        Assert.Equal("VERYLONG", Encoding.ASCII.GetString(b));
    }

    [Fact]
    public void EncodeMyCall_Is12Bytes_CallThenNote()
    {
        byte[] b = DStarCodec.EncodeMyCall("KE4CON", "IL");
        Assert.Equal(12, b.Length);
        Assert.Equal("KE4CON  ", Encoding.ASCII.GetString(b, 0, 8));
        Assert.Equal("IL  ", Encoding.ASCII.GetString(b, 8, 4));
    }

    [Fact]
    public void EncodeTxCalls_Is24Bytes_UrR1R2()
    {
        byte[] b = DStarCodec.EncodeTxCalls("CQCQCQ", "", "");
        Assert.Equal(24, b.Length);
        Assert.Equal("CQCQCQ  ", Encoding.ASCII.GetString(b, 0, 8));
        Assert.Equal("        ", Encoding.ASCII.GetString(b, 8, 8));
        Assert.Equal("        ", Encoding.ASCII.GetString(b, 16, 8));
    }

    [Fact]
    public void EncodeText_TruncatesTo20ForMessage()
    {
        byte[] b = DStarCodec.EncodeText("0123456789ABCDEFGHIJEXTRA", 20);
        Assert.Equal(20, b.Length);
        Assert.Equal("0123456789ABCDEFGHIJ", Encoding.ASCII.GetString(b));
    }

    [Fact]
    public void DecodeAscii_TrimsAndIgnoresFfFill()
    {
        Assert.Equal("KE4CON", DStarCodec.DecodeAscii(Encoding.ASCII.GetBytes("KE4CON  ")));
        Assert.Equal("", DStarCodec.DecodeAscii(new byte[] { 0xFF, 0xFF, 0xFF }));
    }
}

public class DStarFrameBuilderTests
{
    private readonly CivFrameBuilder _b = new(CivCommands.Addr705);

    [Fact]
    public void SetDvMyCall_BuildsCommand1F00()
    {
        byte[] f = _b.SetDvMyCall("KE4CON", "IL");
        // FE FE A4 E0 1F 00 <12 ASCII> FD
        Assert.Equal(CivCommands.DvCallSign, f[4]);
        Assert.Equal(CivCommands.DvMyCall, f[5]);
        Assert.Equal("KE4CON  IL  ", Encoding.ASCII.GetString(f, 6, 12));
        Assert.Equal(CivCommands.EndOfMessage, f[^1]);
    }

    [Fact]
    public void SetDvTxCalls_BuildsCommand1F01_With24Ascii()
    {
        byte[] f = _b.SetDvTxCalls("CQCQCQ", "", "");
        Assert.Equal(CivCommands.DvCallSign, f[4]);
        Assert.Equal(CivCommands.DvTxCalls, f[5]);
        Assert.Equal(24, f.Length - 7); // 5 header + sub + 24 + FD => len 31
        Assert.Equal("CQCQCQ  ", Encoding.ASCII.GetString(f, 6, 8));
    }

    [Fact]
    public void SetDvTxMessage_BuildsCommand1F02_Padded20()
    {
        byte[] f = _b.SetDvTxMessage("HI");
        Assert.Equal(CivCommands.DvCallSign, f[4]);
        Assert.Equal(CivCommands.DvTxMessage, f[5]);
        Assert.Equal("HI                  ", Encoding.ASCII.GetString(f, 6, 20));
    }

    [Fact]
    public void ReadDvRxCall_BuildsCommand20_00_01()
    {
        byte[] f = _b.ReadDvRxCall();
        Assert.Equal(CivCommands.DvRxData, f[4]);
        Assert.Equal(CivCommands.DvRxCategoryCall, f[5]);
        Assert.Equal(CivCommands.DvRxRead, f[6]);
        Assert.Equal(CivCommands.EndOfMessage, f[7]);
    }

    [Fact]
    public void SetAutoDvRxCall_BuildsCommand20_00_00_On()
    {
        byte[] f = _b.SetAutoDvRxCall(true);
        Assert.Equal(CivCommands.DvRxData, f[4]);
        Assert.Equal(CivCommands.DvRxCategoryCall, f[5]);
        Assert.Equal(CivCommands.DvRxAuto, f[6]);
        Assert.Equal(0x01, f[7]);
    }
}

public class DStarRxDecoderTests
{
    [Fact]
    public void DecodeCall_ReadsCallerNoteCalledAndRepeaters()
    {
        // [flag1][flag2] caller(8) note(4) called(8) R1(8) R2(8) = 38 bytes
        var block = new List<byte> { 0x00, 0x00 };
        block.AddRange(Encoding.ASCII.GetBytes("JA1ABC  "));   // caller
        block.AddRange(Encoding.ASCII.GetBytes("TKY "));       // note
        block.AddRange(Encoding.ASCII.GetBytes("CQCQCQ  "));   // called
        block.AddRange(Encoding.ASCII.GetBytes("JP1YIU A"));   // R1
        block.AddRange(Encoding.ASCII.GetBytes("JP1YIU G"));   // R2

        DvRxCall rx = DStarRxDecoder.DecodeCall(block.ToArray());
        Assert.True(rx.HasData);
        Assert.Equal("JA1ABC", rx.Caller);
        Assert.Equal("TKY", rx.CallerNote);
        Assert.Equal("CQCQCQ", rx.Called);
        Assert.Equal("JP1YIU A", rx.Rpt1);
        Assert.Equal("JP1YIU G", rx.Rpt2);
    }

    [Fact]
    public void DecodeCall_AllFfCaller_IsNoData()
    {
        var block = new byte[38];
        for (int i = 0; i < block.Length; i++) block[i] = 0xFF;
        DvRxCall rx = DStarRxDecoder.DecodeCall(block);
        Assert.False(rx.HasData);
    }

    [Fact]
    public void DecodeMessage_ReadsMessageAndCaller()
    {
        var block = new List<byte>();
        block.AddRange(Encoding.ASCII.GetBytes("Hello from Tokyo!   ")); // 20
        block.AddRange(Encoding.ASCII.GetBytes("JA1ABC  "));            // caller 8
        block.AddRange(Encoding.ASCII.GetBytes("TKY "));                // note 4
        DvRxMessage rx = DStarRxDecoder.DecodeMessage(block.ToArray());
        Assert.True(rx.HasData);
        Assert.Equal("Hello from Tokyo!", rx.Message);
        Assert.Equal("JA1ABC", rx.Caller);
    }

    [Fact]
    public void DecodeCall_ShortBlock_IsNoDataNotThrow()
    {
        DvRxCall rx = DStarRxDecoder.DecodeCall(new byte[] { 0x00, 0x00, 0x41 });
        Assert.False(rx.HasData);
    }
}
