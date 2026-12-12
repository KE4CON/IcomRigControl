using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace IcomRigControl.Services;

/// <summary>
/// The kinds of data a backup can carry. A backup is a single ordinary ZIP file,
/// so it can be copied to a USB stick, another PC, or cloud storage and restored
/// on any machine running IcomRigControl. This is the operator's own backup-of-record
/// discipline (see CLAUDE.md) applied to the program itself.
/// </summary>
[Flags]
public enum BackupCategory
{
    None = 0,

    /// <summary>settings.json and secrets.json (from the settings folder). NOTE: secrets.json
    /// holds saved passwords/tokens (QRZ/HamQTH, the remote auth token, etc.), and a
    /// settings.json from an older version held them too, so a backup that includes
    /// Settings should be treated as sensitive — don't post it publicly.</summary>
    Settings = 1,

    /// <summary>The Logs folder: your ADIF QSO logs, the activity CSVs, and ADIF exports.
    /// This is the backup-of-record data that matters most.</summary>
    Logs = 2,

    /// <summary>Reference/support files you've imported or downloaded: the editable
    /// contest catalog, the DXCC country file, the Super-Check-Partial master list,
    /// and cached satellite TLEs.</summary>
    ReferenceData = 4,

    /// <summary>The Decoded folder: saved CW/RTTY/PSK decode text files.</summary>
    Decoded = 8,

    /// <summary>The Recordings and QsoAudio folders: Band-DVR WAVs and per-QSO audio
    /// clips. These can be very large, so they are OFF by default.</summary>
    Audio = 16,

    /// <summary>Everything (including the large Audio folders).</summary>
    All = Settings | Logs | ReferenceData | Decoded | Audio
}

/// <summary>Outcome of a backup or restore. Never thrown — returned so the UI can
/// report cleanly. <see cref="Success"/> is false only when the whole operation
/// failed (bad path, unreadable zip); a per-file problem is a <see cref="Warnings"/>
/// entry, not a failure.</summary>
public record BackupResult(
    bool Success,
    int FileCount,
    long TotalBytes,
    IReadOnlyList<string> Warnings,
    string? Error);

/// <summary>What an existing backup file contains, read without extracting anything,
/// so the restore window can show the operator what they're about to restore.</summary>
public record BackupManifest(
    string? CreatedByVersion,
    DateTime? CreatedUtc,
    BackupCategory CategoriesPresent,
    int FileCount,
    long TotalBytes);

/// <summary>
/// Creates and restores IcomRigControl backups. A backup is a ZIP of selected
/// sub-trees of the IcomRigControl data folder (normally Documents/IcomRigControl).
/// Pure filesystem work (Layer 3) — no radio layers, so it is fully unit-testable by
/// pointing <see cref="BackupService"/> at a temporary root.
/// </summary>
public class BackupService
{
    // Entry name of the small JSON description written into every backup zip.
    private const string ManifestEntryName = "icomrigcontrol-backup.json";

    private readonly string _root;
    private readonly string _settingsRoot;

    /// <param name="rootFolder">The IcomRigControl data folder — normally
    /// Documents/IcomRigControl. Backups capture paths relative to this folder and
    /// restores extract back into it.</param>
    /// <param name="settingsFolder">Where settings.json and secrets.json live (the app-data
    /// folder, <see cref="AppPaths.SettingsFolder"/>). They sit at the top of the ZIP, as
    /// settings.json always has, so older backups restore into the right place. Null =
    /// the data folder (how versions before the move kept them).</param>
    public BackupService(string rootFolder, string? settingsFolder = null)
    {
        _root = rootFolder;
        _settingsRoot = settingsFolder ?? rootFolder;
    }

    // The folder a category's files are read from and restored to.
    private string RootFor(BackupCategory category) =>
        category == BackupCategory.Settings ? _settingsRoot : _root;

    // The relative files/folders that make up each category, under the data root.
    // A trailing '/' marks a folder (captured recursively); anything else is a single file.
    private static readonly IReadOnlyDictionary<BackupCategory, string[]> CategoryEntries =
        new Dictionary<BackupCategory, string[]>
        {
            [BackupCategory.Settings] = new[] { AppPaths.SettingsFileName, AppPaths.SecretsFileName },
            [BackupCategory.Logs] = new[] { "Logs/" },
            [BackupCategory.ReferenceData] = new[] { "contests.json", "cty.dat", "MASTER.SCP", "tle/" },
            [BackupCategory.Decoded] = new[] { "Decoded/" },
            [BackupCategory.Audio] = new[] { "Recordings/", "QsoAudio/" },
        };

    /// <summary>The categories, in display order, with a short label and whether they
    /// are included by default. Shared by the UI so the window and a backup agree.</summary>
    public static IReadOnlyList<(BackupCategory Category, string Label, bool OnByDefault)> AllCategories { get; } =
        new[]
        {
            (BackupCategory.Settings, "Settings (settings.json, and secrets.json with your saved passwords)", true),
            (BackupCategory.Logs, "QSO logs and activity CSVs (the Logs folder)", true),
            (BackupCategory.ReferenceData, "Reference files (contest list, DXCC file, SCP, TLEs)", true),
            (BackupCategory.Decoded, "Saved decode text (the Decoded folder)", true),
            (BackupCategory.Audio, "Recorded audio (Band DVR + per-QSO clips — large)", false),
        };

    /// <summary>The default set written when the operator hasn't changed the toggles:
    /// everything except the large Audio folders.</summary>
    public static BackupCategory DefaultCategories =>
        BackupCategory.Settings | BackupCategory.Logs | BackupCategory.ReferenceData | BackupCategory.Decoded;

    /// <summary>Writes a backup ZIP at <paramref name="destinationZipPath"/> holding the
    /// selected <paramref name="categories"/>. Overwrites the destination if it exists.</summary>
    public BackupResult CreateBackup(string destinationZipPath, BackupCategory categories)
    {
        var warnings = new List<string>();
        int fileCount = 0;
        long totalBytes = 0;

        try
        {
            var destDir = Path.GetDirectoryName(destinationZipPath);
            if (!string.IsNullOrEmpty(destDir))
                Directory.CreateDirectory(destDir);

            // Build to a temp file, then move into place, so a failure never leaves a
            // half-written backup where a good one used to be.
            var tempPath = destinationZipPath + ".tmp";
            if (File.Exists(tempPath)) File.Delete(tempPath);

            using (var zip = ZipFile.Open(tempPath, ZipArchiveMode.Create))
            {
                foreach (var (category, _, _) in AllCategories)
                {
                    if ((categories & category) == 0) continue;

                    var root = RootFor(category);
                    foreach (var relEntry in CategoryEntries[category])
                    {
                        if (relEntry.EndsWith('/'))
                        {
                            var dirRel = relEntry.TrimEnd('/');
                            var dirFull = Path.Combine(root, dirRel);
                            if (!Directory.Exists(dirFull)) continue;

                            foreach (var file in Directory.EnumerateFiles(dirFull, "*", SearchOption.AllDirectories))
                            {
                                var rel = ToEntryName(Path.GetRelativePath(root, file));
                                if (TryAddFile(zip, file, rel, warnings, ref totalBytes))
                                    fileCount++;
                            }
                        }
                        else
                        {
                            var fileFull = Path.Combine(root, relEntry);
                            if (!File.Exists(fileFull)) continue;
                            if (TryAddFile(zip, fileFull, ToEntryName(relEntry), warnings, ref totalBytes))
                                fileCount++;
                        }
                    }
                }

                WriteManifest(zip, categories, fileCount, totalBytes);
            }

            if (fileCount == 0)
                warnings.Add("Nothing was found to back up for the selected categories — the backup is empty.");

            if (File.Exists(destinationZipPath)) File.Delete(destinationZipPath);
            File.Move(tempPath, destinationZipPath);

            return new BackupResult(true, fileCount, totalBytes, warnings, null);
        }
        catch (Exception ex)
        {
            return new BackupResult(false, fileCount, totalBytes, warnings, ex.Message);
        }
    }

    /// <summary>Restores the selected <paramref name="categories"/> from a backup ZIP into
    /// the data root. When <paramref name="overwriteExisting"/> is false, a file that
    /// already exists is left untouched and noted as a warning (safe merge); when true,
    /// existing files are replaced.</summary>
    public BackupResult RestoreBackup(string sourceZipPath, BackupCategory categories, bool overwriteExisting)
    {
        var warnings = new List<string>();
        int fileCount = 0;
        long totalBytes = 0;

        try
        {
            if (!File.Exists(sourceZipPath))
                return new BackupResult(false, 0, 0, warnings, "The backup file does not exist.");

            Directory.CreateDirectory(_root);

            using var zip = ZipFile.OpenRead(sourceZipPath);
            foreach (var entry in zip.Entries)
            {
                // Skip directory placeholder entries and our own manifest.
                if (entry.FullName.EndsWith('/') || entry.Length == 0 && entry.Name.Length == 0) continue;
                if (string.Equals(entry.FullName, ManifestEntryName, StringComparison.OrdinalIgnoreCase)) continue;

                var category = CategoryOf(entry.FullName);
                if (category == BackupCategory.None)
                {
                    warnings.Add($"Skipped an unrecognized item in the backup: {entry.FullName}");
                    continue;
                }
                if ((categories & category) == 0) continue;

                // Zip-slip guard: never let a crafted entry write outside its root.
                var root = RootFor(category);
                Directory.CreateDirectory(root);
                var rootFull = Path.GetFullPath(root);
                var targetFull = Path.GetFullPath(Path.Combine(root, entry.FullName));
                if (!targetFull.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase))
                {
                    warnings.Add($"Skipped an unsafe path in the backup: {entry.FullName}");
                    continue;
                }

                if (File.Exists(targetFull) && !overwriteExisting)
                {
                    warnings.Add($"Kept your existing file (not overwritten): {entry.FullName}");
                    continue;
                }

                var targetDir = Path.GetDirectoryName(targetFull);
                if (!string.IsNullOrEmpty(targetDir)) Directory.CreateDirectory(targetDir);

                entry.ExtractToFile(targetFull, overwrite: true);
                fileCount++;
                totalBytes += entry.Length;
            }

            if (fileCount == 0 && warnings.Count == 0)
                warnings.Add("Nothing in the backup matched the selected categories.");

            return new BackupResult(true, fileCount, totalBytes, warnings, null);
        }
        catch (InvalidDataException)
        {
            return new BackupResult(false, fileCount, totalBytes, warnings,
                "That file is not a valid IcomRigControl backup (it could not be opened as a ZIP).");
        }
        catch (Exception ex)
        {
            return new BackupResult(false, fileCount, totalBytes, warnings, ex.Message);
        }
    }

    /// <summary>Reads a backup's contents (categories present, file count, size, and the
    /// manifest if present) without extracting anything. Returns null if the file can't be
    /// read as a backup.</summary>
    public BackupManifest? InspectBackup(string sourceZipPath)
    {
        try
        {
            if (!File.Exists(sourceZipPath)) return null;

            using var zip = ZipFile.OpenRead(sourceZipPath);

            string? version = null;
            DateTime? createdUtc = null;
            var manifestEntry = zip.GetEntry(ManifestEntryName);
            if (manifestEntry != null)
            {
                try
                {
                    using var stream = manifestEntry.Open();
                    using var reader = new StreamReader(stream);
                    var doc = JsonDocument.Parse(reader.ReadToEnd());
                    if (doc.RootElement.TryGetProperty("createdByVersion", out var v)) version = v.GetString();
                    if (doc.RootElement.TryGetProperty("createdUtc", out var c) && c.TryGetDateTime(out var dt))
                        createdUtc = dt;
                }
                catch { /* manifest is a convenience; a bad one isn't fatal */ }
            }

            var present = BackupCategory.None;
            int fileCount = 0;
            long totalBytes = 0;
            foreach (var entry in zip.Entries)
            {
                if (entry.FullName.EndsWith('/')) continue;
                if (string.Equals(entry.FullName, ManifestEntryName, StringComparison.OrdinalIgnoreCase)) continue;
                var cat = CategoryOf(entry.FullName);
                if (cat == BackupCategory.None) continue;
                present |= cat;
                fileCount++;
                totalBytes += entry.Length;
            }

            return new BackupManifest(version, createdUtc, present, fileCount, totalBytes);
        }
        catch
        {
            return null;
        }
    }

    // Which category a zip entry path belongs to (by its leading path segment), or None
    // if it isn't something this app knows how to restore.
    private static BackupCategory CategoryOf(string entryPath)
    {
        var p = entryPath.Replace('\\', '/');
        var top = p.Contains('/') ? p[..p.IndexOf('/')] : p;

        if (top.Equals(AppPaths.SettingsFileName, StringComparison.OrdinalIgnoreCase)
            || top.Equals(AppPaths.SecretsFileName, StringComparison.OrdinalIgnoreCase)) return BackupCategory.Settings;
        if (top.Equals("Logs", StringComparison.OrdinalIgnoreCase)) return BackupCategory.Logs;
        if (top.Equals("Decoded", StringComparison.OrdinalIgnoreCase)) return BackupCategory.Decoded;
        if (top.Equals("Recordings", StringComparison.OrdinalIgnoreCase)
            || top.Equals("QsoAudio", StringComparison.OrdinalIgnoreCase)) return BackupCategory.Audio;
        if (top.Equals("contests.json", StringComparison.OrdinalIgnoreCase)
            || top.Equals("cty.dat", StringComparison.OrdinalIgnoreCase)
            || top.Equals("MASTER.SCP", StringComparison.OrdinalIgnoreCase)
            || top.Equals("tle", StringComparison.OrdinalIgnoreCase)) return BackupCategory.ReferenceData;

        return BackupCategory.None;
    }

    private static string ToEntryName(string relativePath) => relativePath.Replace('\\', '/');

    private static bool TryAddFile(ZipArchive zip, string fullPath, string entryName,
        List<string> warnings, ref long totalBytes)
    {
        try
        {
            var info = new FileInfo(fullPath);
            zip.CreateEntryFromFile(fullPath, entryName, CompressionLevel.Optimal);
            totalBytes += info.Length;
            return true;
        }
        catch (Exception ex)
        {
            // A locked or unreadable file shouldn't abort the whole backup.
            warnings.Add($"Could not back up {entryName}: {ex.Message}");
            return false;
        }
    }

    private static void WriteManifest(ZipArchive zip, BackupCategory categories, int fileCount, long totalBytes)
    {
        var version = typeof(BackupService).Assembly.GetName().Version?.ToString() ?? "unknown";
        var json = JsonSerializer.Serialize(new
        {
            createdByVersion = version,
            createdUtc = DateTime.UtcNow,
            categories = categories.ToString(),
            fileCount,
            totalBytes
        }, new JsonSerializerOptions { WriteIndented = true });

        var entry = zip.CreateEntry(ManifestEntryName, CompressionLevel.Optimal);
        using var stream = entry.Open();
        var bytes = Encoding.UTF8.GetBytes(json);
        stream.Write(bytes, 0, bytes.Length);
    }
}
