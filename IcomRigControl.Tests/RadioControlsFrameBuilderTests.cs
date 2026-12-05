using System;
using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

/// Frame-byte tests for the command-14 (level) and command-16 (function) control
/// surface plus the attenuator. The sub-command bytes were verified against the
/// official IC-705 CI-V Reference Guide and are shared by the IC-7300/MK2; these
/// tests use the IC-7300 address (0x94) like the other frame-builder tests.
public class RadioControlsFrameBuilderTests
{
    private static CivFrameBuilder Builder() => new(CivCommands.Addr7300);

    [Theory]
    [InlineData(0, 0x00, 0x00)]
    [InlineData(40, 0x00, 0x40)]
    [InlineData(100, 0x01, 0x00)]
    [InlineData(128, 0x01, 0x28)]
    [InlineData(255, 0x02, 0x55)]
    public void EncodeLevel_ProducesTwoByteBcd(int raw, byte b0, byte b1)
    {
        var bcd = BcdCodec.EncodeLevel(raw);
        Assert.Equal(new byte[] { b0, b1 }, bcd);
    }

    [Theory]
    [InlineData(300, 255)] // over-range clamps to 255
    [InlineData(-5, 0)]    // under-range clamps to 0
    public void EncodeLevel_ClampsOutOfRange(int raw, int expectedDecoded)
    {
        var bcd = BcdCodec.EncodeLevel(raw);
        Assert.Equal(expectedDecoded, BcdCodec.DecodeLevel(bcd));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(40)]
    [InlineData(99)]
    [InlineData(128)]
    [InlineData(200)]
    [InlineData(255)]
    public void EncodeLevel_DecodeLevel_RoundTrips(int raw)
    {
        Assert.Equal(raw, BcdCodec.DecodeLevel(BcdCodec.EncodeLevel(raw)));
    }

    [Fact]
    public void DecodeLevel_MatchesMeterDecoderRawLevel()
    {
        // The level reply and a meter reply share the same 2-byte BCD scale,
        // so the two decoders must agree.
        foreach (int raw in new[] { 0, 40, 120, 128, 241, 255 })
        {
            var bcd = BcdCodec.EncodeLevel(raw);
            Assert.Equal(MeterDecoder.DecodeRawLevel(bcd), BcdCodec.DecodeLevel(bcd));
        }
    }

    [Fact]
    public void SetLevel_AfGain_BuildsCommand14()
    {
        // FE FE 94 E0 14 01 00 40 FD  (AF level = 40)
        var frame = Builder().SetLevel(CivCommands.AfGain, 40);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x14, 0x01, 0x00, 0x40, 0xFD }, frame);
    }

    [Fact]
    public void SetLevel_RfPower_Max_BuildsCommand14()
    {
        // FE FE 94 E0 14 0A 02 55 FD  (RF power = 255)
        var frame = Builder().SetLevel(CivCommands.RfPower, 255);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x14, 0x0A, 0x02, 0x55, 0xFD }, frame);
    }

    [Fact]
    public void ReadLevel_BuildsCommand14WithNoData()
    {
        // FE FE 94 E0 14 02 FD  (read RF gain)
        var frame = Builder().ReadLevel(CivCommands.RfGain);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x14, 0x02, 0xFD }, frame);
    }

    [Fact]
    public void SetFunction_OnOff_BuildsCommand16()
    {
        // FE FE 94 E0 16 40 01 FD  (noise reduction ON)
        var on = Builder().SetFunction(CivCommands.FuncNoiseReduct, true);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x16, 0x40, 0x01, 0xFD }, on);

        var off = Builder().SetFunction(CivCommands.FuncNoiseReduct, false);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x16, 0x40, 0x00, 0xFD }, off);
    }

    [Fact]
    public void SetFunction_Stepped_BuildsCommand16WithValue()
    {
        // FE FE 94 E0 16 02 02 FD  (preamp = P.AMP2)
        var preamp = Builder().SetFunction(CivCommands.FuncPreamp, CivCommands.PreampAmp2);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x16, 0x02, 0x02, 0xFD }, preamp);

        // FE FE 94 E0 16 12 03 FD  (AGC = SLOW)
        var agc = Builder().SetFunction(CivCommands.FuncAgc, CivCommands.AgcSlow);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x16, 0x12, 0x03, 0xFD }, agc);
    }

    [Fact]
    public void ReadFunction_BuildsCommand16WithNoData()
    {
        // FE FE 94 E0 16 22 FD  (read noise blanker)
        var frame = Builder().ReadFunction(CivCommands.FuncNoiseBlanker);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x16, 0x22, 0xFD }, frame);
    }

    [Fact]
    public void SetAttenuator_UsesTwentyDbStep()
    {
        // FE FE 94 E0 11 20 FD (ON) / FE FE 94 E0 11 00 FD (OFF)
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x11, 0x20, 0xFD }, Builder().SetAttenuator(true));
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x11, 0x00, 0xFD }, Builder().SetAttenuator(false));
    }

    [Fact]
    public void ReadAttenuator_BuildsCommand11WithNoData()
    {
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x11, 0xFD }, Builder().ReadAttenuator());
    }
}
