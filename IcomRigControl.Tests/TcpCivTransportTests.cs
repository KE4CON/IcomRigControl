using System.Net;
using System.Net.Sockets;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using Xunit;

namespace IcomRigControl.Tests;

[Collection("SerialIo")]
public class TcpCivTransportTests
{
    [Fact]
    public async Task OpenAsync_CorrectToken_ConnectsSuccessfully()
    {
        var radioTransport = new FakeCivTransport();
        int freePort = GetFreePort();
        var server = new CivTcpServer(radioTransport, "correct-token", freePort);
        server.Start();
        await Task.Delay(100);

        var transport = new TcpCivTransport("127.0.0.1", freePort, "correct-token");
        await transport.OpenAsync();

        Assert.True(transport.IsOpen);

        await transport.CloseAsync();
        server.Stop();
    }

    [Fact]
    public async Task OpenAsync_WrongToken_ThrowsAndDoesNotOpen()
    {
        var radioTransport = new FakeCivTransport();
        int freePort = GetFreePort();
        var server = new CivTcpServer(radioTransport, "correct-token", freePort);
        server.Start();
        await Task.Delay(100);

        var transport = new TcpCivTransport("127.0.0.1", freePort, "wrong-token");

        await Assert.ThrowsAsync<InvalidOperationException>(() => transport.OpenAsync());
        Assert.False(transport.IsOpen);

        server.Stop();
    }

    [Fact]
    public async Task WriteAsync_SendsBytesToServer_WhichForwardsToRadio()
    {
        var radioTransport = new FakeCivTransport();
        int freePort = GetFreePort();
        var server = new CivTcpServer(radioTransport, "correct-token", freePort);
        server.Start();
        await Task.Delay(100);

        var transport = new TcpCivTransport("127.0.0.1", freePort, "correct-token");
        await transport.OpenAsync();

        byte[] civFrame = { 0xFE, 0xFE, 0xE0, 0x94, 0x03, 0xFD };
        await transport.WriteAsync(civFrame);

        // Poll briefly rather than a single fixed delay, since this relays
        // through CivTcpServer's background accept/relay loop -- more
        // resilient to timing variance under system load than one fixed wait.
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (DateTime.UtcNow < deadline && !radioTransport.WrittenFrames.Any(f => f.SequenceEqual(civFrame)))
        {
            await Task.Delay(50);
        }

        Assert.Contains(radioTransport.WrittenFrames, f => f.SequenceEqual(civFrame));

        await transport.CloseAsync();
        server.Stop();
    }

    [Fact]
    public async Task RadioDataReceived_IsRelayedToClientAsDataReceivedEvent()
    {
        var radioTransport = new FakeCivTransport();
        int freePort = GetFreePort();
        var server = new CivTcpServer(radioTransport, "correct-token", freePort);
        server.Start();
        await Task.Delay(100);

        var transport = new TcpCivTransport("127.0.0.1", freePort, "correct-token");
        await transport.OpenAsync();

        byte[]? received = null;
        var tcs = new TaskCompletionSource();
        transport.DataReceived += (_, data) =>
        {
            received = data;
            tcs.TrySetResult();
        };

        byte[] simulatedRadioReply = { 0xFE, 0xFE, 0xE0, 0x94, 0x00, 0x14, 0x07, 0x40, 0x00, 0xFD };
        radioTransport.SimulateIncoming(simulatedRadioReply);

        // This relays across two background tasks and a real TCP round-trip
        // (radio transport -> CivTcpServer -> network -> TcpCivTransport's
        // read loop), so give it a generous timeout under system load rather
        // than a tight one -- a slow CI/test-runner moment here reflects
        // system contention, not a real bug in the relay logic itself. 10s
        // proved too tight on a loaded CI runner (it timed out while the whole
        // suite built and ran in parallel), so this uses 30s: a genuine relay
        // hang still fails (just later) with the clear message below, while
        // transient CI contention is absorbed.
        var completed = await Task.WhenAny(tcs.Task, Task.Delay(TimeSpan.FromSeconds(30)));
        Assert.True(completed == tcs.Task, "Timed out waiting for DataReceived to fire — the relay chain (radio transport -> CivTcpServer -> network -> TcpCivTransport) did not complete within 30 seconds.");

        Assert.NotNull(received);
        Assert.Equal(simulatedRadioReply, received);

        await transport.CloseAsync();
        server.Stop();
    }

    [Fact]
    public async Task WriteAsync_ManyConcurrentWrites_DoNotThrow()
    {
        var radioTransport = new FakeCivTransport();
        int freePort = GetFreePort();
        var server = new CivTcpServer(radioTransport, "correct-token", freePort);
        server.Start();
        await Task.Delay(100);

        var transport = new TcpCivTransport("127.0.0.1", freePort, "correct-token");
        await transport.OpenAsync();

        // Fire many writes concurrently, as the poll loop, scope loop, and UI
        // commands do in the running app. A NetworkStream forbids overlapping
        // writes; before the per-transport write gate these threw
        // InvalidOperationException. The gate must serialize them so every
        // write completes cleanly.
        const int writeCount = 100;
        var tasks = Enumerable.Range(0, writeCount).Select(i => Task.Run(async () =>
        {
            byte[] frame = { 0xFE, 0xFE, 0xE0, 0x94, (byte)(i & 0xFF), 0xFD };
            await transport.WriteAsync(frame);
        })).ToArray();

        var ex = await Record.ExceptionAsync(() => Task.WhenAll(tasks));
        Assert.Null(ex);

        await transport.CloseAsync();
        server.Stop();
    }

    [Fact]
    public async Task CloseAsync_SetsIsOpenFalse()
    {
        var radioTransport = new FakeCivTransport();
        int freePort = GetFreePort();
        var server = new CivTcpServer(radioTransport, "correct-token", freePort);
        server.Start();
        await Task.Delay(100);

        var transport = new TcpCivTransport("127.0.0.1", freePort, "correct-token");
        await transport.OpenAsync();
        await transport.CloseAsync();

        Assert.False(transport.IsOpen);

        server.Stop();
    }

    private static int GetFreePort()
    {
        using var socket = new TcpListener(IPAddress.Loopback, 0);
        socket.Start();
        int port = ((IPEndPoint)socket.LocalEndpoint).Port;
        socket.Stop();
        return port;
    }
}