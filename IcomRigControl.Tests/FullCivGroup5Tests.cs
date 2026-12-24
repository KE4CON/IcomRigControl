using System;
using System.Linq;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using Xunit;

namespace IcomRigControl.Tests;

/// Group 5 of "control every radio feature Icom documents": TX band edges (1E). Layout from the
/// "Band edge frequency settings" diagrams in the IC-705 reference (p.16) and IC-7300MK2 reference (p.16).
public class FullCivGroup5CodecTests
{
    private static byte[] F(byte addr, params byte[] body) =>
        new byte[] { 0xFE, 0xFE, addr, 0xE0 }.Concat(body).Append((byte)0xFD).ToArray();

    [Fact]
    public void Reads_AreTheReferenceFrames()
    {
        var b = new CivFrameBuilder(0x94);
        Assert.Equal(F(0x94, 0x1E, 0x00), b.ReadBandEdgeCount());
        Assert.Equal(F(0x94, 0x1E, 0x01, 0x12), b.ReadBandEdge(12));
        Assert.Equal(F(0x94, 0x1E, 0x02), b.ReadUserBandEdgeCount());
        Assert.Equal(F(0x94, 0x1E, 0x03, 0x30), b.ReadUserBandEdge(30));
    }

    [Fact]
    public void SetUserEdge_IsNumberLowerSeparatorHigher()
    {
        // edge 01, 14.000000 MHz – 14.350000 MHz
        Assert.Equal(F(0xB6, 0x1E, 0x03, 0x01,
                0x00, 0x00, 0x00, 0x14, 0x00, 0x2D, 0x00, 0x00, 0x35, 0x14, 0x00),
            new CivFrameBuilder(0xB6).SetUserBandEdge(1, 14_000_000, 14_350_000));
    }

    [Fact]
    public void Parse_ReadsTheTwelveFields_On705Uhf()
    {
        // edge 05, 430.000000 – 449.999999 MHz (the 705's 100 MHz digit goes to 4)
        byte[] data = { 0x05, 0x00, 0x00, 0x00, 0x30, 0x04, 0x2D, 0x99, 0x99, 0x99, 0x49, 0x04 };
        Assert.True(CivFrameBuilder.TryParseBandEdge(data, out var n, out var lo, out var hi));
        Assert.Equal((5, 430_000_000L, 449_999_999L), (n, lo, hi));
    }

    [Fact]
    public void Parse_RefusesAMissingSeparator()
    {
        byte[] data = { 0x05, 0x00, 0x00, 0x00, 0x30, 0x04, 0x00, 0x99, 0x99, 0x99, 0x49, 0x04 };
        Assert.False(CivFrameBuilder.TryParseBandEdge(data, out _, out _, out _));
    }
}

[Collection("SerialIo")]
public class FullCivGroup5TransceiverTests
{
    private static byte[] Reply(params byte[] body) =>
        new byte[] { 0xFE, 0xFE, 0xE0, 0x94 }.Concat(body).Append((byte)0xFD).ToArray();

    private static async Task WaitFor(Func<bool> done)
    {
        for (int i = 0; i < 200 && !done(); i++) await Task.Delay(20);
    }

    [Fact]
    public async Task Read_AsksCountsThenEveryEdge()
    {
        var t = new FakeCivTransport();
        var r = new Transceiver(t, RadioModel.IC7300);
        await r.ConnectAsync();
        var reading = r.ReadBandEdgesAsync();
        await WaitFor(() => t.WrittenFrames.Count(f => f.Length > 5 && f[4] == 0x1E) >= 2);
        t.SimulateIncoming(Reply(0x1E, 0x00, 0x02));
        t.SimulateIncoming(Reply(0x1E, 0x02, 0x01));
        await reading;
        var asked = t.WrittenFrames.Where(f => f.Length > 6 && f[4] == 0x1E).Select(f => (f[5], f.Length > 7 ? f[6] : (byte)0)).ToList();
        Assert.Contains(((byte)0x01, (byte)0x01), asked);
        Assert.Contains(((byte)0x01, (byte)0x02), asked);
        Assert.Contains(((byte)0x03, (byte)0x01), asked);
        Assert.Equal(2, r.BandEdgeCount);
        Assert.Equal(1, r.UserBandEdgeCount);
    }

    [Fact]
    public async Task EdgeReply_IsStored()
    {
        var t = new FakeCivTransport();
        var r = new Transceiver(t, RadioModel.IC7300);
        await r.ConnectAsync();
        t.SimulateIncoming(Reply(0x1E, 0x03, 0x01, 0x00, 0x00, 0x00, 0x14, 0x00, 0x2D, 0x00, 0x00, 0x35, 0x14, 0x00));
        await WaitFor(() => r.UserBandEdges.ContainsKey(1));
        Assert.Equal((14_000_000L, 14_350_000L), r.UserBandEdges[1]);
    }

    [Fact]
    public async Task SetUserEdge_RefusesBeforeRead_AndBadRanges()
    {
        var t = new FakeCivTransport();
        var r = new Transceiver(t, RadioModel.IC705);
        await r.ConnectAsync();
        int before = t.WrittenFrames.Count;
        Assert.False(await r.SetUserBandEdgeAsync(1, 14_000_000, 14_350_000)); // count not read yet
        t.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0xA4, 0x1E, 0x02, 0x30, 0xFD });
        await WaitFor(() => r.UserBandEdgeCount == 30);
        Assert.False(await r.SetUserBandEdgeAsync(1, 14_350_000, 14_000_000)); // lower above higher
        Assert.False(await r.SetUserBandEdgeAsync(31, 14_000_000, 14_350_000)); // no such edge
        Assert.Equal(before, t.WrittenFrames.Count);
        Assert.True(await r.SetUserBandEdgeAsync(2, 7_000_000, 7_300_000));
        Assert.Equal(0x03, t.WrittenFrames[^1][5]); // read back
    }
}
