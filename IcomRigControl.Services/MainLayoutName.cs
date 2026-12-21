namespace IcomRigControl.Services;

/// <summary>
/// The short name of the main-window view shown on the window itself, so the operator can always tell
/// which layout is on screen (Jim, 2026-12-21: with a light theme the Console layout looked so much like
/// Classic that he thought the switch had not happened). Classic is just "Classic"; Console says whether
/// the theme is light or dark, because that is the first thing the eye sees.
/// </summary>
public static class MainLayoutName
{
    public const string Classic = "Classic";
    public const string LightConsole = "Light Console";
    public const string DarkConsole = "Dark Console";

    /// <summary>True when the chosen layout is Console; anything else means Classic.</summary>
    public static bool IsConsole(string? mainLayout) =>
        string.Equals(mainLayout, "Console", System.StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The name for these settings. Dark follows the same rule as the theme itself: any mode other than
    /// "Light" is dark, and the Night (red) style is always dark whatever the mode says.
    /// </summary>
    public static string Describe(AppSettings settings) =>
        Describe(settings.MainLayout, settings.ThemeStyle, settings.ThemeMode);

    public static string Describe(string? mainLayout, string? themeStyle, string? themeMode)
    {
        if (!IsConsole(mainLayout)) return Classic;
        bool dark = !string.Equals(themeMode, "Light", System.StringComparison.OrdinalIgnoreCase)
                    || string.Equals(themeStyle, "Night", System.StringComparison.OrdinalIgnoreCase);
        return dark ? DarkConsole : LightConsole;
    }
}
