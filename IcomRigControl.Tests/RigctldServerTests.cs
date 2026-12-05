using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

[Collection("SerialIo")]
public class RigctldServerTests
{
    private static int FreePort()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        int p = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return p;
    }

    private sealed class Session : IAsyncDisposable
    {
        private readonly TcpClient _client;
        private readonly StreamReader _reader;
        private readonly StreamWriter _writer;

        private Session(TcpClient client, StreamReader reader, StreamWriter writer)
        {
            _client = client; _reader = reader; _writer = writer;
        }

        public static async Task<Session> ConnectAsync(int port, CancellationToken ct)
        {
            var client = new TcpClient();
            await client.ConnectAsync(IPAddress.Loopback, port, ct);
            var stream = client.GetStream();
            var reader = new StreamReader(stream, Encoding.ASCII);
            var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
            return new Session(client, reader, writer);
        }

        public Task SendAsync(string line) => _writer.WriteLineAsync(line);

        public async Task<string> ReadLineAsync(CancellationToken ct)
            => (await _reader.ReadLineAsync(ct)) ?? throw new EndOfStreamException("server closed the connection");

        public ValueTask DisposeAsync()
        {
            _reader.Dispose();
            _client.Dispose();
            return ValueTask.CompletedTask;
        }
    }

    [Fact]
    public async Task HandlesTheWsjtxStyleHandshakeAndCommands()
    {
        var rig = new Transceiver(new FakeCivTransport(), RadioModel.IC7300);
        int port = FreePort();
        await using var server = new RigctldServer(rig, RadioModel.IC7300, port);
        server.Start();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await using var s = await Session.ConnectAsync(port, cts.Token);

        // chk_vfo — a client opens by asking whether the backend is in vfo mode.
        await s.SendAsync("\\chk_vfo");
        Assert.Equal("0", await s.ReadLineAsync(cts.Token));

        // dump_state — first line is the protocol version; then capability lines.
        await s.SendAsync("\\dump_state");
        Assert.Equal("1", await s.ReadLineAsync(cts.Token));
        // Drain until the six has_* masks end the block (last line is "0x0").
        int masks = 0;
        var drainDeadline = DateTime.UtcNow.AddSeconds(5);
        while (masks < 6 && DateTime.UtcNow < drainDeadline)
        {
            string l = await s.ReadLineAsync(cts.Token);
            masks = l == "0x0" ? masks + 1 : 0;
        }
        Assert.Equal(6, masks);

        // set_freq / get_freq.
        await s.SendAsync("F 14074000");
        Assert.Equal("RPRT 0", await s.ReadLineAsync(cts.Token));
        Assert.Equal(14_074_000, rig.FrequencyHz);
        await s.SendAsync("f");
        Assert.Equal("14074000", await s.ReadLineAsync(cts.Token));

        // set_mode (mode + passband) / get_mode.
        await s.SendAsync("M USB 2400");
        Assert.Equal("RPRT 0", await s.ReadLineAsync(cts.Token));
        Assert.Equal("USB", rig.Mode);
        await s.SendAsync("m");
        Assert.Equal("USB", await s.ReadLineAsync(cts.Token));
        Assert.Equal("2400", await s.ReadLineAsync(cts.Token)); // default SSB passband

        // set_ptt on then off.
        await s.SendAsync("T 1");
        Assert.Equal("RPRT 0", await s.ReadLineAsync(cts.Token));
        Assert.True(rig.PttActive);
        await s.SendAsync("t");
        Assert.Equal("1", await s.ReadLineAsync(cts.Token));
        await s.SendAsync("T 0");
        Assert.Equal("RPRT 0", await s.ReadLineAsync(cts.Token));
        Assert.False(rig.PttActive);

        // quit closes the connection.
        await s.SendAsync("q");
    }

    [Fact]
    public async Task TransmitInhibited_BlocksKeyingAndReportsNotAvailable()
    {
        var rig = new Transceiver(new FakeCivTransport(), RadioModel.IC7300) { TransmitInhibited = true };
        int port = FreePort();
        await using var server = new RigctldServer(rig, RadioModel.IC7300, port);
        server.Start();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await using var s = await Session.ConnectAsync(port, cts.Token);

        await s.SendAsync("T 1");
        Assert.Equal($"RPRT {RigctldProtocol.RprtEnavail}", await s.ReadLineAsync(cts.Token));
        Assert.False(rig.PttActive); // never keyed
    }

    [Fact]
    public async Task BindsLocalhostByDefault()
    {
        var rig = new Transceiver(new FakeCivTransport(), RadioModel.IC7300);
        int port = FreePort();
        await using var server = new RigctldServer(rig, RadioModel.IC7300, port);
        server.Start();
        Assert.True(server.IsRunning);
        Assert.False(server.AllowLan);
        // A loopback client connects fine.
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await using var s = await Session.ConnectAsync(port, cts.Token);
        await s.SendAsync("\\get_info");
        Assert.Equal("IcomRigControl", await s.ReadLineAsync(cts.Token));
    }
}
