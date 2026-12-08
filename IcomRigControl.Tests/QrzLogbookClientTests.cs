using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class QrzLogbookClientTests
{
    [Fact]
    public void Endpoint_IsTheGroundedLogbookUrl()
        => Assert.Equal("https://logbook.qrz.com/api", QrzLogbookClient.Endpoint);

    [Fact]
    public void ParseResponse_UrlDecodedKeyValuePairs()
    {
        var m = QrzLogbookClient.ParseResponse("RESULT=OK&LOGID=130877825&COUNT=1");
        Assert.Equal("OK", m["RESULT"]);
        Assert.Equal("130877825", m["LOGID"]);
        Assert.Equal("1", m["COUNT"]);
    }

    [Fact]
    public void ParseResponse_DecodesAndIsCaseInsensitive()
    {
        var m = QrzLogbookClient.ParseResponse("RESULT=FAIL&REASON=Unable+to+add+QSO%3A+duplicate");
        Assert.Equal("FAIL", m["result"]);                       // case-insensitive key
        Assert.Equal("Unable to add QSO: duplicate", m["REASON"]); // + and %3A decoded
    }

    [Fact]
    public async Task UploadAsync_ResultOk_IsSuccess_AndPostsInsertWithUserAgent()
    {
        var handler = new StubHttpHandler(HttpStatusCode.OK, "RESULT=OK&LOGID=42&COUNT=1");
        using var http = new HttpClient(handler);

        var result = await QrzLogbookClient.UploadAsync(http, "ABCD-0A0B-1C1D-2E2F", "<call:4>K1AB<eor>");

        Assert.True(result.Success);
        Assert.Equal("OK", result.Result);
        Assert.Equal("https://logbook.qrz.com/api", handler.LastRequest!.RequestUri!.ToString());
        Assert.Equal(HttpMethod.Post, handler.LastRequest!.Method);
        // The required identifiable User-Agent is present (not a generic one).
        Assert.Contains("IcomRigControl", handler.LastRequest!.Headers.UserAgent.ToString());
        // Form-urlencoded body carries KEY, ACTION=INSERT and the ADIF.
        Assert.Contains("ACTION=INSERT", handler.LastRequestBody);
        Assert.Contains("KEY=ABCD-0A0B-1C1D-2E2F", handler.LastRequestBody);
        Assert.Contains("K1AB", handler.LastRequestBody);
    }

    [Fact]
    public async Task UploadAsync_ResultReplace_IsStillSuccess()
    {
        var handler = new StubHttpHandler(HttpStatusCode.OK, "RESULT=REPLACE&LOGID=42&COUNT=1");
        using var http = new HttpClient(handler);

        var result = await QrzLogbookClient.UploadAsync(http, "KEY", "<call:4>K1AB<eor>");

        Assert.True(result.Success);
        Assert.Equal("REPLACE", result.Result);
    }

    [Fact]
    public async Task UploadAsync_ResultFail_SurfacesReason()
    {
        var handler = new StubHttpHandler(HttpStatusCode.OK, "RESULT=FAIL&REASON=duplicate");
        using var http = new HttpClient(handler);

        var result = await QrzLogbookClient.UploadAsync(http, "KEY", "<call:4>K1AB<eor>");

        Assert.False(result.Success);
        Assert.Equal("FAIL", result.Result);
        Assert.Contains("duplicate", result.Message);
    }

    [Fact]
    public async Task UploadAsync_ResultAuth_ReportsSubscriptionProblem()
    {
        var handler = new StubHttpHandler(HttpStatusCode.OK, "RESULT=AUTH");
        using var http = new HttpClient(handler);

        var result = await QrzLogbookClient.UploadAsync(http, "KEY", "<call:4>K1AB<eor>");

        Assert.False(result.Success);
        Assert.Equal("AUTH", result.Result);
        Assert.Contains("subscription", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task UploadAsync_BlankKey_FailsWithoutCallingTheNetwork()
    {
        var handler = new StubHttpHandler(HttpStatusCode.OK, "RESULT=OK");
        using var http = new HttpClient(handler);

        var result = await QrzLogbookClient.UploadAsync(http, "", "<call:4>K1AB<eor>");

        Assert.False(result.Success);
        Assert.Equal(0, handler.CallCount);
    }

    [Fact]
    public async Task UploadAsync_NoAdif_FailsWithoutCallingTheNetwork()
    {
        var handler = new StubHttpHandler(HttpStatusCode.OK, "RESULT=OK");
        using var http = new HttpClient(handler);

        var result = await QrzLogbookClient.UploadAsync(http, "KEY", "");

        Assert.False(result.Success);
        Assert.Equal(0, handler.CallCount);
    }
}

public class QrzLogbookUploaderTests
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
        var handler = new StubHttpHandler(HttpStatusCode.OK, "RESULT=OK&LOGID=1&COUNT=1");
        using var http = new HttpClient(handler);

        var uploader = new QrzLogbookUploader(log, http, "KEY");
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
        var log = await MakeLoggerAsync();
        var handler = new StubHttpHandler(HttpStatusCode.OK, "RESULT=OK");
        using var http = new HttpClient(handler);

        var uploader = new QrzLogbookUploader(log, http, "KEY");
        uploader.Start();

        log.LogReceivedQso(new QsoRecord("DX1ABC", 14.074, "20M", "USB", DateTime.UtcNow, "599", "599"));

        await Task.Delay(300);
        uploader.Stop();

        Assert.Equal(0, handler.CallCount);
    }
}
