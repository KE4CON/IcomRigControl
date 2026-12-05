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
}
