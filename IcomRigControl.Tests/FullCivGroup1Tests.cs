using System;
using System.Linq;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// Group 1 of "control every radio feature Icom documents": every byte below is read off the
/// IC-705 CI-V reference (2020-07-21) or the IC-7300MK2 CI-V reference (pages named per test).
public class FullCivGroup1CodecTests
{
    // Duplex offset, 705 ref p.16: byte1 = 1 kHz|100 Hz, byte2 = 100 kHz|10 kHz, byte3 = 0|1 MHz.
    [Theory]
    [InlineData(600_000L, new byte[] { 0x00, 0x60, 0x00 })]
    [InlineData(5_000_000L, new byte[] { 0x00, 0x00, 0x05 })]
    [InlineData(1_600_000L, new byte[] { 0x00, 0x60, 0x01 })]
    [InlineData(9_999_900L, new byte[] { 0x99, 0x99, 0x09 })]
    [InlineData(100L, new byte[] { 0x01, 0x00, 0x00 })]
    public void DuplexOffset_EncodesAndRoundTrips(long hz, byte[] expected)
    {
        Assert.Equal(expected, BcdCodec.EncodeDuplexOffset(hz));
        Assert.Equal(hz, BcdCodec.DecodeDuplexOffset(expected));
    }

    // Split offset, 705 ref p.19 / MK2 ref p.20: 1 kHz|0, 100 kHz|10 kHz, 0|1 MHz, direction.
    [Theory]
    [InlineData(600, new byte[] { 0x00, 0x60, 0x00, 0x00 })]
    [InlineData(-600, new byte[] { 0x00, 0x60, 0x00, 0x01 })]
    [InlineData(-1234, new byte[] { 0x40, 0x23, 0x01, 0x01 })]
    [InlineData(9999, new byte[] { 0x90, 0x99, 0x09, 0x00 })]
    [InlineData(0, new byte[] { 0x00, 0x00, 0x00, 0x00 })]
    public void SplitOffset_EncodesAndRoundTrips(int khz, byte[] expected)
    {
        Assert.Equal(expected, BcdCodec.EncodeSplitOffsetKhz(khz));
        Assert.Equal(khz, BcdCodec.DecodeSplitOffsetKhz(expected));
    }

    [Fact]
    public void BcdByte_IsTwoDigitBcd()
    {
        Assert.Equal(0x13, BcdCodec.EncodeBcdByte(13));
        Assert.Equal(13, BcdCodec.DecodeBcdByte(0x13));
        Assert.Equal(0x08, BcdCodec.EncodeBcdByte(8));
    }

    [Fact]
    public void Builder_Group1Frames_MatchTheReferences()
    {
        var b705 = new CivFrameBuilder(CivCommands.Addr705);
        var bMk2 = new CivFrameBuilder(CivCommands.Addr7300Mk2);
        // 0D + 600 kHz
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x0D, 0x00, 0x60, 0x00, 0xFD }, b705.SetDuplexOffset(600_000));
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x0C, 0xFD }, b705.ReadDuplexOffset());
        // 10 13 = 100 kHz step on the 705
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x10, 0x13, 0xFD }, b705.SetTuningStep(13));
        // 1A 04 10 = AGC time code 10
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xB6, 0xE0, 0x1A, 0x04, 0x10, 0xFD }, bMk2.SetAgcTime(10));
        // 1C 02 01 = XFC on
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xB6, 0xE0, 0x1C, 0x02, 0x01, 0xFD }, bMk2.SetXfc(true));
        // 12 00 01 = RX ANT on
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xB6, 0xE0, 0x12, 0x00, 0x01, 0xFD }, bMk2.SetRxAntenna(true));
        // 15 01 / 15 05 / 15 07 status reads
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xB6, 0xE0, 0x15, 0x01, 0xFD }, bMk2.ReadSquelchStatus());
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xB6, 0xE0, 0x15, 0x05, 0xFD }, bMk2.ReadVariousSquelchStatus());
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xB6, 0xE0, 0x15, 0x07, 0xFD }, bMk2.ReadOverflow());
        // 16 58 02 = SSB TX bandwidth NAR; 16 32 03 = APF NAR
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xB6, 0xE0, 0x16, 0x58, 0x02, 0xFD },
                     bMk2.SetFunction(CivCommands.FuncSsbTxBandwidth, CivCommands.TbwNarrow));
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xB6, 0xE0, 0x16, 0x32, 0x03, 0xFD },
                     bMk2.SetFunction(CivCommands.FuncApf, CivCommands.ApfNarrow));
    }

    [Fact]
    public void Parser_Command12_HasASubCommand()
    {
        var f = Assert.Single(new CivFrameParser().Feed(new byte[] { 0xFE, 0xFE, 0xE0, 0xB6, 0x12, 0x00, 0x01, 0xFD }));
        Assert.Equal((byte)0x00, f.SubCommand);
        Assert.Equal(new byte[] { 0x01 }, f.Data);
    }

    [Fact]
    public void TuningSteps_PerRadio()
    {
        Assert.Equal(14, RadioTuningSteps.For(RadioModel.IC705).Count);
        Assert.Equal(9, RadioTuningSteps.For(RadioModel.IC7300MK2).Count);
        Assert.Equal(9, RadioTuningSteps.For(RadioModel.IC7300).Count);
        Assert.Equal("100 kHz", RadioTuningSteps.For(RadioModel.IC705).Last().Label);
        Assert.Equal("25 kHz", RadioTuningSteps.For(RadioModel.IC7300MK2).Last().Label);
    }

    [Fact]
    public void AgcTime_LabelsFollowTheMode()
    {
        Assert.Equal("OFF", AgcTimeConstants.Label(0, "USB"));
        Assert.Equal("0.1 s", AgcTimeConstants.Label(1, "USB"));
        Assert.Equal("0.3 s", AgcTimeConstants.Label(1, "AM"));
        Assert.Equal("6.0 s", AgcTimeConstants.Label(13, "CW"));
        Assert.Equal("8.0 s", AgcTimeConstants.Label(13, "AM"));
    }

    [Theory]
    [InlineData("0.600", 600_000L)]
    [InlineData("5", 5_000_000L)]
    [InlineData("1.6 MHz", 1_600_000L)]
    [InlineData("0,6", 600_000L)]
    public void DuplexOffsetBox_ParsesMhz(string text, long hz)
    {
        Assert.True(FrequencyEntry.TryParseDuplexOffsetMhz(text, out long got));
        Assert.Equal(hz, got);
    }

    [Theory]
    [InlineData("")]
    [InlineData("-1")]
    [InlineData("12")]
    [InlineData("abc")]
    public void DuplexOffsetBox_RejectsBadInput(string text) =>
        Assert.False(FrequencyEntry.TryParseDuplexOffsetMhz(text, out _));

    [Fact]
    public void RadioMenu_SplitOffsetItems_AreActiveOffsetsOnAllThreeRadios()
    {
        var c705 = RadioMenuCatalog.Load(RadioModel.IC705);
        var split705 = c705.Items.Single(i => i.Item == "0046");
        Assert.Equal("offset", split705.Type);
        Assert.True(split705.Editable);

        var mk2 = RadioMenuCatalog.Load(RadioModel.IC7300MK2);
        Assert.All(mk2.Items.Where(i => i.Item is "0034" or "0035"), i => Assert.Equal("offset", i.Type));

        // The IC-7300's format page (manual 11a p.19-10, read 2026-12-24) shows the same 4-byte layout.
        var c7300 = RadioMenuCatalog.Load(RadioModel.IC7300);
        Assert.All(c7300.Items.Where(i => i.Item is "0031" or "0032"), i => { Assert.Equal("offset", i.Type); Assert.True(i.Editable); });

        Assert.Equal(new byte[] { 0x00, 0x60, 0x00, 0x01 }, RadioMenuCatalog.Encode(split705, -600));
        Assert.Equal(-600, RadioMenuCatalog.Decode(split705, new byte[] { 0x00, 0x60, 0x00, 0x01 }));
    }

    [Theory]
    [InlineData("-0.600", -600)]
    [InlineData("+1.6", 1600)]
    [InlineData("\u22120.6", -600)]
    public void RadioMenu_OffsetBox_ParsesMhz(string text, int khz)
    {
        Assert.True(FrequencyEntry.TryParseSplitOffsetMhz(text, out int got));
        Assert.Equal(khz, got);
    }
}

[Collection("SerialIo")]
public class FullCivGroup1TransceiverTests
{
    private static async Task WaitFor(Func<bool> condition)
    {
        for (int i = 0; i < 200 && !condition(); i++) await Task.Delay(10);
    }

    [Fact]
    public async Task Duplex_IsIc705Only_RegressionForThe7300Family()
    {
        // Bug found in this pass: the DUP row sent 0F 11/12 to the IC-7300 / MK2, which have no
        // duplex (MK2 CI-V ref p.4 lists 0F 00/01 only). Now nothing is sent on those radios.
        foreach (var model in new[] { RadioModel.IC7300, RadioModel.IC7300MK2 })
        {
            var transport = new FakeCivTransport();
            var tx = new Transceiver(transport, model);
            await tx.ConnectAsync();
            await tx.SetDuplexAsync(DuplexMode.Minus);
            await tx.SetDuplexOffsetAsync(600_000);
            Assert.False(tx.HasDuplex);
            Assert.Empty(transport.WrittenFrames);
        }

        var t705 = new FakeCivTransport();
        var r705 = new Transceiver(t705, RadioModel.IC705);
        await r705.ConnectAsync();
        await r705.SetDuplexAsync(DuplexMode.Minus);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x0F, 0x11, 0xFD }, t705.WrittenFrames.Last());
    }

    [Fact]
    public async Task Mk2Extras_AreSentOnlyToTheMk2()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();
        await tx.SetRxAntennaAsync(true);
        Assert.Empty(transport.WrittenFrames);
    }

    [Fact]
    public async Task Replies_UpdateGroup1State()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC705);
        await tx.ConnectAsync();
        int indicatorEvents = 0;
        tx.IndicatorsChanged += (_, _) => indicatorEvents++;

        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0xA4, 0x0C, 0x00, 0x60, 0x00, 0xFD });
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0xA4, 0x10, 0x12, 0xFD });
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0xA4, 0x1A, 0x04, 0x07, 0xFD });
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0xA4, 0x1C, 0x02, 0x01, 0xFD });
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0xA4, 0x15, 0x01, 0x01, 0xFD });
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0xA4, 0x15, 0x07, 0x01, 0xFD });
        await WaitFor(() => tx.Overflow);

        Assert.Equal(600_000, tx.DuplexOffsetHz);
        Assert.Equal((byte)12, tx.TuningStepCode);
        Assert.Equal((byte)7, tx.AgcTimeCode);
        Assert.True(tx.XfcOn);
        Assert.True(tx.SquelchOpen);
        Assert.True(tx.Overflow);
        Assert.Equal(2, indicatorEvents);

        // The same value again is not a change.
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0xA4, 0x15, 0x07, 0x01, 0xFD });
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0xA4, 0x15, 0x07, 0x00, 0xFD });
        await WaitFor(() => !tx.Overflow);
        Assert.Equal(3, indicatorEvents);
    }

    [Fact]
    public async Task Setters_SendAndCache()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC705);
        await tx.ConnectAsync();
        await tx.SetDuplexOffsetAsync(5_000_000);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x0D, 0x00, 0x00, 0x05, 0xFD }, transport.WrittenFrames.Last());
        Assert.Equal(5_000_000, tx.DuplexOffsetHz);
        await tx.SetAgcTimeAsync(20); // clamped to 13
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x1A, 0x04, 0x13, 0xFD }, transport.WrittenFrames.Last());
        await tx.SetRadioTuningStepAsync(3);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x10, 0x03, 0xFD }, transport.WrittenFrames.Last());
    }
}
