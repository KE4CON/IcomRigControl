using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class QsoLoggerAdifImportTests
{
    private static async Task<QsoLogger> NewInMemoryLoggerAsync()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();
        return new QsoLogger(tx);
    }

    private static QsoRecord Qso(string call, string band = "20M", string mode = "USB", int minute = 30) => new(
        Callsign: call,
        FrequencyMHz: 14.074,
        Band: band,
        Mode: mode,
        DateTimeUtc: new DateTime(2026, 7, 14, 18, minute, 0, DateTimeKind.Utc),
        RstSent: "59",
        RstReceived: "59"
    );

    private static string WriteAdif(string dir, string name, params QsoRecord[] qsos)
    {
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, name);
        AdifWriter.WriteToFile(path, qsos);
        return path;
    }

    [Fact]
    public async Task ImportFromAdif_AddsNewContactsToTheLog()
    {
        var logger = await NewInMemoryLoggerAsync();
        var dir = Path.Combine(Path.GetTempPath(), "IRC_AdifImport_" + Guid.NewGuid());
        try
        {
            string file = WriteAdif(dir, "in.adi", Qso("W1AW"), Qso("K4XYZ", band: "40M"));

            var result = logger.ImportFromAdif(file);

            Assert.Null(result.Error);
            Assert.Equal(2, result.Found);
            Assert.Equal(2, result.Imported);
            Assert.Equal(0, result.Duplicates);
            Assert.Equal(2, logger.Qsos.Count);
            Assert.Contains(logger.Qsos, q => q.Callsign == "W1AW");
            Assert.Contains(logger.Qsos, q => q.Callsign == "K4XYZ");
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task ImportFromAdif_SkipsDuplicatesOnReimport()
    {
        var logger = await NewInMemoryLoggerAsync();
        var dir = Path.Combine(Path.GetTempPath(), "IRC_AdifImport_" + Guid.NewGuid());
        try
        {
            string file = WriteAdif(dir, "in.adi", Qso("W1AW"), Qso("K4XYZ", band: "40M"));

            logger.ImportFromAdif(file);           // first import: both land
            var second = logger.ImportFromAdif(file); // same file again

            Assert.Equal(2, second.Found);
            Assert.Equal(0, second.Imported);
            Assert.Equal(2, second.Duplicates);
            Assert.Equal(2, logger.Qsos.Count);    // no duplicates added
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task ImportFromAdif_PartialOverlap_ImportsOnlyTheNewOnes()
    {
        var logger = await NewInMemoryLoggerAsync();
        var dir = Path.Combine(Path.GetTempPath(), "IRC_AdifImport_" + Guid.NewGuid());
        try
        {
            logger.ImportFromAdif(WriteAdif(dir, "first.adi", Qso("W1AW")));

            // second file: one already-present contact + one brand new
            var result = logger.ImportFromAdif(WriteAdif(dir, "second.adi", Qso("W1AW"), Qso("N0CALL", band: "15M")));

            Assert.Equal(2, result.Found);
            Assert.Equal(1, result.Imported);
            Assert.Equal(1, result.Duplicates);
            Assert.Equal(2, logger.Qsos.Count);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task ImportFromAdif_SameCallDifferentBand_IsNotADuplicate()
    {
        var logger = await NewInMemoryLoggerAsync();
        var dir = Path.Combine(Path.GetTempPath(), "IRC_AdifImport_" + Guid.NewGuid());
        try
        {
            var result = logger.ImportFromAdif(
                WriteAdif(dir, "in.adi", Qso("W1AW", band: "20M"), Qso("W1AW", band: "40M")));

            Assert.Equal(2, result.Imported);
            Assert.Equal(0, result.Duplicates);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task ImportFromAdif_WritesImportedContactsToTheDurableSessionFile()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();
        var dir = Path.Combine(Path.GetTempPath(), "IRC_AdifImport_" + Guid.NewGuid());
        try
        {
            var logger = new QsoLogger(tx, dir); // persistent: write-through to a session file
            string file = WriteAdif(dir, "in.adi", Qso("W1AW"));

            logger.ImportFromAdif(file);

            string sessionContents = File.ReadAllText(logger.SessionFilePath!);
            Assert.Contains("<CALL:4>W1AW", sessionContents); // the imported QSO is in the backup of record
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task ImportFromAdif_MissingFile_ReturnsErrorWithoutThrowing()
    {
        var logger = await NewInMemoryLoggerAsync();

        var result = logger.ImportFromAdif(Path.Combine(Path.GetTempPath(), "does_not_exist_" + Guid.NewGuid() + ".adi"));

        Assert.NotNull(result.Error);
        Assert.Equal(0, result.Imported);
        Assert.Empty(logger.Qsos);
    }
}
