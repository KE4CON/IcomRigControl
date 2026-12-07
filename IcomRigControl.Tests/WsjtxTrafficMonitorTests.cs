using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

[Collection("SerialIo")]
public class WsjtxTrafficMonitorTests
{
    private static byte[] StatusPacket(ulong dialHz, string mode, bool decoding)
    {
        var p = new List<byte>();
        void U32(uint v) { var s = new byte[4]; BinaryPrimitives.WriteUInt32BigEndian(s, v); p.AddRange(s); }
        void U64(ulong v) { var s = new byte[8]; BinaryPrimitives.WriteUInt64BigEndian(s, v); p.AddRange(s); }
        void B(bool v) => p.Add((byte)(v ? 1 : 0));
        void S(string v) { var b = Encoding.UTF8.GetBytes(v); U32((uint)b.Length); p.AddRange(b); }
        U32(WsjtxProtocol.Magic); U32(3); U32((uint)WsjtxProtocol.MessageType.Status); S("WSJT-X");
        U64(dialHz); S(mode); S(""); S(""); S(mode);
        B(false); B(false); B(decoding);
        U32(1500); U32(1500); S("W9XYZ"); S("EN37"); S("");
        return p.ToArray();
    }

    private static byte[] DecodePacket(string message, uint audioOffsetHz, int snr)
    {
        var p = new List<byte>();
        void U32(uint v) { var s = new byte[4]; BinaryPrimitives.WriteUInt32BigEndian(s, v); p.AddRange(s); }
        void I32(int v) { var s = new byte[4]; BinaryPrimitives.WriteInt32BigEndian(s, v); p.AddRange(s); }
        void Dbl(double v) { var s = new byte[8]; BinaryPrimitives.WriteDoubleBigEndian(s, v); p.AddRange(s); }
        void B(bool v) => p.Add((byte)(v ? 1 : 0));
        void S(string v) { var b = Encoding.UTF8.GetBytes(v); U32((uint)b.Length); p.AddRange(b); }
        U32(WsjtxProtocol.Magic); U32(3); U32((uint)WsjtxProtocol.MessageType.Decode); S("WSJT-X");
        B(true); U32(45_296_000); I32(snr); Dbl(0.2); U32(audioOffsetHz); S("~"); S(message); B(false); B(false);
        return p.ToArray();
    }

    private static int GetFreeUdpPort()
    {
        using var socket = new UdpClient(0);
        return ((IPEndPoint)socket.Client.LocalEndPoint!).Port;
    }

    [Fact]
    public async Task Decode_AfterStatus_IsEnrichedWithAbsoluteFrequencyAndCq()
    {
        int port = GetFreeUdpPort();
        using var monitor = new WsjtxTrafficMonitor(port);
        TrafficDecode? got = null;
        monitor.DecodeReceived += (_, d) => got = d;
        monitor.Start();
        Assert.True(monitor.IsRunning);
        await Task.Delay(100); // let it bind

        using var sender = new UdpClient();
        var ep = new IPEndPoint(IPAddress.Loopback, port);
        var status = StatusPacket(14_074_000, "FT8", decoding: true);
        await sender.SendAsync(status, status.Length, ep);
        await Task.Delay(100);
        var decode = DecodePacket("CQ K1ABC FN42", audioOffsetHz: 1500, snr: -11);
        await sender.SendAsync(decode, decode.Length, ep);

        // poll up to ~5s for the decode to arrive
        for (int i = 0; i < 100 && got is null; i++) await Task.Delay(50);
        monitor.Stop();

        Assert.NotNull(got);
        var d = got!.Value;
        Assert.True(d.IsCq);
        Assert.Equal("K1ABC", d.Call);
        Assert.Equal("FN42", d.Grid);
        Assert.Equal(-11, d.Snr);
        Assert.Equal(1500u, d.AudioOffsetHz);
        Assert.Equal(14_075_500d, d.FrequencyHz); // dial 14.074 MHz + 1500 Hz audio
        Assert.Equal("FT8", d.Mode);
        Assert.Equal("United States", d.Entity); // K1ABC -> USA via DxccResolver
    }

    [Fact]
    public async Task GarbageDatagram_DoesNotStopTheMonitor()
    {
        int port = GetFreeUdpPort();
        using var monitor = new WsjtxTrafficMonitor(port);
        monitor.Start();
        await Task.Delay(100);

        using var sender = new UdpClient();
        var ep = new IPEndPoint(IPAddress.Loopback, port);
        var junk = Encoding.UTF8.GetBytes("not a wsjt-x packet");
        await sender.SendAsync(junk, junk.Length, ep);
        await Task.Delay(200);

        Assert.True(monitor.IsRunning);
        monitor.Stop();
        Assert.False(monitor.IsRunning);
    }
}
