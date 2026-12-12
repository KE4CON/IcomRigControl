using System.Reflection;

namespace IcomRigControl.Services;

/// <summary>
/// The program's name, copyright, license and web addresses, in one place, for the Help menu and the
/// About window (KE4CON Engineering Standard 1.3.1, DOCUMENTATION.md "Help menu — every program").
/// </summary>
public static class AppInfo
{
    public const string ProductName = "IcomRigControl";

    public const string Copyright = "Copyright © 2026 James Rospopo, KE4CON";

    /// <summary>The always-current web manual (every guide, searchable, PDFs to download), published from
    /// docs/ by .github/workflows/pages.yml on every push to main.</summary>
    public const string ManualUrl = "https://ke4con.github.io/IcomRigControl/";

    /// <summary>The Change Log section of the web manual (the reader gives it the anchor "cl-1").</summary>
    public const string WhatsNewUrl = ManualUrl + "#cl-1";

    public const string SourceUrl = "https://github.com/KE4CON/IcomRigControl";

    public const string LicenseUrl = "https://www.gnu.org/licenses/gpl-3.0.html";

    public const string LicenseNotice =
        "IcomRigControl is free software: you can redistribute it and/or modify it under the terms of the " +
        "GNU General Public License, version 3 or (at your option) any later version. It comes with " +
        "ABSOLUTELY NO WARRANTY. The full license is in the LICENSE file installed with the program and at " +
        LicenseUrl + ". Source code: " + SourceUrl + ".";

    /// <summary>The version from the program's assembly ("1.2.3"; build metadata after '+' dropped).</summary>
    public static string Version(Assembly? assembly = null)
    {
        var asm = assembly ?? Assembly.GetEntryAssembly() ?? typeof(AppInfo).Assembly;
        string? info = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(info)) return info.Split('+')[0];
        return asm.GetName().Version?.ToString(3) ?? "0.0.0";
    }

    public static string NameAndVersion(Assembly? assembly = null) => $"{ProductName} {Version(assembly)}";
}
