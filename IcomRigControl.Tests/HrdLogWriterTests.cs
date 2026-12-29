using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Microsoft.Data.Sqlite;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Contacts going into HRD Logbook. Every log here is made up; the layout follows HRD Software's own
/// Logbook Validator page (dates YYYY-MM-DD, times HH:MM:SS, frequency in whole Hz).
/// </summary>
public sealed class HrdLogWriterTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("hrd-test-").FullName;
    private string LogPath => Path.Combine(_folder, "log.hrdsql");
    private string Backups => Path.Combine(_folder, "backups");

    private static readonly QsoRecord Contact = new("K1ABC", 14.0741, "20M", "USB",
        new DateTime(2026, 12, 29, 3, 4, 5, DateTimeKind.Utc), "59", "57",
        Name: "Pat", GridSquare: "FN31", Notes: "It's a test", State: "CT");

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_folder, true);
    }

    private void Run(string sql)
    {
        using var c = new SqliteConnection($"Data Source={LogPath};Pooling=False");
        c.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private static List<string> Rows(string path, string table = "TABLE_HRD_CONTACTS_V07",
        string columns = "COL_CALL")
    {
        using var c = new SqliteConnection($"Data Source={path};Pooling=False");
        c.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = $"SELECT {columns} FROM {table} ORDER BY rowid";
        using var r = cmd.ExecuteReader();
        var rows = new List<string>();
        while (r.Read())
            rows.Add(string.Join("|", Enumerable.Range(0, r.FieldCount).Select(i => r.IsDBNull(i) ? "" : r.GetValue(i).ToString())));
        return rows;
    }

    private void CreateLog(string table = "TABLE_HRD_CONTACTS_V07", string key = "INTEGER PRIMARY KEY",
        string extra = ", COL_RST_SENT TEXT, COL_RST_RCVD TEXT, COL_NAME TEXT, COL_GRIDSQUARE TEXT, COL_STATE TEXT, COL_NOTES TEXT") =>
        Run($"CREATE TABLE {table} (COL_PRIMARY_KEY {key}, COL_CALL TEXT, COL_QSO_DATE TEXT, COL_TIME_ON TEXT, " +
            $"COL_FREQ INTEGER, COL_BAND TEXT, COL_MODE TEXT{extra})");

    private void AddRow(string date, string time, string freq, string band) =>
        Run("INSERT INTO TABLE_HRD_CONTACTS_V07 (COL_CALL, COL_QSO_DATE, COL_TIME_ON, COL_FREQ, COL_BAND, COL_MODE) " +
            $"VALUES ('W1AW', '{date}', '{time}', {freq}, '{band}', 'CW')");

    [Fact]
    public void Contact_IsStoredInHrdsOwnFormat_WithEveryFilledInBox()
    {
        CreateLog();
        Assert.Equal(HrdWriteStatus.Added, new HrdSqliteBridge(LogPath).WriteQso(Contact).Status);
        Assert.Equal("1|K1ABC|2026-12-29|03:04:05|14074100|20M|USB|59|57|Pat|FN31|CT|It's a test",
            Assert.Single(Rows(LogPath, columns: "*")));
    }

    [Fact]
    public void Contact_IsStillAdded_WhenHrdHasNoColumnForTheExtras()
    {
        CreateLog(extra: "");
        Assert.Equal(HrdWriteStatus.Added, new HrdSqliteBridge(LogPath).WriteQso(Contact).Status);
    }

    [Fact]
    public void Band_FollowsTheCaseHrdAlreadyUses()
    {
        CreateLog();
        AddRow("2026-01-02", "10:11:12", "7030000", "40m");
        new HrdSqliteBridge(LogPath).WriteQso(Contact);
        Assert.Equal(new[] { "40m", "20m" }, Rows(LogPath, columns: "COL_BAND"));
    }

    [Fact]
    public void SameContact_IsNotAddedTwice()
    {
        CreateLog();
        var bridge = new HrdSqliteBridge(LogPath);
        bridge.WriteQso(Contact);
        Assert.Equal(HrdWriteStatus.AlreadyThere, bridge.WriteQso(Contact).Status);
        Assert.Single(Rows(LogPath));
    }

    [Theory]
    [InlineData("20260102", "10:11:12", "7030000")]   // date without dashes
    [InlineData("2026-01-02", "1011", "7030000")]     // time without seconds
    [InlineData("2026-01-02", "10:11:12", "7.03")]    // MHz, not Hz
    public void LogInAnotherFormat_IsLeftAlone(string date, string time, string freq)
    {
        CreateLog();
        AddRow(date, time, freq, "40m");
        Assert.Equal(HrdWriteStatus.Failed, new HrdSqliteBridge(LogPath).WriteQso(Contact).Status);
        Assert.Equal("W1AW", Assert.Single(Rows(LogPath)));
    }

    [Theory]
    [InlineData("TABLE_HRD_CONTACTS_V01", "INTEGER PRIMARY KEY")] // before HRD 6.9
    [InlineData("MY_CONTACTS", "INTEGER PRIMARY KEY")]            // not HRD's table
    [InlineData("TABLE_HRD_CONTACTS_V07", "TEXT PRIMARY KEY")]    // would leave the row without a number
    public void UnknownLayout_IsLeftAlone(string table, string key)
    {
        CreateLog(table, key);
        Assert.Equal(HrdWriteStatus.Failed, new HrdSqliteBridge(LogPath).WriteQso(Contact).Status);
        Assert.Empty(Rows(LogPath, table));
    }

    [Fact]
    public void MissingFile_Fails_AndIsNotCreated()
    {
        Assert.Equal(HrdWriteStatus.Failed, new HrdSqliteBridge(LogPath).WriteQso(Contact).Status);
        Assert.False(File.Exists(LogPath));
    }

    [Fact]
    public async Task LoggingAContact_AddsItToHrd_AfterCopyingTheLog()
    {
        CreateLog();
        var (logger, writer, messages) = StartWriter();
        logger.LogQso("n0call", "59", "59");
        logger.LogQso("w1aw", "59", "59");
        await writer.WhenIdle();

        Assert.Equal(new[] { "N0CALL", "W1AW" }, Rows(LogPath));
        Assert.Equal(new[] { "N0CALL added to HRD", "W1AW added to HRD" }, messages);
        Assert.Empty(Rows(Assert.Single(Directory.GetFiles(Backups)))); // one copy, made before the first write
    }

    [Fact]
    public async Task ReceivedAndStoppedContacts_AreNotSent()
    {
        CreateLog();
        var (logger, writer, _) = StartWriter();
        logger.LogReceivedQso(Contact);
        writer.Stop();
        logger.LogQso("n0call", "59", "59");
        await writer.WhenIdle();
        Assert.Empty(Rows(LogPath));
    }

    [Fact]
    public async Task WhenTheCopyFails_NothingIsWritten_AndTheContactIsStillLogged()
    {
        CreateLog();
        File.WriteAllText(Backups, "a file where the folder should be");
        var (logger, writer, messages) = StartWriter();
        logger.LogQso("n0call", "59", "59");
        await writer.WhenIdle();
        Assert.Empty(Rows(LogPath));
        Assert.Single(logger.Qsos);
        Assert.Contains("NOT added", Assert.Single(messages));
    }

    [Fact]
    public async Task OnlyTheNewestCopiesAreKept()
    {
        CreateLog();
        Directory.CreateDirectory(Backups);
        for (int i = 1; i <= 7; i++) File.WriteAllText(Path.Combine(Backups, $"hrd-logbook-2020010{i}-000000000.hrdsql"), "");
        File.WriteAllText(Path.Combine(Backups, "mine.txt"), "");
        var (logger, writer, _) = StartWriter();
        logger.LogQso("n0call", "59", "59");
        await writer.WhenIdle();
        Assert.Equal(HrdLogWriter.BackupsKept, Directory.GetFiles(Backups, "*.hrdsql").Length);
        Assert.False(File.Exists(Path.Combine(Backups, "hrd-logbook-20200103-000000000.hrdsql")));
        Assert.True(File.Exists(Path.Combine(Backups, "mine.txt")));
    }

    /// The fault this feature had: the write existed but the program never used it.
    [Fact]
    public void MainWindow_StartsAndStopsTheHrdWriter()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "IcomRigControl.slnx"))) dir = dir.Parent;
        string code = File.ReadAllText(Path.Combine(dir!.FullName, "IcomRigControl.UI", "ViewModels", "MainWindowViewModel.cs"));
        Assert.Contains("new HrdLogWriter(_qsoLogger", code);
        Assert.Contains("hrdWriter.Start();", code);
        Assert.Equal(2, code.Split("_hrdLogWriter?.Stop();").Length - 1); // settings changed; program closing
    }

    private (QsoLogger, HrdLogWriter, List<string>) StartWriter()
    {
        var logger = new QsoLogger(new Transceiver(new FakeCivTransport(), RadioModel.IC7300));
        var writer = new HrdLogWriter(logger, new HrdSqliteBridge(LogPath), Backups);
        var messages = new List<string>();
        writer.StatusChanged += messages.Add;
        writer.Start();
        return (logger, writer, messages);
    }
}
