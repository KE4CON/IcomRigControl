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
    public const string SetupsFileName = "net-setups.json";
    public const string StationsFileName = "stations.json";

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>The most nets that can be open at once (one window each).</summary>
    public const int MaxOpenNets = 6;

    /// <param name="folder">The Nets folder.</param>
    /// <param name="slot">Which open net this store keeps (1 to <see cref="MaxOpenNets"/>). Slot 1 is
    /// <c>current-net.json</c>, the file part 1 always used, so a net saved before several nets could
    /// be open is still picked up; slot 2 is <c>current-net-2.json</c>, and so on. History and the
    /// member list are shared by every slot.</param>
    public NetSessionStore(string folder, int slot = 1)
    {
        if (slot < 1 || slot > MaxOpenNets)
            throw new ArgumentOutOfRangeException(nameof(slot), slot, $"A net slot is 1 to {MaxOpenNets}.");
        Folder = folder;
        Slot = slot;
    }

    /// <summary>The Nets folder.</summary>
    public string Folder { get; }

    /// <summary>Which open net this store keeps (1 = the first).</summary>
    public int Slot { get; }

    public string CurrentFile => CurrentFileFor(Slot);

    private string CurrentFileFor(int slot)
        => Path.Combine(Folder, slot == 1 ? CurrentFileName : $"current-net-{slot}.json");

    /// <summary>A store for another open net in the same folder.</summary>
    public NetSessionStore ForSlot(int slot) => new(Folder, slot);

    /// <summary>
    /// The slots that hold a net still in progress — a saved file with at least one check-in, or a
    /// file that cannot be read (so its window can say so and set it aside). These are the nets to
    /// put back on screen after the program closed unexpectedly. Never throws.
    /// </summary>
    public IReadOnlyList<int> SlotsInProgress()
    {
        var slots = new List<int>();
        for (int slot = 1; slot <= MaxOpenNets; slot++)
        {
            string file = CurrentFileFor(slot);
            try
            {
                if (!File.Exists(file)) continue;
                var (net, _) = TryRead(file);
                if (net is null || net.CheckIns.Count > 0) slots.Add(slot);
            }
            catch (Exception)
            {
                slots.Add(slot); // unreadable: let its window report it
            }
        }
        return slots;
    }

    /// <summary>
    /// The open slot (other than this one) that holds the same net — same start time and name —
    /// or null. Used to stop one past net being opened in two windows, where closing both would
    /// overwrite one window's check-ins with the other's.
    /// </summary>
    public int? OtherSlotHolding(NetSessionRecord net)
    {
        for (int slot = 1; slot <= MaxOpenNets; slot++)
        {
            if (slot == Slot) continue;
            string file = CurrentFileFor(slot);
            if (!File.Exists(file)) continue;
            var (other, _) = TryRead(file);
            if (other is not null && other.CheckIns.Count > 0 && other.StartedUtc == net.StartedUtc
                && string.Equals(other.NetName, net.NetName, StringComparison.Ordinal))
                return slot;
        }
        return null;
    }
    public string HistoryFolder => Path.Combine(Folder, HistoryFolderName);
    public string MembersFile => Path.Combine(Folder, MembersFileName);
    public string SetupsFile => Path.Combine(Folder, SetupsFileName);
    public string StationsFile => Path.Combine(Folder, StationsFileName);

    /// <summary>
    /// Keeps the address book's corrections (written atomically, the previous copy kept as
    /// <c>stations.json.bak</c>). Shared by every Net Control window. Returns null on success,
    /// otherwise a plain-language error.
    /// </summary>
    public string? SaveStationEdits(IReadOnlyList<NetStationEdit> edits)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            WriteAtomically(StationsFile, JsonSerializer.Serialize(edits, Json), keepBackup: true);
            return null;
        }
        catch (Exception ex)
        {
            return $"Could not save the station address book to {StationsFile}: {ex.Message}";
        }
    }

    /// <summary>
    /// The address book's corrections (empty when there are none). A damaged file is set aside
    /// (never deleted), the <c>.bak</c> copy is tried, and the error says what happened.
    /// </summary>
    public (IReadOnlyList<NetStationEdit> Edits, string? Error) LoadStationEdits()
    {
        if (!File.Exists(StationsFile)) return (Array.Empty<NetStationEdit>(), null);
        try
        {
            var list = JsonSerializer.Deserialize<List<NetStationEdit>>(File.ReadAllText(StationsFile), Json);
            return ((IReadOnlyList<NetStationEdit>?)list ?? Array.Empty<NetStationEdit>(), null);
        }
        catch (Exception ex)
        {
            string kept = SetAside(StationsFile);
            try
            {
                string bak = StationsFile + ".bak";
                if (File.Exists(bak))
                {
                    var older = JsonSerializer.Deserialize<List<NetStationEdit>>(File.ReadAllText(bak), Json);
                    if (older is not null)
                        return (older, $"The station address book was damaged ({ex.Message}); it was kept as {kept} and the copy before the last change was loaded.");
                }
            }
            catch (Exception)
            {
                // fall through: the .bak is damaged too
            }
            return (Array.Empty<NetStationEdit>(), $"The station address book was damaged ({ex.Message}); it was kept as {kept}.");
        }
    }

    /// <summary>Everything the fill-in and the address book know: past nets, the member list and the NCO's corrections.</summary>
    public (IReadOnlyDictionary<string, NetRegular> Stations, string? Error) LoadStations()
    {
        var (members, memberError) = LoadMembers();
        var (edits, editError) = LoadStationEdits();
        return (NetLog.BuildRegulars(LoadAllHistory(), members, edits), editError ?? memberError);
    }

    /// <summary>
    /// Keeps the saved net setups (written atomically, the previous copy kept as
    /// <c>net-setups.json.bak</c>). Shared by every Net Control window. Returns null on success,
    /// otherwise a plain-language error.
    /// </summary>
    public string? SaveSetups(IReadOnlyList<NetSetup> setups)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            WriteAtomically(SetupsFile, JsonSerializer.Serialize(setups, Json), keepBackup: true);
            return null;
        }
        catch (Exception ex)
        {
            return $"Could not save the net setups to {SetupsFile}: {ex.Message}";
        }
    }

    /// <summary>
    /// The saved net setups (empty when there are none). A damaged file is set aside (never
    /// deleted), the <c>.bak</c> copy is tried, and the error says what happened.
    /// </summary>
    public (IReadOnlyList<NetSetup> Setups, string? Error) LoadSetups()
    {
        if (!File.Exists(SetupsFile)) return (Array.Empty<NetSetup>(), null);
        try
        {
            var list = JsonSerializer.Deserialize<List<NetSetup>>(File.ReadAllText(SetupsFile), Json);
            return ((IReadOnlyList<NetSetup>?)list ?? Array.Empty<NetSetup>(), null);
        }
        catch (Exception ex)
        {
            string kept = SetAside(SetupsFile);
            try
            {
                string bak = SetupsFile + ".bak";
                if (File.Exists(bak))
                {
                    var older = JsonSerializer.Deserialize<List<NetSetup>>(File.ReadAllText(bak), Json);
                    if (older is not null)
                        return (older, $"The saved net setups were damaged ({ex.Message}); they were kept as {kept} and the copy before the last change was loaded.");
                }
            }
            catch (Exception)
            {
                // fall through: the .bak is damaged too
            }
            return (Array.Empty<NetSetup>(), $"The saved net setups were damaged ({ex.Message}); they were kept as {kept}.");
        }
    }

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
