using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// A stub HttpMessageHandler that captures the outgoing request and returns a
/// canned response — lets the Cloudlog client/uploader be tested with no server.
/// </summary>
internal sealed class StubHttpHandler : HttpMessageHandler
{
    private readonly HttpStatusCode _status;
    private readonly string _body;
    public HttpRequestMessage? LastRequest { get; private set; }
    public string? LastRequestBody { get; private set; }
    public int CallCount { get; private set; }

    public StubHttpHandler(HttpStatusCode status, string body)
    {
        _status = status;
        _body = body;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        CallCount++;
        LastRequest = request;
        LastRequestBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(ct);
        return new HttpResponseMessage(_status)
        {
            Content = new StringContent(_body),
        };
    }
}

public class CloudlogClientTests
{
    [Theory]
    [InlineData("https://log.example.com", "https://log.example.com/index.php/api/qso")]
    [InlineData("https://log.example.com/", "https://log.example.com/index.php/api/qso")]
    [InlineData("https://log.example.com/index.php", "https://log.example.com/index.php/api/qso")]
    [InlineData("https://log.example.com/index.php/api/qso", "https://log.example.com/index.php/api/qso")]
    [InlineData("https://log.example.com/cloudlog", "https://log.example.com/cloudlog/index.php/api/qso")]
    public void NormalizeEndpoint_BuildsTheQsoRoute(string input, string expected)
        => Assert.Equal(expected, CloudlogClient.NormalizeEndpoint(input));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void NormalizeEndpoint_BlankIsNull(string? input)
        => Assert.Null(CloudlogClient.NormalizeEndpoint(input));

    [Fact]
    public void BuildRequestBody_HasExactN1mmApiFieldNames()
    {
        string json = CloudlogClient.BuildRequestBody("ABCKEY", "3", "<call:4>W1AW<eor>");
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        Assert.Equal("ABCKEY", root.GetProperty("key").GetString());
        Assert.Equal("3", root.GetProperty("station_profile_id").GetString());
        Assert.Equal("adif", root.GetProperty("type").GetString());          // must be "adif"
        Assert.Equal("<call:4>W1AW<eor>", root.GetProperty("string").GetString());
    }

    [Fact]
    public async Task UploadAsync_201Created_IsSuccess()
    {
        var handler = new StubHttpHandler(HttpStatusCode.Created,
            "{\"status\":\"created\",\"type\":\"adif\",\"imported_count\":1,\"messages\":[]}");
        using var http = new HttpClient(handler);

        var result = await CloudlogClient.UploadAsync(http, "https://log.example.com", "KEY", "1", "<call:4>W1AW<eor>");

        Assert.True(result.Success);
        Assert.Equal(201, result.StatusCode);
        // The request went to the grounded endpoint with the right body.
        Assert.Equal("https://log.example.com/index.php/api/qso", handler.LastRequest!.RequestUri!.ToString());
        Assert.Contains("\"type\":\"adif\"", handler.LastRequestBody);
        Assert.Contains("W1AW", handler.LastRequestBody);
    }

    [Fact]
    public async Task UploadAsync_401Failed_IsNotSuccess_AndSurfacesReason()
    {
        var handler = new StubHttpHandler(HttpStatusCode.Unauthorized,
            "{\"status\":\"failed\",\"reason\":\"missing api key\"}");
        using var http = new HttpClient(handler);

        var result = await CloudlogClient.UploadAsync(http, "https://log.example.com", "BAD", "1", "<call:4>W1AW<eor>");

        Assert.False(result.Success);
        Assert.Equal(401, result.StatusCode);
        Assert.Contains("missing api key", result.Message);
    }

    [Fact]
    public async Task UploadAsync_NoUrl_FailsWithoutCallingTheNetwork()
    {
        var handler = new StubHttpHandler(HttpStatusCode.Created, "{}");
        using var http = new HttpClient(handler);

        var result = await CloudlogClient.UploadAsync(http, "", "KEY", "1", "<call:4>W1AW<eor>");

        Assert.False(result.Success);
        Assert.Equal(0, handler.CallCount); // never hit the network
    }

    [Fact]
    public async Task UploadAsync_NoApiKey_FailsWithoutCallingTheNetwork()
    {
        var handler = new StubHttpHandler(HttpStatusCode.Created, "{}");
        using var http = new HttpClient(handler);

        var result = await CloudlogClient.UploadAsync(http, "https://log.example.com", "", "1", "<call:4>W1AW<eor>");

        Assert.False(result.Success);
        Assert.Equal(0, handler.CallCount);
    }
}

public class CloudlogUploaderTests
{
    private static async Task<QsoLogger> MakeLoggerAsync()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();
        await tx.SetFrequencyAsync(14_074_000);
        await tx.SetModeAsync("USB");
        return new QsoLogger(tx);
    }

    [Fact]
    public async Task LoggingAQso_UploadsItsAdif()
    {
        var log = await MakeLoggerAsync();
        var handler = new StubHttpHandler(HttpStatusCode.Created, "{\"status\":\"created\",\"imported_count\":1}");
        using var http = new HttpClient(handler);

        var uploader = new CloudlogUploader(log, http, "https://log.example.com", "KEY", "2");
        uploader.Start();

        log.LogQso("W1AW", "599", "599");

        // The upload is fired async from the event; wait briefly for it to complete.
        for (int i = 0; i < 50 && handler.CallCount == 0; i++) await Task.Delay(20);
        uploader.Stop();

        Assert.Equal(1, handler.CallCount);
        Assert.Contains("W1AW", handler.LastRequestBody);
        Assert.Contains("\"station_profile_id\":\"2\"", handler.LastRequestBody);
        Assert.True(uploader.LastResult!.Success);
    }

    [Fact]
    public async Task ReceivedQso_IsNotUploaded()
    {
        // Mirrored-in contacts must not be re-uploaded (same echo-guard as the broadcaster).
        var log = await MakeLoggerAsync();
        var handler = new StubHttpHandler(HttpStatusCode.Created, "{\"status\":\"created\"}");
        using var http = new HttpClient(handler);

        var uploader = new CloudlogUploader(log, http, "https://log.example.com", "KEY", "1");
        uploader.Start();

        log.LogReceivedQso(new QsoRecord("DX1ABC", 14.074, "20M", "USB", DateTime.UtcNow, "599", "599"));

        await Task.Delay(300);
        uploader.Stop();

        Assert.Equal(0, handler.CallCount);
    }
}
