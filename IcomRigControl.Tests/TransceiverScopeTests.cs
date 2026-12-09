using System;
using System.Collections.Generic;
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

    private static byte[] CenterWaveformFrame(long centerHz, long halfSpanHz, params byte[] points)
    {
        var b = new List<byte> { 0xFE, 0xFE, 0xE0, 0x94, 0x27, 0x00, 0x00, 0x01, 0x01, 0x00 };
        b.AddRange(BcdCodec.EncodeFrequency(centerHz));
        b.AddRange(BcdCodec.EncodeFrequency(halfSpanHz));
        b.Add(0x00);
        b.AddRange(points);
        b.Add(0xFD);
        return b.ToArray();
    }

    [Fact]
    public void CenterWaveformHeader_SetsGeometryAndPointsAndFiresGeometryEvent()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);

        bool geometryFired = false;
        tx.ScopeGeometryChanged += (_, _) => geometryFired = true;

        transport.SimulateIncoming(CenterWaveformFrame(14_074_000, 25_000, 0x11, 0x22, 0x33));

        Assert.Equal(ScopeDisplayMode.Center, tx.ScopeMode);
        Assert.Equal(14_074_000, tx.ScopeCenterHz);
        Assert.Equal(50_000, tx.CurrentSpanHz);
        Assert.Equal(new[] { 0x11, 0x22, 0x33 }, tx.LastWaveform);
        Assert.True(geometryFired);
    }

    [Fact]
    public void FixedWaveformHeader_SetsFixedModeAndEdgesAndFiresModeEvent()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);

        ScopeDisplayMode? raisedMode = null;
        tx.ScopeModeChanged += (_, m) => raisedMode = m;

        var b = new List<byte> { 0xFE, 0xFE, 0xE0, 0x94, 0x27, 0x00, 0x00, 0x01, 0x01, 0x01 };
        b.AddRange(BcdCodec.EncodeFrequency(14_000_000));
        b.AddRange(BcdCodec.EncodeFrequency(14_100_000));
        b.Add(0x00);
        b.Add(0xFD);
        transport.SimulateIncoming(b.ToArray());

        Assert.Equal(ScopeDisplayMode.Fixed, tx.ScopeMode);
        Assert.Equal(14_000_000, tx.ScopeLowerEdgeHz);
        Assert.Equal(14_100_000, tx.ScopeHigherEdgeHz);
        Assert.Equal(100_000, tx.CurrentSpanHz);
        Assert.Equal(ScopeDisplayMode.Fixed, raisedMode);
    }

    [Fact]
    public void ModeReadBack_2714_UpdatesScopeModeAndFiresEvent()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);

        ScopeDisplayMode? raised = null;
        tx.ScopeModeChanged += (_, m) => raised = m;

        // 27 14 00 01 = FIX mode.
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0x94, 0x27, 0x14, 0x00, 0x01, 0xFD });

        Assert.Equal(ScopeDisplayMode.Fixed, tx.ScopeMode);
        Assert.Equal(ScopeDisplayMode.Fixed, raised);
    }

    [Fact]
    public void RefLevelReadBack_2719_UpdatesRefLevelAndFiresEvent()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);

        double? raised = null;
        tx.ScopeRefLevelChanged += (_, db) => raised = db;

        // 27 19 00 12 50 00 = +12.5 dB.
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0x94, 0x27, 0x19, 0x00, 0x12, 0x50, 0x00, 0xFD });

        Assert.Equal(12.5, tx.ScopeRefLevelDb, precision: 1);
        Assert.Equal(12.5, raised!.Value, precision: 1);
    }

    [Fact]
    public void FixedMode_SpanReadBackIsIgnored_EdgeWidthStands()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);

        // Enter Fixed mode via a 27 00 header with edges 14.000–14.100 MHz (100 kHz wide).
        var header = new List<byte> { 0xFE, 0xFE, 0xE0, 0x94, 0x27, 0x00, 0x00, 0x01, 0x01, 0x01 };
        header.AddRange(BcdCodec.EncodeFrequency(14_000_000));
        header.AddRange(BcdCodec.EncodeFrequency(14_100_000));
        header.Add(0x00);
        header.Add(0xFD);
        transport.SimulateIncoming(header.ToArray());

        Assert.True(tx.IsScopeFixedMode);
        Assert.Equal(100_000, tx.CurrentSpanHz);

        // A 27 15 span read-back (±25 kHz -> 50 kHz) now arrives. In Fixed mode it is the
        // stale Center-mode setting and MUST NOT overwrite the 100 kHz edge-to-edge width.
        bool spanFired = false;
        tx.SpanChanged += (_, _) => spanFired = true;
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0x94, 0x27, 0x15, 0x00, 0x00, 0x50, 0x02, 0x00, 0x00, 0xFD });

        Assert.Equal(100_000, tx.CurrentSpanHz);   // unchanged
        Assert.False(spanFired);                   // no bogus relabel
    }

    [Fact]
    public void CenterMode_SpanReadBackStillUpdates_AfterTheGuard()
    {
        // The Fixed-mode guard must not break the ordinary Center-mode span read-back.
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        transport.SimulateIncoming(CenterWaveformFrame(14_074_000, 25_000, 0x10));
        Assert.False(tx.IsScopeFixedMode);

        long? raised = null;
        tx.SpanChanged += (_, full) => raised = full;
        // ±100 kHz -> 200 kHz full, differs from the header's 50 kHz, so it updates + fires.
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0x94, 0x27, 0x15, 0x00, 0x00, 0x00, 0x10, 0x00, 0x00, 0xFD });

        Assert.Equal(200_000, tx.CurrentSpanHz);
        Assert.Equal(200_000, raised);
    }

    [Fact]
    public void FixedModeEdges_MapStraightToTheAxisEdges()
    {
        // The axis uses ScopeCenterHz + CurrentSpanHz. In Fixed mode the normalised
        // centre sits midway between the edges, so pixel 0 must land on the lower edge
        // and the last pixel on the higher edge — the whole point of the Fixed axis.
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);

        var header = new List<byte> { 0xFE, 0xFE, 0xE0, 0x94, 0x27, 0x00, 0x00, 0x01, 0x01, 0x01 };
        header.AddRange(BcdCodec.EncodeFrequency(14_000_000));
        header.AddRange(BcdCodec.EncodeFrequency(14_100_000));
        header.Add(0x00);
        header.Add(0xFD);
        transport.SimulateIncoming(header.ToArray());

        const int n = 475;
        long low = WaterfallFrequencyMapper.PixelToFrequency(0, n, tx.ScopeCenterHz, tx.CurrentSpanHz);
        long high = WaterfallFrequencyMapper.PixelToFrequency(n - 1, n, tx.ScopeCenterHz, tx.CurrentSpanHz);

        Assert.Equal(14_000_000, low);
        Assert.Equal(14_100_000, high);
    }

    [Fact]
    public async Task SetScopeModeAsync_SendsTwoByteModeFrame()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        await tx.SetScopeModeAsync(ScopeDisplayMode.Fixed);

        var expected = new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x27, 0x14, 0x00, 0x01, 0xFD };
        Assert.Contains(transport.WrittenFrames, f => f.AsSpan().SequenceEqual(expected));
        Assert.Equal(ScopeDisplayMode.Fixed, tx.ScopeMode);
    }
}