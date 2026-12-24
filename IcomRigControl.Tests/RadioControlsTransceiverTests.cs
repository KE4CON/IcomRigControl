using System.Linq;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using Xunit;

namespace IcomRigControl.Tests;

/// Transceiver-level tests for the radio-control API: setting a level/function sends
/// the right CI-V frame and caches the value, and a read reply from the radio updates
/// the cached state and raises the change event.
[Collection("SerialIo")]
public class RadioControlsTransceiverTests
{
    [Fact]
    public async Task SetLevelAsync_SendsCommand14AndCachesValue()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        (byte Sub, int Raw)? raised = null;
        tx.LevelChanged += (_, e) => raised = e;

        await tx.SetLevelAsync(CivCommands.AfGain, 40);

        // FE FE 94 E0 14 01 00 40 FD
        var frame = transport.WrittenFrames.Last();
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x14, 0x01, 0x00, 0x40, 0xFD }, frame);
        Assert.Equal(40, tx.Levels[CivCommands.AfGain]);
        Assert.Equal((CivCommands.AfGain, 40), raised);
    }

    [Fact]
    public async Task LevelReplyFromRadio_UpdatesCachedLevelAndRaisesEvent()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        (byte Sub, int Raw)? raised = null;
        tx.LevelChanged += (_, e) => raised = e;

        // Radio replies to a read of RF power (0A) with raw 128 -> BCD 01 28.
        // From = radio (0x94), To = controller (0xE0) so it isn't treated as an echo.
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0x94, 0x14, 0x0A, 0x01, 0x28, 0xFD });
        await Task.Delay(50);

        Assert.Equal(128, tx.Levels[CivCommands.RfPower]);
        Assert.Equal((CivCommands.RfPower, 128), raised);
    }

    [Fact]
    public async Task SetFunctionAsync_OnOff_SendsCommand16AndCaches()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        await tx.SetFunctionAsync(CivCommands.FuncNoiseReduct, true);

        // FE FE 94 E0 16 40 01 FD
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x16, 0x40, 0x01, 0xFD },
                     transport.WrittenFrames.Last());
        Assert.Equal(1, tx.Functions[CivCommands.FuncNoiseReduct]);
    }

    [Fact]
    public async Task SetFunctionAsync_Stepped_SendsValue()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        await tx.SetFunctionAsync(CivCommands.FuncAgc, CivCommands.AgcSlow);

        // FE FE 94 E0 16 12 03 FD
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x16, 0x12, 0x03, 0xFD },
                     transport.WrittenFrames.Last());
        Assert.Equal(CivCommands.AgcSlow, tx.Functions[CivCommands.FuncAgc]);
    }

    [Fact]
    public async Task FunctionReplyFromRadio_UpdatesCachedFunction()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        // Radio replies: preamp (02) = P.AMP1 (01)
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0x94, 0x16, 0x02, 0x01, 0xFD });
        await Task.Delay(50);

        Assert.Equal(CivCommands.PreampAmp1, tx.Functions[CivCommands.FuncPreamp]);
    }

    [Fact]
    public async Task SetAttenuatorAsync_SendsCommand11_AndReplyUpdatesState()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        // These replies come straight after the program's own change; switch the
        // read-back hold-off off so the reply is applied at once (StateSyncTests covers it).
        tx.ReadbackHoldOff = TimeSpan.Zero;
        await tx.SetAttenuatorAsync(true);
        // FE FE 94 E0 11 20 FD
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x11, 0x20, 0xFD },
                     transport.WrittenFrames.Last());
        Assert.True(tx.AttenuatorOn);

        // Radio reply says it's OFF now.
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0x94, 0x11, 0x00, 0xFD });
        await Task.Delay(50);
        Assert.False(tx.AttenuatorOn);
    }

    [Fact]
    public async Task SetSplitAsync_SendsCommand0F_CachesState_AndRaisesEvent()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        bool? raised = null;
        tx.SplitChanged += (_, on) => raised = on;

        await tx.SetSplitAsync(true);
        // Split on sends 0F 01 and then reads the transmit VFO frequency (25 01).
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x0F, 0x01, 0xFD },
                     transport.WrittenFrames[^2]);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x25, 0x01, 0xFD },
                     transport.WrittenFrames.Last());
        Assert.True(tx.SplitOn);
        Assert.Equal(true, raised);

        await tx.SetSplitAsync(false);
        // FE FE 94 E0 0F 00 FD  (no TX-freq read when split turns off)
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x0F, 0x00, 0xFD },
                     transport.WrittenFrames.Last());
        Assert.False(tx.SplitOn);
        Assert.Equal(false, raised);
    }

    [Fact]
    public void UnselectedVfoFrequencyReply_UpdatesStateAndRaisesEvent()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        long? raised = null;
        tx.UnselectedVfoFrequencyChanged += (_, hz) => raised = hz;

        // Radio → controller: 25 01 <14.100.000 MHz, 5-byte LE BCD> = 00 00 10 14 00.
        transport.SimulateIncoming(new byte[]
            { 0xFE, 0xFE, 0xE0, 0x94, 0x25, 0x01, 0x00, 0x00, 0x10, 0x14, 0x00, 0xFD });

        Assert.Equal(14_100_000, tx.UnselectedVfoFrequencyHz);
        Assert.Equal(14_100_000, raised);
    }

    [Fact]
    public void ReadUnselectedVfoFrequency_BuildsCommand2501()
    {
        var b = new CivFrameBuilder(0x94, 0xE0);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x25, 0x01, 0xFD },
                     b.ReadUnselectedVfoFrequency());
    }

    [Fact]
    public async Task SetUnselectedVfoFrequencyAsync_WritesSetThenReadBackOf2501()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();
        var b = new CivFrameBuilder(0x94, 0xE0);

        await tx.SetUnselectedVfoFrequencyAsync(14_079_000);

        // Writes the 25 01 SET frame with the transmit frequency, then reads it back (25 01).
        // Asserted against the builder's own output rather than hand-computed BCD bytes.
        Assert.Equal(b.SetUnselectedVfoFrequency(14_079_000), transport.WrittenFrames[^2]);
        Assert.Equal(b.ReadUnselectedVfoFrequency(), transport.WrittenFrames.Last());
    }

    [Fact]
    public async Task SetRitOffsetAsync_Sends2100_WithBcdAndSign_CachesAndRaises()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        int? raised = null;
        tx.RitOffsetChanged += (_, hz) => raised = hz;

        await tx.SetRitOffsetAsync(1230);
        // FE FE 94 E0 21 00 30 12 00 FD  (+1230 Hz)
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x21, 0x00, 0x30, 0x12, 0x00, 0xFD },
                     transport.WrittenFrames.Last());
        Assert.Equal(1230, tx.RitOffsetHz);
        Assert.Equal(1230, raised);

        await tx.SetRitOffsetAsync(-50);
        // FE FE 94 E0 21 00 50 00 01 FD  (-50 Hz)
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x21, 0x00, 0x50, 0x00, 0x01, 0xFD },
                     transport.WrittenFrames.Last());
        Assert.Equal(-50, tx.RitOffsetHz);
    }

    [Fact]
    public async Task SetRitAsync_And_SetDeltaTxAsync_SendCorrectSubcommands()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        bool? rit = null, dtx = null;
        tx.RitChanged += (_, on) => rit = on;
        tx.DeltaTxChanged += (_, on) => dtx = on;

        await tx.SetRitAsync(true);
        // FE FE 94 E0 21 01 01 FD
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x21, 0x01, 0x01, 0xFD },
                     transport.WrittenFrames.Last());
        Assert.True(tx.RitOn);
        Assert.Equal(true, rit);

        await tx.SetDeltaTxAsync(true);
        // FE FE 94 E0 21 02 01 FD
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x21, 0x02, 0x01, 0xFD },
                     transport.WrittenFrames.Last());
        Assert.True(tx.DeltaTxOn);
        Assert.Equal(true, dtx);
    }

    [Fact]
    public async Task RitRepliesFromRadio_UpdateStateAndRaiseEvents()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        int? offset = null; bool? rit = null, dtx = null;
        tx.RitOffsetChanged += (_, hz) => offset = hz;
        tx.RitChanged += (_, on) => rit = on;
        tx.DeltaTxChanged += (_, on) => dtx = on;

        // Radio replies: offset -50 Hz (50 00 01), RIT on (01), delta-TX on (01).
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0x94, 0x21, 0x00, 0x50, 0x00, 0x01, 0xFD });
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0x94, 0x21, 0x01, 0x01, 0xFD });
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0x94, 0x21, 0x02, 0x01, 0xFD });
        await Task.Delay(50);

        Assert.Equal(-50, tx.RitOffsetHz);
        Assert.Equal(-50, offset);
        Assert.True(tx.RitOn);
        Assert.Equal(true, rit);
        Assert.True(tx.DeltaTxOn);
        Assert.Equal(true, dtx);
    }

    [Fact]
    public async Task VfoCommands_SendCorrectCommand07Frames()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        await tx.SelectVfoAAsync();
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x07, 0x00, 0xFD }, transport.WrittenFrames.Last());
        await tx.SelectVfoBAsync();
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x07, 0x01, 0xFD }, transport.WrittenFrames.Last());
        await tx.EqualizeVfosAsync();
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x07, 0xA0, 0xFD }, transport.WrittenFrames.Last());
        await tx.SwapVfosAsync();
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x07, 0xB0, 0xFD }, transport.WrittenFrames.Last());
    }

    [Fact]
    public async Task TunerCommands_SendCorrect1C01Frames_AndGuardTx()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        await tx.SetTunerAsync(true);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x1C, 0x01, 0x01, 0xFD }, transport.WrittenFrames.Last());
        Assert.True(tx.TunerOn);
        await tx.SetTunerAsync(false);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x1C, 0x01, 0x00, 0xFD }, transport.WrittenFrames.Last());
        Assert.False(tx.TunerOn);

        var tuned = await tx.StartTuningAsync();
        Assert.True(tuned);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x1C, 0x01, 0x02, 0xFD }, transport.WrittenFrames.Last());
        Assert.True(tx.TunerOn);

        // Receive-Only blocks a tuning cycle (it emits RF) but never writes a frame.
        int before = transport.WrittenFrames.Count;
        tx.TransmitInhibited = true;
        Assert.False(await tx.StartTuningAsync());
        Assert.Equal(before, transport.WrittenFrames.Count);
    }

    [Theory]
    // code, txRev, rxRev -> expected 3-byte 1B 02 field (grounded on 705 CI-V p.22).
    [InlineData("023", false, false, 0x00, 0x00, 0x23)]
    [InlineData("754", true, false, 0x10, 0x07, 0x54)]
    [InlineData("131", false, true, 0x01, 0x01, 0x31)]
    [InlineData("662", true, true, 0x11, 0x06, 0x62)]
    public void EncodeDtcs_MatchesGroundedLayout(string code, bool tx, bool rx, byte b0, byte b1, byte b2)
    {
        Assert.Equal(new byte[] { b0, b1, b2 }, BcdCodec.EncodeDtcs(code, tx, rx));
        var (c, dtx, drx) = BcdCodec.DecodeDtcs(new byte[] { b0, b1, b2 });   // round-trip
        Assert.Equal(code, c);
        Assert.Equal(tx, dtx);
        Assert.Equal(rx, drx);
    }

    [Fact]
    public async Task SetDtcsCodeAsync_SendsCommand1B02()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC705);
        await tx.ConnectAsync();

        await tx.SetDtcsCodeAsync("754", txReverse: true, rxReverse: false);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x1B, 0x02, 0x10, 0x07, 0x54, 0xFD },
            transport.WrittenFrames.Last());
    }

    [Theory]
    [InlineData(1, 0xA1)]
    [InlineData(2, 0xA2)]
    [InlineData(7, 0xA7)]
    public async Task StartDeltaFScanAsync_SetsSpanThenStarts(int spanIndex, byte expectedSpanSub)
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        await tx.StartDeltaFScanAsync(spanIndex);
        var frames = transport.WrittenFrames;
        // Second-to-last = span (0E Ax); last = start ∂F scan (0E 03).
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x0E, expectedSpanSub, 0xFD }, frames[^2]);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x0E, 0x03, 0xFD }, frames[^1]);
    }

    [Theory]
    [InlineData(DuplexMode.Simplex, 0x10)]
    [InlineData(DuplexMode.Minus, 0x11)]
    [InlineData(DuplexMode.Plus, 0x12)]
    public async Task SetDuplexAsync_SendsCommand0FWithGroundedCode(DuplexMode mode, byte expectedSub)
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC705);
        await tx.ConnectAsync();

        await tx.SetDuplexAsync(mode);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x0F, expectedSub, 0xFD },
            transport.WrittenFrames.Last());
    }

    [Fact]
    public async Task BandStacking_ReadSends1A01_AndReplyParsesFreqAndMode()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        // Read request: 1A 01 <band=20m 0x05> <reg=3>.
        await tx.ReadBandStackingAsync(0x05, 0x03);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x1A, 0x01, 0x05, 0x03, 0xFD }, transport.WrittenFrames.Last());

        BandStackingRegister? got = null;
        tx.BandStackingReceived += (_, r) => got = r;

        // Reply: 1A 01 05 03 <14.074000 MHz freq, 5 BCD LE> <mode 01=USB> <filter 01>.
        // 14_074_000 Hz -> EncodeFrequency = 00 40 07 14 00.
        transport.SimulateIncoming(new byte[]
        {
            0xFE, 0xFE, 0xE0, 0x94, 0x1A, 0x01, 0x05, 0x03,
            0x00, 0x40, 0x07, 0x14, 0x00, 0x01, 0x01, 0xFD,
        });

        Assert.NotNull(got);
        Assert.Equal(0x05, got!.Value.Band);
        Assert.Equal(0x03, got.Value.Register);
        Assert.Equal(14_074_000, got.Value.FrequencyHz);
        Assert.Equal("USB", got.Value.Mode);
    }

    [Fact]
    public async Task RxRefinements_FilterShapeAndNotchWidth_Send16Frames()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        // Filter shape (16 56): SHARP=00, SOFT=01.
        await tx.SetFunctionAsync(CivCommands.FuncFilterShape, CivCommands.FilterShapeSoft);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x16, 0x56, 0x01, 0xFD }, transport.WrittenFrames.Last());

        // Manual notch width (16 57): WIDE=00, MID=01, NAR=02.
        await tx.SetFunctionAsync(CivCommands.FuncManualNotchWidth, CivCommands.NotchWidthNarrow);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x16, 0x57, 0x02, 0xFD }, transport.WrittenFrames.Last());

        tx.ReadbackHoldOff = TimeSpan.Zero; // reply straight after our own set (see StateSyncTests)
        // Read-back frame (16 57 reply) updates state via FunctionChanged.
        (byte Sub, int Value)? fired = null;
        tx.FunctionChanged += (_, e) => { if (e.Sub == CivCommands.FuncManualNotchWidth) fired = e; };
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0x94, 0x16, 0x57, 0x01, 0xFD });
        Assert.Equal((CivCommands.FuncManualNotchWidth, 1), fired);
    }

    [Fact]
    public async Task ScanCommands_SendCorrect0EFrames()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        await tx.StartScanAsync();
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x0E, 0x01, 0xFD }, transport.WrittenFrames.Last());
        await tx.StopScanAsync();
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x0E, 0x00, 0xFD }, transport.WrittenFrames.Last());
    }

    [Fact]
    public async Task TunerReply_1C01_UpdatesStateAndRaisesEvent()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        bool? raised = null;
        tx.TunerChanged += (_, on) => raised = on;

        // Radio reports tuner ON (1C 01 01).
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0x94, 0x1C, 0x01, 0x01, 0xFD });
        Assert.True(tx.TunerOn);
        Assert.Equal(true, raised);

        // Radio reports tuner OFF (1C 01 00).
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0x94, 0x1C, 0x01, 0x00, 0xFD });
        Assert.False(tx.TunerOn);
        Assert.Equal(false, raised);
    }

    [Fact]
    public async Task SetRepeaterToneFrequencyAsync_Sends1B00_WithCtcssBcd()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        await tx.SetRepeaterToneFrequencyAsync(88.5);
        // FE FE 94 E0 1B 00 00 08 85 FD  (88.5 Hz -> 00 08 85 per the IC-705 reference)
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x1B, 0x00, 0x00, 0x08, 0x85, 0xFD },
                     transport.WrittenFrames.Last());
    }

    [Fact]
    public async Task SetToneSquelchFrequencyAsync_Sends1B01_WithCtcssBcd()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        await tx.SetToneSquelchFrequencyAsync(100.0);
        // FE FE 94 E0 1B 01 00 10 00 FD  (100.0 Hz -> 00 10 00 per the IC-705 reference)
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x1B, 0x01, 0x00, 0x10, 0x00, 0xFD },
                     transport.WrittenFrames.Last());
    }
}
