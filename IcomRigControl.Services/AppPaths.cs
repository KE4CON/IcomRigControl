namespace IcomRigControl.Services;

/// <summary>
/// Marks an <see cref="AppSettings"/> property as a secret (a password, API key or access
/// token). <see cref="SettingsService"/> saves secrets in secrets.json, not settings.json.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class SecretAttribute : Attribute;

/// <summary>
/// Where IcomRigControl keeps its settings. Settings and secrets live in the operating
/// system's per-user app-data folder (KE4CON Engineering Standard, STACK-DOTNET), NOT in
/// Documents, which OneDrive (Windows) or iCloud Drive (macOS) can sync to the cloud:
/// .NET's ApplicationData folder: Windows <c>%APPDATA%\IcomRigControl</c>; macOS
/// <c>~/Library/Application Support/IcomRigControl</c>; Linux <c>~/.config/IcomRigControl</c>
/// (Microsoft Learn, "GetFolderPath behavior on Unix", .NET 8+; same in the .NET MAUI
/// special-folders table). Logs, recordings and other data the operator works with
/// stay in <see cref="DataFolder"/> (Documents/IcomRigControl).
/// </summary>
public static class AppPaths
{
    public const string FolderName = "IcomRigControl";
    public const string SettingsFileName = "settings.json";
    public const string SecretsFileName = "secrets.json";

    // Set only while the picture-taking tool runs (see RedirectTo); null in normal use.
    private static string? _throwawayRoot;

    /// <summary>True while every folder below is inside a throw-away folder instead of the operator's own.</summary>
    public static bool IsRedirected => _throwawayRoot is not null;

    /// <summary>
    /// Points every folder this class hands out at <paramref name="root"/>, so nothing the program does can
    /// read or change the operator's settings, passwords, logs or recordings. The picture-taking tool
    /// (<c>--capture-shots</c>) calls it before the program starts: with no settings file there, the program
    /// also starts in Demo mode, never on a real radio. Throws if the folders cannot be made, so the caller
    /// stops instead of running on the real ones. Dispose the result to go back to the real folders.
    /// This is why no other class may ask the operating system for a personal folder (AppPathsTests checks).
    /// </summary>
    public static IDisposable RedirectTo(string root)
    {
        if (IsRedirected) throw new InvalidOperationException("The program's folders are already redirected.");
        string full = Path.GetFullPath(root);
        foreach (string sub in new[] { "Documents", "AppData", "LocalAppData", "Home" })
            Directory.CreateDirectory(Path.Combine(full, sub));
        _throwawayRoot = full;
        return new Redirection();
    }

    private sealed class Redirection : IDisposable
    {
        public void Dispose() => _throwawayRoot = null;
    }

    /// <summary>The per-user settings folder (settings.json and secrets.json).</summary>
    public static string SettingsFolder => Path.Combine(
        _throwawayRoot is { } root
            ? Path.Combine(root, "AppData")
            : Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.Create),
        FolderName);

    /// <summary>The data folder: logs, recordings, decodes, reference files (Documents/IcomRigControl).</summary>
    public static string DataFolder => Path.Combine(
        _throwawayRoot is { } root
            ? Path.Combine(root, "Documents")
            : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        FolderName);

    /// <summary>The user's home folder, for finding other programs' settings (WSJT-X, Pat).</summary>
    public static string HomeFolder => _throwawayRoot is { } root
        ? Path.Combine(root, "Home")
        : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    /// <summary>Windows' local app-data folder, for finding other programs' settings (WSJT-X, Pat).</summary>
    public static string LocalAppDataFolder => _throwawayRoot is { } root
        ? Path.Combine(root, "LocalAppData")
        : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

    public static string SettingsFile => Path.Combine(SettingsFolder, SettingsFileName);
}
