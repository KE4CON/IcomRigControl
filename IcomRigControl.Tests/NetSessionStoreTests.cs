using System;
using System.IO;
using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// The Net Control roster on disk: saved after every change, picked up again after a crash,
/// and kept in a history of past nets. Every test uses its own throw-away folder.
/// </summary>
public sealed class NetSessionStoreTests : IDisposable
{
    private static readonly DateTime T0 = new(2026, 12, 23, 1, 0, 0, DateTimeKind.Utc);
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "irc-nets-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_folder, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private static NetSessionRecord Net(string name = "Tuesday Night ARES Net", int checkins = 2, DateTime? started = null)
    {
        var list = Enumerable.Range(0, checkins)
            .Select(i => new NetCheckIn($"W{i}ABC", T0.AddMinutes(i), Name: $"Op{i}", Location: "Knox Co",
                Priority: i == 1 ? CheckInPriority.Priority : CheckInPriority.Routine, HasTraffic: i == 1,
                Comment: "mobile, \"weak\"", Acknowledged: i == 0))
            .ToList();
        return new NetSessionRecord(name, "KE4CON", 3_923_000, started ?? T0, list);
    }

    [Fact]
    public void SaveCurrent_ThenLoadCurrent_RoundTripsEveryField()
    {
        var store = new NetSessionStore(_folder);
        var net = Net();

        Assert.Null(store.SaveCurrent(net));
        var (back, error) = store.LoadCurrent();

        Assert.Null(error);
        Assert.NotNull(back);
        Assert.Equal(net.NetName, back!.NetName);
        Assert.Equal(net.NetControlCall, back.NetControlCall);
        Assert.Equal(net.FrequencyHz, back.FrequencyHz);
        Assert.Equal(net.StartedUtc, back.StartedUtc);
        Assert.Equal(net.CheckIns, back.CheckIns); // records: value equality, field by field
    }

    [Fact]
    public void LoadCurrent_WithNoFile_ReturnsNothingAndNoError()
    {
        var (net, error) = new NetSessionStore(_folder).LoadCurrent();
        Assert.Null(net);
        Assert.Null(error);
    }

    [Fact]
    public void SaveCurrent_KeepsThePreviousCopyAsBak_AndLeavesNoTempFile()
    {
        var store = new NetSessionStore(_folder);
        store.SaveCurrent(Net(checkins: 1));
        store.SaveCurrent(Net(checkins: 3));

        Assert.True(File.Exists(store.CurrentFile + ".bak"));
        Assert.False(File.Exists(store.CurrentFile + ".tmp"));
        Assert.Equal(3, store.LoadCurrent().Net!.CheckIns.Count);
    }

    [Fact]
    public void LoadCurrent_DamagedFile_IsKeptAside_AndTheBackupIsLoaded()
    {
        var store = new NetSessionStore(_folder);
        store.SaveCurrent(Net(checkins: 1));
        store.SaveCurrent(Net(checkins: 2));
        File.WriteAllText(store.CurrentFile, "{ this is not json");

        var (net, error) = store.LoadCurrent();

        Assert.NotNull(net);
        Assert.Single(net!.CheckIns);          // the copy before the last change
        Assert.NotNull(error);                 // and the operator is told
        Assert.Contains("damaged", error);
        Assert.Single(Directory.GetFiles(_folder, "current-net.json.damaged-*")); // never deleted
    }

    [Fact]
    public void LoadCurrent_DamagedFileAndNoBackup_ReportsItWithoutThrowing()
    {
        var store = new NetSessionStore(_folder);
        Directory.CreateDirectory(_folder);
        File.WriteAllText(store.CurrentFile, "garbage");

        var (net, error) = store.LoadCurrent();

        Assert.Null(net);
        Assert.Contains("damaged", error);
        Assert.Single(Directory.GetFiles(_folder, "current-net.json.damaged-*"));
    }

    [Fact]
    public void LoadCurrent_NewerFormat_IsRefusedNotMisread()
    {
        var store = new NetSessionStore(_folder);
        store.SaveCurrent(Net() with { FormatVersion = NetSessionStore.CurrentFormatVersion + 1 });

        var (net, error) = store.LoadCurrent();

        Assert.Null(net);
        Assert.Contains("newer version", error);
    }

    [Fact]
    public void Archive_MovesTheNetIntoHistory_AndClearsTheCurrentFile()
    {
        var store = new NetSessionStore(_folder);
        var net = Net();
        store.SaveCurrent(net);
        var closed = T0.AddHours(1);

        Assert.Null(store.Archive(net, closed));

        Assert.False(File.Exists(store.CurrentFile));
        Assert.False(File.Exists(store.CurrentFile + ".bak"));
        var past = Assert.Single(store.ListHistory());
        Assert.Equal(2, past.CheckInCount);
        var (back, _) = store.LoadPast(past);
        Assert.Equal(closed, back!.ClosedUtc);
        Assert.Equal(net.CheckIns, back.CheckIns);
    }

    [Fact]
    public void Archive_EmptyNet_IsNotKept()
    {
        var store = new NetSessionStore(_folder);
        store.SaveCurrent(Net(checkins: 0));

        Assert.Null(store.Archive(Net(checkins: 0), T0));

        Assert.Empty(store.ListHistory());
        Assert.False(File.Exists(store.CurrentFile));
    }

    [Fact]
    public void Archive_SameNetTwice_UpdatesOneHistoryFile()
    {
        // Reopening a past net and closing it again must not make a second copy.
        var store = new NetSessionStore(_folder);
        store.Archive(Net(checkins: 2), T0.AddHours(1));
        store.Archive(Net(checkins: 3), T0.AddHours(2));

        var past = Assert.Single(store.ListHistory());
        Assert.Equal(3, past.CheckInCount);
    }

    [Fact]
    public void ListHistory_IsNewestFirst_AndSkipsUnreadableFiles()
    {
        var store = new NetSessionStore(_folder);
        store.Archive(Net("Old net", started: T0), T0);
        store.Archive(Net("New net", started: T0.AddDays(7)), T0.AddDays(7));
        File.WriteAllText(Path.Combine(store.HistoryFolder, "broken.json"), "not json");

        var list = store.ListHistory();

        Assert.Equal(new[] { "New net", "Old net" }, list.Select(p => p.NetName));
    }

    [Fact]
    public void HistoryPathFor_UsesStartTimeAndASafeName()
    {
        var store = new NetSessionStore(_folder);
        string path = store.HistoryPathFor(Net("County SKYWARN / Net #2"));
        Assert.Equal("net_20261223_010000_County_SKYWARN___Net__2.json", Path.GetFileName(path));
        Assert.Equal(store.HistoryFolder, Path.GetDirectoryName(path));
    }

    [Fact]
    public void PastNet_Label_ReadsPlainly()
    {
        var p = new PastNet("x.json", "Tuesday Net", T0, 1);
        Assert.Equal("2026-12-23 0100 UTC · Tuesday Net · 1 check-in", p.Label);
        Assert.Equal("2026-12-23 0100 UTC · (unnamed net) · 5 check-ins", (p with { NetName = "", CheckInCount = 5 }).Label);
    }

    [Fact]
    public void SaveCurrent_WhenTheFolderCannotBeWritten_ReturnsAnErrorInsteadOfThrowing()
    {
        // A file where the folder should be makes every write fail.
        Directory.CreateDirectory(Path.GetDirectoryName(_folder)!);
        File.WriteAllText(_folder, "in the way");
        try
        {
            string? error = new NetSessionStore(_folder).SaveCurrent(Net());
            Assert.NotNull(error);
            Assert.Contains("Could not save the net", error);
        }
        finally
        {
            File.Delete(_folder);
        }
    }

    [Fact]
    public void NetsFolder_IsCarriedByTheLogsBackup()
    {
        // The window keeps nets in DataFolder/Logs/Nets; a default backup must include them.
        string root = Path.Combine(_folder, "Documents");
        var store = new NetSessionStore(Path.Combine(root, "Logs", "Nets"));
        store.Archive(Net("Old net", started: T0.AddDays(-7)), T0); // a closed net …
        store.SaveCurrent(Net());                                     // … and the one in progress
        string zip = Path.Combine(_folder, "backup.zip");

        var result = new BackupService(root, Path.Combine(_folder, "AppData")).CreateBackup(zip, BackupCategory.Logs);

        Assert.True(result.Success, result.Error);
        using var archive = System.IO.Compression.ZipFile.OpenRead(zip);
        var names = archive.Entries.Select(e => e.FullName.Replace('\\', '/')).ToList();
        Assert.Contains("Logs/Nets/current-net.json", names);
        Assert.Contains(names, n => n.StartsWith("Logs/Nets/History/net_", StringComparison.Ordinal));
    }
}
