using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Pure, network-free tests for the Pat status parser (grounded on Pat v1.1.0's
/// api/types/types.go Status shape).
/// </summary>
public class WinlinkStatusParseTests
{
    [Fact]
    public void ParseStatus_ReadsGroundedFields()
    {
        string json = """
        {
          "active_listeners": ["telnet", "pactor"],
          "connected": true,
          "dialing": false,
          "remote_addr": "N0CALL",
          "http_clients": ["127.0.0.1:51514"],
          "config_hash": "abc123"
        }
        """;
        var s = WinlinkService.ParseStatus(json);
        Assert.NotNull(s);
        Assert.True(s!.Connected);
        Assert.False(s.Dialing);
        Assert.Equal("N0CALL", s.RemoteAddr);
        Assert.Equal(2, s.ActiveListeners);
        Assert.Equal(1, s.HttpClients);
        Assert.Equal("abc123", s.ConfigHash);
    }

    [Fact]
    public void ParseStatus_MissingFields_TakeZeroValues()
    {
        var s = WinlinkService.ParseStatus("{}");
        Assert.NotNull(s);
        Assert.False(s!.Connected);
        Assert.Equal(0, s.ActiveListeners);
        Assert.Equal("", s.RemoteAddr);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not json")]
    [InlineData("[1,2,3]")] // a JSON array, not the status object
    public void ParseStatus_BadInput_ReturnsNull(string json)
    {
        Assert.Null(WinlinkService.ParseStatus(json));
    }

    [Fact]
    public void StopPat_WhenNothingRunning_IsSafe()
    {
        using var http = new HttpClient();
        var svc = new WinlinkService(http, "localhost:8080");
        Assert.False(svc.IsPatRunning);
        svc.StopPat();       // must not throw
        svc.Dispose();       // must not throw
        Assert.False(svc.IsPatRunning);
    }

    [Fact]
    public void StartPat_WithMissingExe_ReturnsFalse()
    {
        using var http = new HttpClient();
        using var svc = new WinlinkService(http, "localhost:8080");
        Assert.False(svc.StartPat(@"C:\does\not\exist\pat.exe", "cfg.json"));
        Assert.False(svc.IsPatRunning);
    }
}

/// <summary>
/// Exercises the status HTTP client against a tiny local HttpListener stub standing in for
/// <c>pat http</c>. Uses a real loopback socket, so it is tagged into the non-parallel
/// SerialIo collection (CLAUDE.md flaky-test hardening rule).
/// </summary>
[Collection("SerialIo")]
public class WinlinkServiceHttpTests
{
    private static int FreePort()
    {
        var l = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        l.Start();
        int port = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return port;
    }

    [Fact]
    public async Task GetStatusAsync_ReadsStubbedPatStatus()
    {
        int port = FreePort();
        string prefix = $"http://127.0.0.1:{port}/";
        using var listener = new HttpListener();
        listener.Prefixes.Add(prefix);
        listener.Start();

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var serve = Task.Run(async () =>
        {
            var ctx = await listener.GetContextAsync();
            Assert.EndsWith("/api/status", ctx.Request.Url!.AbsolutePath);
            byte[] body = Encoding.UTF8.GetBytes(
                "{\"connected\":true,\"dialing\":false,\"remote_addr\":\"W1AW\"," +
                "\"active_listeners\":[\"pactor\"],\"http_clients\":[],\"config_hash\":\"h\"}");
            ctx.Response.ContentType = "application/json";
            ctx.Response.ContentLength64 = body.Length;
            await ctx.Response.OutputStream.WriteAsync(body, cts.Token);
            ctx.Response.Close();
        }, cts.Token);

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        var svc = new WinlinkService(http, $"127.0.0.1:{port}");

        var status = await svc.GetStatusAsync(cts.Token);
        await serve;

        Assert.NotNull(status);
        Assert.True(status!.Connected);
        Assert.Equal("W1AW", status.RemoteAddr);
        Assert.Equal(1, status.ActiveListeners);

        listener.Stop();
    }

    [Fact]
    public async Task GetStatusAsync_WhenNothingListening_ReturnsNull()
    {
        int port = FreePort(); // nothing bound here
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        var svc = new WinlinkService(http, $"127.0.0.1:{port}");
        Assert.Null(await svc.GetStatusAsync());
        Assert.False(await svc.IsApiReachableAsync());
    }
}
