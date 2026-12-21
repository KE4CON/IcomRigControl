using System;
using System.IO;
using System.Threading.Tasks;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

// Tagged into the non-parallel SerialIo collection: these drive the Transceiver's background
// polling loop and assert on rows a timer writes, so they must not race the parallel unit-test
// pool for the CPU (same reasoning as the socket/timing tests — see CLAUDE.md flaky-test note).
[Collection("SerialIo")]
public class ActivityLoggerTests
{
    [Fact]
    public async Task Start_CreatesFileWithHeaderRow()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        var tempDir = Path.Combine(Path.GetTempPath(), "IcomRigControlTests_" + Guid.NewGuid());
        Directory.CreateDirectory(tempDir);

        var logger = new ActivityLogger(tx, tempDir);
        logger.Start();

        Assert.True(logger.IsLogging);
        Assert.True(File.Exists(logger.CurrentFilePath));

        var lines = await File.ReadAllLinesAsync(logger.CurrentFilePath!);
        Assert.Single(lines);
        Assert.Contains("Timestamp", lines[0]);
        Assert.Contains("FrequencyHz", lines[0]);
        Assert.Contains("Mode", lines[0]);
        Assert.Contains("SMeterS", lines[0]);

        logger.Stop();
        Directory.Delete(tempDir, true);
    }

    private static string[] ReadLinesWhileWriting(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
    }

    [Fact]
    public async Task MeterUpdated_WhileLogging_AppendsRow()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        var tempDir = Path.Combine(Path.GetTempPath(), "IcomRigControlTests_" + Guid.NewGuid());
        Directory.CreateDirectory(tempDir);

        var logger = new ActivityLogger(tx, tempDir);
        logger.Start();

        // Simulate a meter update the same way TransceiverTests does
        var incoming = new byte[] { 0xFE, 0xFE, 0xE0, 0x94, 0x15, 0x02, 0x01, 0x20, 0xFD };
        transport.SimulateIncoming(incoming);
        tx.StartPolling(TimeSpan.FromMilliseconds(50));

        // Poll for the data row rather than trusting a fixed delay: under a loaded CI runner the
        // meter-update handler can take longer than a tight timeout to write (CLAUDE.md flaky-test
        // note). Generous timeout with a clear failure, not a single fixed Task.Delay.
        string[] lines = Array.Empty<string>();
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(10);
        while (DateTime.UtcNow < deadline)
        {
            await Task.Delay(50);
            // Read with FileShare.ReadWrite: the logger may be appending at this moment, and on Windows a
            // plain read (FileShare.Read) is refused while another handle has write access (CI, 2026-12-21).
            lines = ReadLinesWhileWriting(logger.CurrentFilePath!);
            if (lines.Length > 1) break;
        }

        tx.StopPolling();
        logger.Stop();

        Assert.True(lines.Length > 1, $"expected a data row to be appended; got {lines.Length} line(s)"); // header + >=1 data row

        Directory.Delete(tempDir, true);
    }

    [Fact]
    public async Task Stop_UnsubscribesFromMeterUpdated()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();

        var tempDir = Path.Combine(Path.GetTempPath(), "IcomRigControlTests_" + Guid.NewGuid());
        Directory.CreateDirectory(tempDir);

        var logger = new ActivityLogger(tx, tempDir);
        logger.Start();
        logger.Stop();

        Assert.False(logger.IsLogging);

        var linesBeforeMoreActivity = await File.ReadAllLinesAsync(logger.CurrentFilePath!);
        int countBefore = linesBeforeMoreActivity.Length;

        tx.StartPolling(TimeSpan.FromMilliseconds(50));
        await Task.Delay(150);
        tx.StopPolling();

        var linesAfter = await File.ReadAllLinesAsync(logger.CurrentFilePath!);
        Assert.Equal(countBefore, linesAfter.Length); // no new rows after Stop

        Directory.Delete(tempDir, true);
    }

    [Fact]
    public void CurrentFilePath_IsNullBeforeStart()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        var tempDir = Path.Combine(Path.GetTempPath(), "IcomRigControlTests_" + Guid.NewGuid());

        var logger = new ActivityLogger(tx, tempDir);

        Assert.Null(logger.CurrentFilePath);
        Assert.False(logger.IsLogging);
    }
}