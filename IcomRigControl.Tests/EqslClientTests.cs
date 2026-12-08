using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class EqslClientTests
{
    [Fact]
    public void Endpoint_IsTheGroundedImportUrl()
        => Assert.Equal("https://www.eqsl.cc/qslcard/ImportADIF.cfm", EqslClient.Endpoint);

    [Fact]
    public void BuildAdifFile_HasHeaderEohAndTheRecord()
    {
        string file = EqslClient.BuildAdifFile("<call:4>K1AB<eor>");
        Assert.Contains("<PROGRAMID:14>IcomRigControl", file); // length computed from the real string
        Assert.Contains("<EOH>", file);
        Assert.Contains("<call:4>K1AB<eor>", file);
        // Header must come before the record.
        Assert.True(file.IndexOf("<EOH>", StringComparison.Ordinal) < file.IndexOf("<call", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Result: 1 out of 1 records added", 1, 1)]
    [InlineData("blah <BR> Result: 0 out of 1 records added <BR>", 0, 1)]
    [InlineData("Result:2 out of 2 records added", 2, 2)]
    public void ParseResult_ReadsAddedAndTotal(string html, int added, int total)
    {
        var r = EqslClient.ParseResult(html);
        Assert.NotNull(r);
        Assert.Equal(added, r!.Value.Added);
        Assert.Equal(total, r!.Value.Total);
    }

    [Fact]
    public void ParseResult_NoResultLine_IsNull()
        => Assert.Null(EqslClient.ParseResult("Error: Missing eQSL_Pswd"));

    [Fact]
    public void FirstMessage_PullsErrorOrWarning()
    {
        Assert.Equal("Error: No match on eQSL_User/eQSL_Pswd",
            EqslClient.FirstMessage("<html>Error: No match on eQSL_User/eQSL_Pswd<BR></html>"));
        Assert.Contains("Bad record: Duplicate",
            EqslClient.FirstMessage("Warning: Y=2026 M=12 D=08 Bad record: Duplicate<BR>")!);
    }

    [Fact]
    public async Task UploadAsync_ResultAddsRecord_IsSuccess_AndPostsCredentialsAndAdif()
    {
        var handler = new StubHttpHandler(HttpStatusCode.OK, "Result: 1 out of 1 records added");
        using var http = new HttpClient(handler);

        var result = await EqslClient.UploadAsync(http, "WB4WXX", "secret", "<call:4>K1AB<eor>");

        Assert.True(result.Success);
        Assert.Equal("https://www.eqsl.cc/qslcard/ImportADIF.cfm", handler.LastRequest!.RequestUri!.ToString());
        Assert.Equal(HttpMethod.Post, handler.LastRequest!.Method);
        // multipart body carries the raw credential fields and the ADIF file content.
        string body = handler.LastRequestBody!;
        Assert.Contains("EQSL_USER", body);
        Assert.Contains("WB4WXX", body);
        Assert.Contains("EQSL_PSWD", body);
        Assert.Contains("K1AB", body);
    }

    [Fact]
    public async Task UploadAsync_ZeroAdded_IsFailure_SurfacesTheWarning()
    {
        var handler = new StubHttpHandler(HttpStatusCode.OK,
            "Result: 0 out of 1 records added<BR>Warning: Y=2026 M=12 D=08 Bad record: Duplicate<BR>");
        using var http = new HttpClient(handler);

        var result = await EqslClient.UploadAsync(http, "WB4WXX", "secret", "<call:4>K1AB<eor>");

        Assert.False(result.Success);
        Assert.Contains("Duplicate", result.Message);
    }

    [Fact]
    public async Task UploadAsync_BadLogin_IsFailure()
    {
        var handler = new StubHttpHandler(HttpStatusCode.OK, "Error: No match on eQSL_User/eQSL_Pswd");
        using var http = new HttpClient(handler);

        var result = await EqslClient.UploadAsync(http, "WB4WXX", "wrong", "<call:4>K1AB<eor>");

        Assert.False(result.Success);
        Assert.Contains("No match", result.Message);
    }

    [Fact]
    public async Task UploadAsync_ServerDown_IsFailure()
    {
        var handler = new StubHttpHandler(HttpStatusCode.ServiceUnavailable, "down for maintenance");
        using var http = new HttpClient(handler);

        var result = await EqslClient.UploadAsync(http, "WB4WXX", "secret", "<call:4>K1AB<eor>");

        Assert.False(result.Success);
        Assert.Contains("503", result.Message);
    }

    [Theory]
    [InlineData("", "pw")]
    [InlineData("WB4WXX", "")]
    public async Task UploadAsync_BlankCredential_FailsWithoutCallingTheNetwork(string user, string pw)
    {
        var handler = new StubHttpHandler(HttpStatusCode.OK, "Result: 1 out of 1 records added");
        using var http = new HttpClient(handler);

        var result = await EqslClient.UploadAsync(http, user, pw, "<call:4>K1AB<eor>");

        Assert.False(result.Success);
        Assert.Equal(0, handler.CallCount);
    }

    [Fact]
    public async Task UploadAsync_NoAdif_FailsWithoutCallingTheNetwork()
    {
        var handler = new StubHttpHandler(HttpStatusCode.OK, "Result: 1 out of 1 records added");
        using var http = new HttpClient(handler);

        var result = await EqslClient.UploadAsync(http, "WB4WXX", "secret", "");

        Assert.False(result.Success);
        Assert.Equal(0, handler.CallCount);
    }
}

public class EqslUploaderTests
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
        var handler = new StubHttpHandler(HttpStatusCode.OK, "Result: 1 out of 1 records added");
        using var http = new HttpClient(handler);

        var uploader = new EqslUploader(log, http, "WB4WXX", "secret");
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
        var handler = new StubHttpHandler(HttpStatusCode.OK, "Result: 1 out of 1 records added");
        using var http = new HttpClient(handler);

        var uploader = new EqslUploader(log, http, "WB4WXX", "secret");
        uploader.Start();

        log.LogReceivedQso(new QsoRecord("DX1ABC", 14.074, "20M", "USB", DateTime.UtcNow, "599", "599"));

        await Task.Delay(300);
        uploader.Stop();

        Assert.Equal(0, handler.CallCount);
    }
}
