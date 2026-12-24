using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace IcomRigControl.Services;

/// <summary>
/// Everything needed to put a net back on screen exactly as it was: the net's header, when
/// it started, and every check-in. This is what <see cref="NetSessionStore"/> writes to disk
/// after every change, so an unexpected close (crash, power cut, laptop battery) cannot lose
/// a net in progress. <see cref="ClosedUtc"/> is set when the net is moved to history.
/// </summary>
public record NetSessionRecord(
    string NetName,
    string NetControlCall,
    long FrequencyHz,
    DateTime StartedUtc,
    IReadOnlyList<NetCheckIn> CheckIns,
    DateTime? ClosedUtc = null,
    int FormatVersion = NetSessionStore.CurrentFormatVersion);

/// <summary>One finished net in the history list: where its file is and a one-line description.</summary>
public record PastNet(string FilePath, string NetName, DateTime StartedUtc, int CheckInCount)
{
    /// <summary>What the history picker shows, e.g. "2026-12-23 0100 UTC · Tuesday Night ARES Net · 12 check-ins".</summary>
    public string Label =>
        $"{StartedUtc.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture)} UTC · " +
        $"{(string.IsNullOrWhiteSpace(NetName) ? "(unnamed net)" : NetName)} · " +
        $"{CheckInCount} check-in{(CheckInCount == 1 ? "" : "s")}";
}

/// <summary>
/// Keeps the Net Control roster on disk (backup-of-record, standard P4/P6):
/// <list type="bullet">
/// <item><c>current-net.json</c> — the net in progress, rewritten after every change. The write
/// goes to a temporary file first and then replaces the old one, and the previous copy is kept as
/// <c>current-net.json.bak</c>, so a crash in the middle of a write never leaves a half file.</item>
/// <item><c>History/*.json</c> — finished nets, one file each, newest first in <see cref="ListHistory"/>.</item>
/// </list>
/// The folder is normally Documents/IcomRigControl/Logs/Nets, inside the Logs folder so the
/// existing backup/restore (Logs category) carries nets too. Nothing here throws to the caller:
/// every method returns a result and a plain-language error message instead.
/// </summary>
public sealed class NetSessionStore
{
    public const int CurrentFormatVersion = 1;
    public const string CurrentFileName = "current-net.json";
    public const string HistoryFolderName = "History";
    public const string MembersFileName = "members.json";

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public NetSessionStore(string folder)
    {
        Folder = folder;
    }

    /// <summary>The Nets folder.</summary>
    public string Folder { get; }

    public string CurrentFile => Path.Combine(Folder, CurrentFileName);
    public string HistoryFolder => Path.Combine(Folder, HistoryFolderName);
    public string MembersFile => Path.Combine(Folder, MembersFileName);

    /// <summary>
    /// Writes the net in progress. Returns null on success, otherwise a plain-language error
    /// (the caller shows it; the roster on screen is untouched either way).
    /// </summary>
    public string? SaveCurrent(NetSessionRecord net)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            WriteAtomically(CurrentFile, JsonSerializer.Serialize(net, Json), keepBackup: true);
            return null;
        }
        catch (Exception ex)
        {
            return $"Could not save the net to {CurrentFile}: {ex.Message}";
        }
    }

    /// <summary>
    /// Reads the net in progress, if one was left on disk. A damaged file is renamed to
    /// <c>.damaged-…</c> (never deleted) and the <c>.bak</c> copy is tried instead.
    /// </summary>
    public (NetSessionRecord? Net, string? Error) LoadCurrent()
    {
        if (!File.Exists(CurrentFile))
            return (null, null);

        var (net, error) = TryRead(CurrentFile);
        if (net is not null)
            return (net, null);

        string kept = SetAside(CurrentFile);
        string bak = CurrentFile + ".bak";
        if (File.Exists(bak))
        {
            var (older, _) = TryRead(bak);
            if (older is not null)
                return (older, $"The saved net file was damaged ({error}); it was kept as {kept} and the copy before the last change was loaded.");
        }
        return (null, $"The saved net file was damaged ({error}); it was kept as {kept}.");
    }

    /// <summary>
    /// Moves a net into the history folder (stamping <see cref="NetSessionRecord.ClosedUtc"/>) and
    /// removes the in-progress file. A net with no check-ins is not worth keeping and is simply
    /// cleared. Returns null on success, otherwise a plain-language error — and on error the
    /// in-progress file is left in place so nothing is lost.
    /// </summary>
    public string? Archive(NetSessionRecord net, DateTime closedUtc)
    {
        try
        {
            if (net.CheckIns.Count > 0)
            {
                Directory.CreateDirectory(HistoryFolder);
                var closed = net with { ClosedUtc = closedUtc };
                WriteAtomically(HistoryPathFor(net), JsonSerializer.Serialize(closed, Json), keepBackup: false);
            }
            ClearCurrent();
            return null;
        }
        catch (Exception ex)
        {
            return $"Could not move the net into history: {ex.Message}";
        }
    }

    /// <summary>Removes the in-progress file and its backup (used after a successful archive).</summary>
    private void ClearCurrent()
    {
        if (File.Exists(CurrentFile)) File.Delete(CurrentFile);
        if (File.Exists(CurrentFile + ".bak")) File.Delete(CurrentFile + ".bak");
    }

    /// <summary>Finished nets, newest first. Files that cannot be read are skipped.</summary>
    public IReadOnlyList<PastNet> ListHistory()
    {
        var list = new List<PastNet>();
        try
        {
            if (!Directory.Exists(HistoryFolder))
                return list;
            foreach (string file in Directory.GetFiles(HistoryFolder, "*.json"))
            {
                var (net, _) = TryRead(file);
                if (net is not null)
                    list.Add(new PastNet(file, net.NetName, net.StartedUtc, net.CheckIns.Count));
            }
        }
        catch (Exception)
        {
            // A folder we cannot list is the same as an empty history; the caller shows an empty picker.
        }
        return list.OrderByDescending(p => p.StartedUtc).ThenBy(p => p.FilePath, StringComparer.Ordinal).ToList();
    }

    /// <summary>Reads one finished net from history.</summary>
    public (NetSessionRecord? Net, string? Error) LoadPast(PastNet past) => TryRead(past.FilePath);

    /// <summary>
    /// Every finished net that can be read, oldest first — what the "regulars" lookup is built
    /// from. Files that cannot be read are skipped (they are still listed nowhere, same as
    /// <see cref="ListHistory"/>).
    /// </summary>
    public IReadOnlyList<NetSessionRecord> LoadAllHistory()
    {
        var list = new List<NetSessionRecord>();
        foreach (PastNet p in ListHistory())
        {
            var (net, _) = TryRead(p.FilePath);
            if (net is not null) list.Add(net);
        }
        return list.OrderBy(n => n.StartedUtc).ToList();
    }

    /// <summary>
    /// Keeps the member list the NCO loaded (written atomically, the previous copy kept as
    /// <c>members.json.bak</c>). Returns null on success, otherwise a plain-language error.
    /// </summary>
    public string? SaveMembers(IReadOnlyList<NetRegular> members)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            WriteAtomically(MembersFile, JsonSerializer.Serialize(members, Json), keepBackup: true);
            return null;
        }
        catch (Exception ex)
        {
            return $"Could not save the member list to {MembersFile}: {ex.Message}";
        }
    }

    /// <summary>The saved member list (empty when there is none). A damaged file gives an error and an empty list.</summary>
    public (IReadOnlyList<NetRegular> Members, string? Error) LoadMembers()
    {
        try
        {
            if (!File.Exists(MembersFile)) return (Array.Empty<NetRegular>(), null);
            var list = JsonSerializer.Deserialize<List<NetRegular>>(File.ReadAllText(MembersFile), Json);
            return ((IReadOnlyList<NetRegular>?)list ?? Array.Empty<NetRegular>(), null);
        }
        catch (Exception ex)
        {
            return (Array.Empty<NetRegular>(), $"The member list could not be read ({ex.Message}); fill-in from it is off until it is loaded again.");
        }
    }

    /// <summary>
    /// The history file name for a net: its start time and a safe version of its name, e.g.
    /// <c>net_20261223_0100_Tuesday_Night_ARES_Net.json</c>. The same net always maps to the
    /// same file, so reopening a past net and closing it again updates that file rather than
    /// making a second copy.
    /// </summary>
    public string HistoryPathFor(NetSessionRecord net)
    {
        string name = string.IsNullOrWhiteSpace(net.NetName) ? "net" : net.NetName.Trim();
        string safe = new(name.Select(ch => char.IsLetterOrDigit(ch) ? ch : '_').ToArray());
        if (safe.Length > 60) safe = safe[..60];
        string stamp = net.StartedUtc.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
        return Path.Combine(HistoryFolder, $"net_{stamp}_{safe}.json");
    }

    private static (NetSessionRecord? Net, string? Error) TryRead(string path)
    {
        try
        {
            var net = JsonSerializer.Deserialize<NetSessionRecord>(File.ReadAllText(path), Json);
            if (net is null)
                return (null, "the file is empty");
            if (net.FormatVersion > CurrentFormatVersion)
                return (null, $"it was written by a newer version of IcomRigControl (format {net.FormatVersion})");
            // Older or hand-edited files may omit the list; treat that as an empty roster.
            return (net with { CheckIns = net.CheckIns ?? Array.Empty<NetCheckIn>() }, null);
        }
        catch (Exception ex)
        {
            return (null, ex.Message);
        }
    }

    /// <summary>Renames a damaged file out of the way (never deletes it) and returns its new name.</summary>
    private static string SetAside(string path)
    {
        string target = $"{path}.damaged-{DateTime.UtcNow.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture)}";
        try
        {
            File.Move(path, target, overwrite: true);
            return target;
        }
        catch (Exception)
        {
            return path;
        }
    }

    /// <summary>
    /// Writes to <c>path.tmp</c>, then swaps it into place. With <paramref name="keepBackup"/>
    /// the old file becomes <c>path.bak</c> first, so there is always one good copy on disk.
    /// </summary>
    private static void WriteAtomically(string path, string content, bool keepBackup)
    {
        string tmp = path + ".tmp";
        File.WriteAllText(tmp, content);
        if (keepBackup && File.Exists(path))
            File.Copy(path, path + ".bak", overwrite: true);
        File.Move(tmp, path, overwrite: true);
    }
}
