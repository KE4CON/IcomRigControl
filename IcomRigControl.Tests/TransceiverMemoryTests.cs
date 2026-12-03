using System.Linq;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using Xunit;

namespace IcomRigControl.Tests;

public class TransceiverMemoryTests
{
    [Fact]
    public async Task ReadMemoryChannelAsync_SelectsChannelThenReadsFreqAndMode()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        // Kick off the read (don't await yet, we need to inject responses first)
        var readTask = tx.ReadMemoryChannelAsync(5);

        // Give the select-channel command time to be "sent"
        await Task.Delay(100);

        // Simulate the radio replying to the frequency read: 7.200.000 Hz
        transport.SimulateIncoming(new byte[]
            { 0xFE, 0xFE, 0xE0, 0x94, 0x03, 0x00, 0x00, 0x20, 0x07, 0x00, 0xFD });

        // Simulate the radio replying to the mode read: USB
        transport.SimulateIncoming(new byte[]
            { 0xFE, 0xFE, 0xE0, 0x94, 0x04, 0x01, 0x01, 0xFD });

        var result = await readTask;

        Assert.NotNull(result);
        Assert.Equal(5, result!.ChannelNumber);
        Assert.Equal(7_200_000, result.FrequencyHz);
        Assert.Equal("USB", result.Mode);
    }

    [Fact]
    public async Task ReadMemoryChannelAsync_NoResponse_ReturnsNull()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        // No simulated response at all — channel is "empty"
        var result = await tx.ReadMemoryChannelAsync(50);

        Assert.Null(result);
    }

    [Fact]
    public async Task WriteMemoryChannelAsync_SendsSelectFrequencyAndMode()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        var channel = new MemoryChannel(10, 14_074_000, "USB", "FT8 20m");
        await tx.WriteMemoryChannelAsync(channel);

        // Should have sent: select channel, set frequency, set mode = 3 frames minimum
        Assert.True(transport.WrittenFrames.Count >= 3);

        // First frame should be the channel select (command 08h)
        Assert.Equal(CivCommands.SelectMemory, transport.WrittenFrames[0][4]);
    }

    [Fact]
    public async Task WriteMemoryChannelAsync_RepeaterWithToneAndSplit_SendsToneAndSplitFrames()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC705);
        await tx.ConnectAsync();

        // 2m repeater: RX 147.150, TX 147.750 (+600 kHz), transmit PL 156.7 Hz, no RX tone
        var channel = new MemoryChannel(2, 147_150_000, "FM", "TAC 2",
            TxFrequencyHz: 147_750_000, RxToneHz: null, TxToneHz: 156.7);
        await tx.WriteMemoryChannelAsync(channel);

        var frames = transport.WrittenFrames;

        // Repeater tone frequency (1B 00) carrying 156.7 Hz -> 00 15 67
        var toneFreq = frames.First(f => f[4] == CivCommands.ToneFrequency && f[5] == CivCommands.ToneRepeater);
        Assert.Equal(new byte[] { 0x00, 0x15, 0x67 }, new[] { toneFreq[6], toneFreq[7], toneFreq[8] });

        // Repeater tone function ON (16 42 01)
        Assert.Contains(frames, f => f[4] == CivCommands.SetReadFunction
            && f[5] == CivCommands.FuncRepeaterTone && f[6] == CivCommands.FuncOn);

        // Split ON (0F 01) plus the unselected-VFO transmit frequency (25 01 -> 147.750)
        Assert.Contains(frames, f => f[4] == CivCommands.SplitControl && f[5] == CivCommands.SplitOn);
        var txFreq = frames.First(f => f[4] == CivCommands.UnselVfoFreq && f[5] == CivCommands.VfoUnselected);
        Assert.Equal(147_750_000,
            BcdCodec.DecodeFrequency(new[] { txFreq[6], txFreq[7], txFreq[8], txFreq[9], txFreq[10] }));

        // No tone-squelch function frame, because there was no RX tone
        Assert.DoesNotContain(frames, f => f[4] == CivCommands.SetReadFunction
            && f[5] == CivCommands.FuncToneSquelch);
    }

    [Fact]
    public async Task WriteMemoryChannelAsync_SimplexNoTone_SendsNoToneOrSplitFrames()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC705);
        await tx.ConnectAsync();

        var channel = new MemoryChannel(1, 146_520_000, "FM", "CMD 1"); // simplex, no tone/split
        await tx.WriteMemoryChannelAsync(channel);

        var frames = transport.WrittenFrames;
        Assert.DoesNotContain(frames, f => f[4] == CivCommands.ToneFrequency);
        Assert.DoesNotContain(frames, f => f[4] == CivCommands.SplitControl);
        Assert.DoesNotContain(frames, f => f[4] == CivCommands.SetReadFunction
            && (f[5] == CivCommands.FuncRepeaterTone || f[5] == CivCommands.FuncToneSquelch));
    }

    [Fact]
    public void MemoryChannel_Empty_CreatesPlaceholderWithChannelNumber()
    {
        var empty = MemoryChannel.Empty(7);

        Assert.Equal(7, empty.ChannelNumber);
        Assert.Equal(0, empty.FrequencyHz);
        Assert.Equal(string.Empty, empty.Name);
    }
}