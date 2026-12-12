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

    /// <summary>The per-user settings folder (settings.json and secrets.json).</summary>
    public static string SettingsFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.Create),
        FolderName);

    /// <summary>The data folder: logs, recordings, decodes, reference files (Documents/IcomRigControl).</summary>
    public static string DataFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), FolderName);

    public static string SettingsFile => Path.Combine(SettingsFolder, SettingsFileName);
}
