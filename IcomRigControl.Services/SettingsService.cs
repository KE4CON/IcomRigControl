using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace IcomRigControl.Services;

/// <summary>
/// Loads and saves AppSettings. Ordinary settings go to settings.json; properties marked
/// <see cref="SecretAttribute"/> (passwords, API keys, tokens) go to secrets.json in the
/// same folder, which on macOS/Linux only the user can read. Callers still see one
/// AppSettings object. Load never throws — a missing or corrupt file falls back to
/// defaults rather than blocking app startup. Neither file is ever committed to source
/// control (KE4CON Engineering Standard P9; see <see cref="AppPaths"/> for the folder).
/// </summary>
public class SettingsService
{
    private readonly string _filePath;
    private readonly string _secretsPath;

    // IncludeFields is REQUIRED: N1mmDestinations is a List<(string Ip, int Port)> and
    // ValueTuple exposes Ip/Port as public FIELDS (Item1/Item2), which System.Text.Json
    // ignores by default — without this every saved destination round-trips as
    // ("", 0). Serialize and deserialize must use the SAME options.
    private static readonly JsonSerializerOptions JsonOptions =
        new() { WriteIndented = true, IncludeFields = true };

    private static readonly PropertyInfo[] SecretProperties = typeof(AppSettings)
        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
        .Where(p => p.PropertyType == typeof(string) && p.GetCustomAttribute<SecretAttribute>() is not null)
        .ToArray();

    /// <summary>The names of the settings kept in secrets.json.</summary>
    public static IReadOnlyList<string> SecretNames { get; } = SecretProperties.Select(p => p.Name).ToArray();

    /// <param name="filePath">The settings.json path. secrets.json goes beside it; a file
    /// with another name (tests) gets "&lt;name&gt;.secrets.json" so two never share one.</param>
    public SettingsService(string filePath)
    {
        _filePath = filePath;
        string dir = Path.GetDirectoryName(filePath) ?? "";
        string name = Path.GetFileName(filePath);
        _secretsPath = string.Equals(name, AppPaths.SettingsFileName, StringComparison.OrdinalIgnoreCase)
            ? Path.Combine(dir, AppPaths.SecretsFileName)
            : Path.Combine(dir, Path.GetFileNameWithoutExtension(name) + ".secrets.json");
    }

    public string SecretsPath => _secretsPath;

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                var fresh = new AppSettings();
                ApplySecrets(fresh, ReadSecrets());
                return fresh;
            }

            var json = File.ReadAllText(_filePath);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();

            // A settings.json that still holds secrets is an older file (from before
            // secrets.json, or restored from an older backup): its values win, and they
            // are moved into secrets.json now. Otherwise secrets come from secrets.json.
            if (SecretProperties.Any(p => !string.IsNullOrEmpty((string?)p.GetValue(settings))))
            {
                try { Save(settings); } catch { /* moved on the next successful save */ }
            }
            else
            {
                ApplySecrets(settings, ReadSecrets());
            }
            return settings;
        }
        catch
        {
            // Corrupt file, permissions issue, etc. — never block startup,
            // just fall back to defaults.
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        // Secrets first, so a failure part-way never leaves them only in a stripped file.
        var secrets = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var p in SecretProperties)
        {
            string? value = (string?)p.GetValue(settings);
            if (!string.IsNullOrEmpty(value)) secrets[p.Name] = value;
        }
        WriteFile(_secretsPath, JsonSerializer.Serialize(secrets, JsonOptions), ownerOnly: true);

        var node = JsonSerializer.SerializeToNode(settings, JsonOptions)!.AsObject();
        foreach (var p in SecretProperties) node.Remove(p.Name);
        WriteFile(_filePath, node.ToJsonString(JsonOptions), ownerOnly: false);
    }

    /// <summary>
    /// One-time move from the old location (Documents/IcomRigControl/settings.json) to the
    /// app-data folder. Runs only when the new folder has no settings.json and the old file
    /// exists. The settings are written in the new place (secrets split out), read back and
    /// compared, and only then is the old file — which held passwords in a folder the cloud
    /// may sync — deleted; a short note is left in its place saying where settings went.
    /// Never throws: returns a sentence for the log, or null when there was nothing to do.
    /// </summary>
    public static string? MoveFromOldFolder(string oldFolder, string newSettingsFile)
    {
        string oldFile = Path.Combine(oldFolder, AppPaths.SettingsFileName);
        try
        {
            if (File.Exists(newSettingsFile) || !File.Exists(oldFile)) return null;

            var json = File.ReadAllText(oldFile);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
            if (settings is null) return $"Settings were not moved: {oldFile} could not be read.";

            var target = new SettingsService(newSettingsFile);
            target.Save(settings);

            string expected = JsonSerializer.Serialize(settings, JsonOptions);
            string actual = JsonSerializer.Serialize(target.Load(), JsonOptions);
            if (expected != actual)
                return $"Settings were copied to {newSettingsFile}, but the copy did not match; the old file was kept.";

            File.Delete(oldFile);
            File.WriteAllText(Path.Combine(oldFolder, MovedNoteFileName),
                "IcomRigControl's settings now live in " + Path.GetDirectoryName(newSettingsFile) + Environment.NewLine +
                "(settings.json, and secrets.json for passwords and keys), not in this Documents folder," + Environment.NewLine +
                "so cloud folder syncing (OneDrive, iCloud Drive) no longer copies your passwords." + Environment.NewLine +
                "Moved " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ". Your logs and recordings stay in this folder." + Environment.NewLine);
            return $"Settings moved from {oldFile} to {newSettingsFile}.";
        }
        catch (Exception ex)
        {
            return $"Settings were not moved from {oldFile}: {ex.Message}";
        }
    }

    /// <summary>The note left in the old folder after <see cref="MoveFromOldFolder"/>.</summary>
    public const string MovedNoteFileName = "settings-moved.txt";

    private Dictionary<string, string> ReadSecrets()
    {
        try
        {
            if (!File.Exists(_secretsPath)) return new();
            return JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(_secretsPath), JsonOptions) ?? new();
        }
        catch
        {
            return new();
        }
    }

    private static void ApplySecrets(AppSettings settings, Dictionary<string, string> secrets)
    {
        foreach (var p in SecretProperties)
            if (secrets.TryGetValue(p.Name, out var value) && value is not null) p.SetValue(settings, value);
    }

    private const UnixFileMode OwnerReadWrite = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    // Write beside the target and move into place, so a crash never leaves half a file.
    // The secrets file is created owner-only on macOS/Linux before any secret is written to it.
    private static void WriteFile(string path, string text, bool ownerOnly)
    {
        string tmp = path + ".tmp";
        if (ownerOnly && !OperatingSystem.IsWindows())
        {
            using (File.Create(tmp)) { }
            File.SetUnixFileMode(tmp, OwnerReadWrite);
        }
        File.WriteAllText(tmp, text);
        File.Move(tmp, path, overwrite: true);
    }
}
