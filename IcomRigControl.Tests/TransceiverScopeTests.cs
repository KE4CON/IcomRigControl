using System;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using Xunit;

namespace IcomRigControl.Tests;

public class TransceiverScopeTests
{
    [Fact]
    public async Task StartScopeAsync_SendsOnAndWaveformOutputCommands()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        await tx.StartScopeAsync(TimeSpan.FromMilliseconds(100));

        Assert.True(tx.IsScopeRunning);
        Assert.True(transport.WrittenFrames.Count >= 2);

        tx.StopScope();
    }

    [Fact]
    public async Task IncomingWaveformFrame_UpdatesLastWaveformAndFiresEvent()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);

        int[]? received = null;
        tx.WaveformUpdated += (_, waveform) => received = waveform;

        // Simulate a small waveform response: FE FE E0 94 27 00 [3 data bytes] FD
        var incoming = new byte[] { 0xFE, 0xFE, 0xE0, 0x94, 0x27, 0x00, 0x10, 0x20, 0x30, 0xFD };
        transport.SimulateIncoming(incoming);

        Assert.NotNull(received);
        Assert.Equal(3, received!.Length);
        Assert.Equal(0x10, received[0]);
        Assert.Equal(0x20, received[1]);
        Assert.Equal(0x30, received[2]);
        Assert.Equal(received, tx.LastWaveform);
    }

    [Fact]
    public async Task StopScope_SetsIsScopeRunningFalse()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        await tx.StartScopeAsync(TimeSpan.FromMilliseconds(100));
        tx.StopScope();

        Assert.False(tx.IsScopeRunning);
    }

    [Fact]
    public void IncomingSpanFrame_UpdatesCurrentSpanToFullWidthAndFiresEvent()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);

        long? raised = null;
        tx.SpanChanged += (_, full) => raised = full;

        // Radio reports ±100 kHz half-span as the 6-byte field 00 00 00 10 00 00:
        // FE FE E0 94 27 15 00 00 00 10 00 00 FD. The app stores the full display
        // width, twice that = 200 kHz (differs from the 50 kHz default, so it fires).
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0x94, 0x27, 0x15, 0x00, 0x00, 0x00, 0x10, 0x00, 0x00, 0xFD });

        Assert.Equal(200_000, tx.CurrentSpanHz);
        Assert.Equal(200_000, raised);

        // Changing to ±25 kHz (00 00 50 02 00 00 -> 50 kHz full) fires again.
        raised = null;
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0x94, 0x27, 0x15, 0x00, 0x00, 0x50, 0x02, 0x00, 0x00, 0xFD });
        Assert.Equal(50_000, tx.CurrentSpanHz);
        Assert.Equal(50_000, raised);

        // An unchanged repeat does NOT fire again.
        raised = null;
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0x94, 0x27, 0x15, 0x00, 0x00, 0x50, 0x02, 0x00, 0x00, 0xFD });
        Assert.Null(raised);
        Assert.Equal(50_000, tx.CurrentSpanHz);
    }

    [Fact]
    public async Task StartScopeAsync_SendsHalfSpanForTheRequestedFullWidth()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        // Default full width 50 kHz -> radio ±25 kHz half-span -> 27 15 00 00 50 02 00 00.
        await tx.StartScopeAsync(TimeSpan.FromMilliseconds(100));
        tx.StopScope();

        var expected = new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x27, 0x15, 0x00, 0x00, 0x50, 0x02, 0x00, 0x00, 0xFD };
        Assert.Contains(transport.WrittenFrames, f => f.AsSpan().SequenceEqual(expected));
        Assert.Equal(50_000, tx.CurrentSpanHz);
    }
}