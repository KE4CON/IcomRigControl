using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class ClubLogClientTests
{
    [Fact]
    public void BuildFormFields_HasExactClubLogFieldNamesInOrder()
    {
        var fields = ClubLogClient.BuildFormFields("me@example.com", "pw", "W1AW", "APIKEY", "<call:4>K1ABC<eor>");
        var names = fields.Select(f => f.Key).ToArray();
        // Exactly the names on Club Log's own test_realtime.html form, in its order.
        Assert.Equal(new[] { "email", "password", "callsign", "api", "adif" }, names);
        Assert.Equal("me@example.com", fields.Single(f => f.Key == "email").Value);
        Assert.Equal("pw", fields.Single(f => f.Key == "password").Value);
        Assert.Equal("W1AW", fields.Single(f => f.Key == "callsign").Value);
        Assert.Equal("APIKEY", fields.Single(f => f.Key == "api").Value);
        Assert.Equal("<call:4>K1ABC<eor>", fields.Single(f => f.Key == "adif").Value);
    }

    [Fact]
    public void Endpoint_IsTheGroundedRealtimeUrl()
        => Assert.Equal("https://clublog.org/realtime.php", ClubLogClient.Endpoint);

    [Fact]
    public async Task UploadAsync_200_IsSuccess_AndPostsToRealtimeEndpoint()
    {
        var handler = new StubHttpHandler(HttpStatusCode.OK, "QSO OK");
        using var http = new HttpClient(handler);

        var result = await ClubLogClient.UploadAsync(http, "me@example.com", "pw", "W1AW", "KEY", "<call:4>K1ABC<eor>");

        Assert.True(result.Success);
        Assert.Equal(200, result.StatusCode);
        Assert.Equal("https://clublog.org/realtime.php", handler.LastRequest!.RequestUri!.ToString());
        Assert.Equal(HttpMethod.Post, handler.LastRequest!.Method);
        // multipart/form-data carries the field names and values in the body.
        Assert.Contains("name=adif", handler.LastRequestBody!.Replace("\"", ""));
        Assert.Contains("K1ABC", handler.LastRequestBody);
        Assert.Contains("QSO OK", result.Message);
    }

    [Fact]
    public async Task UploadAsync_200QsoModified_IsStillSuccess()
    {
        var handler = new StubHttpHandler(HttpStatusCode.OK, "QSO Modified");
        using var http = new HttpClient(handler);

        var result = await ClubLogClient.UploadAsync(http, "me@example.com", "pw", "W1AW", "KEY", "<call:4>K1ABC<eor>");

        Assert.True(result.Success);
        Assert.Contains("Modified", result.Message);
    }

    [Fact]
    public async Task UploadAsync_Non200_IsFailure_AndSurfacesTheBody()
    {
        var handler = new StubHttpHandler(HttpStatusCode.Unauthorized, "Login failed");
        using var http = new HttpClient(handler);

        var result = await ClubLogClient.UploadAsync(http, "me@example.com", "badpw", "W1AW", "KEY", "<call:4>K1ABC<eor>");

        Assert.False(result.Success);
        Assert.Equal(401, result.StatusCode);
        Assert.Contains("Login failed", result.Message);
    }

    [Theory]
    [InlineData("", "pw", "W1AW", "KEY")]
    [InlineData("me@example.com", "", "W1AW", "KEY")]
    [InlineData("me@example.com", "pw", "", "KEY")]
    [InlineData("me@example.com", "pw", "W1AW", "")]
    public async Task UploadAsync_BlankCredential_FailsWithoutCallingTheNetwork(
        string email, string pw, string call, string api)
    {
        // Club Log firewalls IPs that present repeated failed requests — never send a
        // request we know is incomplete.
        var handler = new StubHttpHandler(HttpStatusCode.OK, "QSO OK");
        using var http = new HttpClient(handler);

        var result = await ClubLogClient.UploadAsync(http, email, pw, call, api, "<call:4>K1ABC<eor>");

        Assert.False(result.Success);
        Assert.Equal(0, handler.CallCount);
    }

    [Fact]
    public async Task UploadAsync_NoAdif_FailsWithoutCallingTheNetwork()
    {
        var handler = new StubHttpHandler(HttpStatusCode.OK, "QSO OK");
        using var http = new HttpClient(handler);

        var result = await ClubLogClient.UploadAsync(http, "me@example.com", "pw", "W1AW", "KEY", "");

        Assert.False(result.Success);
        Assert.Equal(0, handler.CallCount);
    }
}

public class ClubLogUploaderTests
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
        var handler = new StubHttpHandler(HttpStatusCode.OK, "QSO OK");
        using var http = new HttpClient(handler);

        var uploader = new ClubLogUploader(log, http, "me@example.com", "pw", "W1AW", "KEY");
        uploader.Start();

        log.LogQso("K1ABC", "599", "599");

        for (int i = 0; i < 50 && handler.CallCount == 0; i++) await Task.Delay(20);
        uploader.Stop();

        Assert.Equal(1, handler.CallCount);
        Assert.Contains("K1ABC", handler.LastRequestBody);
        Assert.True(uploader.LastResult!.Success);
    }

    [Fact]
    public async Task ReceivedQso_IsNotUploaded()
    {
        // Mirrored-in contacts must not be re-uploaded (same echo-guard as every
        // other QsoLogged consumer).
        var log = await MakeLoggerAsync();
        var handler = new StubHttpHandler(HttpStatusCode.OK, "QSO OK");
        using var http = new HttpClient(handler);

        var uploader = new ClubLogUploader(log, http, "me@example.com", "pw", "W1AW", "KEY");
        uploader.Start();

        log.LogReceivedQso(new QsoRecord("DX1ABC", 14.074, "20M", "USB", DateTime.UtcNow, "599", "599"));

        await Task.Delay(300);
        uploader.Stop();

        Assert.Equal(0, handler.CallCount);
    }
}
