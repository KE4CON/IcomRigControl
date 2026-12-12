using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using IcomRigControl.Services;

namespace IcomRigControl.UI.Theming;

/// <summary>
/// The single owner of the app's look. Given a style, a light/dark mode, and a
/// named accent color, it computes a palette and writes it into the
/// Application's resource dictionary under well-known keys (Theme*). Every
/// window references those keys via {DynamicResource ...}, so changing the
/// theme re-skins the whole app live — no restart, one place to change.
///
/// Layer note (CLAUDE.md): this lives in the UI layer because it touches
/// Avalonia resources. It is driven by three plain strings on AppSettings
/// (ThemeStyle / ThemeMode / AccentColor), so the Services layer stays UI-free.
/// </summary>
public static class ThemeManager
{
    // The named accents the Settings picker offers (name → hex).
    public static readonly (string Name, string Hex)[] Accents =
    {
        ("Cyan",   "#22d3ee"),
        ("Blue",   "#3b82f6"),
        ("Teal",   "#14b8a6"),
        ("Green",  "#22c55e"),
        ("Lime",   "#84cc16"),
        ("Amber",  "#f5b324"),
        ("Orange", "#f97316"),
        ("Red",    "#ef4444"),
        ("Pink",   "#ec4899"),
        ("Purple", "#c678ff"),
    };

    // The styles the Settings picker offers (internal key → friendly label).
    public static readonly (string Key, string Label)[] Styles =
    {
        ("Modern",    "Modern dashboard"),
        ("Sdr",       "SDR console"),
        ("Hardware",  "Hardware radio"),
        ("Retro",     "Retro terminal"),
        ("Minimal",   "Minimal flat"),
        ("Contrast",  "High-contrast"),
        ("Soft",      "Soft raised"),
        ("Blueprint", "Blueprint"),
        ("Tactical",  "Field / tactical"),
        ("Nord",      "Nord"),
        ("Night",     "Night (red)"),
    };

    /// A computed palette. Colors are hex strings; the rest are shape/typography.
    private sealed record Pal(
        string Bg, string Panel, string Pbrd, string Text, string Sub, string Muted,
        string Btn, string BtnBorder, string BtnText, string Lcd, string Freq,
        double Radius, double Bw, bool Mono,
        string? PanelShadow = null, string? BtnShadow = null);

    public static string AccentHex(string accentName)
    {
        foreach (var a in Accents)
            if (string.Equals(a.Name, accentName, StringComparison.OrdinalIgnoreCase)) return a.Hex;
        return "#f5b324"; // Amber fallback
    }

    /// Apply the theme described by the given settings to the running app.
    public static void Apply(AppSettings s)
        => Apply(s.ThemeStyle, s.ThemeMode, s.AccentColor, s.CustomLightBackground);

    public static void Apply(string style, string mode, string accentName, string? customLightBg = null)
    {
        var app = Application.Current;
        if (app is null) return;

        bool dark = !string.Equals(mode, "Light", StringComparison.OrdinalIgnoreCase);
        string accent = AccentHex(accentName);

        // Night is a fixed dark-red scheme that ignores mode and accent.
        if (string.Equals(style, "Night", StringComparison.OrdinalIgnoreCase))
        {
            dark = true;
            accent = "#ff5a4d";
        }

        // Accent-colored TEXT needs to stay legible: a bright accent reads fine
        // on a dark panel but washes out on a light one, so darken it for light
        // modes. Accent FILLS keep the bright accent (with OnAccent text on top).
        string accentText = dark ? accent : Darken(accent, 0.52);

        var p = Build(style, dark, accent);

        // Light mode only: if the user picked a custom page background from the
        // color wheel, it overrides just the page background (ThemeBg). Panels,
        // text, and accents stay the style's values. A malformed/empty hex is
        // ignored, so a bad value can never blank the background.
        if (!dark && !string.IsNullOrWhiteSpace(customLightBg) && IsValidColor(customLightBg))
            p = p with { Bg = customLightBg };

        var r = app.Resources;
        r["ThemeBg"]           = Brush(p.Bg);
        r["ThemePanel"]        = Brush(p.Panel);
        r["ThemePanelBorder"]  = Brush(p.Pbrd);
        r["ThemeText"]         = Brush(p.Text);
        r["ThemeSubtext"]      = Brush(p.Sub);
        r["ThemeMuted"]        = Brush(p.Muted);
        r["ThemeButton"]       = Brush(p.Btn);
        r["ThemeButtonBorder"] = Brush(p.BtnBorder);
        r["ThemeButtonText"]   = Brush(p.BtnText);
        r["ThemeLcd"]          = Brush(p.Lcd);
        r["ThemeFreq"]         = Brush(p.Freq);
        r["ThemeAccent"]       = Brush(accent);
        r["ThemeAccentText"]   = Brush(accentText);
        r["ThemeOnAccent"]     = Brush(OnAccent(accent));

        // Semantic colors keep their MEANING across every theme (red = bad/stop,
        // green = good/active, amber = attention), but their exact shade is
        // light/dark-aware so text stays legible on the current page. The strong
        // fills (Danger/Warning) are constant — they read on both modes with
        // on-color text; the tinted PANEL backgrounds flip light/dark so dark
        // callouts don't punch holes in a light theme.
        r["ThemeDanger"]  = Brush("#cc0000");
        r["ThemeWarning"] = Brush("#d97706");
        r["ThemeSuccess"] = Brush(dark ? "#2ee88a" : "#0f7a3b"); // green text/value
        r["ThemeOnDanger"] = Brush("#ffffff");                    // text on a Danger fill
        r["ThemeDangerPanel"]  = Brush(dark ? "#2a1413" : "#f4dcda");
        r["ThemeSuccessPanel"] = Brush(dark ? "#122218" : "#dcefe1");
        r["ThemeWarningPanel"] = Brush(dark ? "#2a2110" : "#f4e9d2");
        r["ThemeAccentPanel"]  = Brush(dark ? "#16233a" : "#e8edf6"); // subtle info/accent tint

        r["ThemeRadius"]        = new CornerRadius(p.Radius);
        r["ThemeButtonRadius"]  = new CornerRadius(Math.Max(0, p.Radius - 3));
        r["ThemeBorderThickness"] = new Thickness(p.Bw);
        r["ThemeFreqFont"]      = p.Mono
            ? new FontFamily("Consolas, Cascadia Mono, Courier New, monospace")
            : FontFamily.Default;
        r["ThemePanelShadow"]   = Shadow(p.PanelShadow);
        r["ThemeButtonShadow"]  = Shadow(p.BtnShadow);

        // Match Fluent's built-in controls (text boxes, scroll bars, combo popups)
        // to the chosen light/dark mode.
        app.RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
    }

    private static SolidColorBrush Brush(string hex) => new(Color.Parse(hex));

    /// True if the string parses as a color (e.g. "#RRGGBB"), so a bad custom
    /// value is ignored rather than throwing out of Apply().
    public static bool IsValidColor(string hex)
    {
        try { Color.Parse(hex); return true; }
        catch { return false; }
    }

    // A malformed shadow spec must never blank the whole theme — fall back to
    // no shadow rather than throwing out of Apply().
    private static BoxShadows Shadow(string? spec)
    {
        if (string.IsNullOrWhiteSpace(spec)) return default;
        try { return BoxShadows.Parse(spec); }
        catch { return default; }
    }

    // Multiply the accent toward black so accent-colored text reads on a light
    // background (e.g. amber → deep gold).
    private static string Darken(string hex, double f)
    {
        var c = Color.Parse(hex);
        return $"#{(byte)(c.R * f):X2}{(byte)(c.G * f):X2}{(byte)(c.B * f):X2}";
    }

    /// Pick black or white text to sit legibly on the accent fill.
    private static string OnAccent(string hex)
    {
        var c = Color.Parse(hex);
        double lum = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
        return lum > 0.6 ? "#0a0f16" : "#ffffff";
    }

    private static Pal Build(string style, bool dark, string accent)
    {
        switch ((style ?? "Soft").ToLowerInvariant())
        {
            case "modern":
                return dark
                    ? new Pal("#0c111b", "#121a26", "#1e2a3a", "#e9eef5", "#9fb0c3", "#6b7a8d",
                        "#161e2b", "#28364a", "#d4dde8", "#0f1621", "#f2f7fb", 12, 1, false,
                        "0 2 10 0 #59000000")
                    : new Pal("#eef2f8", "#ffffff", "#dce4ef", "#1b2534", "#55667d", "#8392a6",
                        "#f3f7fd", "#d9e2ee", "#28374d", "#eef3fa", "#13203a", 12, 1, false,
                        "0 3 14 0 #22000000");
            case "sdr":
                return dark
                    ? new Pal("#05080c", "#0f141b", "#2a3340", "#eaf1f8", "#b3c2d4", "#7f8ea0",
                        "#111821", "#2a3340", "#cdd9e6", "#0a0f16", "#ffffff", 14, 1, false)
                    : new Pal("#eef2f7", "#ffffff", "#d3dbe4", "#1b2432", "#55647a", "#8695a8",
                        "#f3f6fa", "#d3dbe4", "#29384d", "#f1f4f8", "#10203a", 14, 1, false,
                        "0 4 18 0 #16305a");
            case "hardware":
                return dark
                    ? new Pal("#24282f", "#20242b", "#0e1013", "#e6ebf1", "#aeb7c2", "#7f8893",
                        "#333a44", "#15171b", "#d7dde4", "#071a12", "#7CFFB2", 10, 1, true,
                        "0 1 2 0 #80000000")
                    : new Pal("#c9ced4", "#e8ebee", "#a9b0b8", "#1e242b", "#55606b", "#808a95",
                        "#eef1f4", "#a4abb3", "#222a31", "#06160f", "#7CFFB2", 10, 1, true,
                        "0 1 2 0 #38000000");
            case "minimal":
                return dark
                    ? new Pal("#0e1116", "#151a21", "#232a34", "#e4e9f0", "#97a3b4", "#6c788a",
                        "#171d25", "#2a323d", "#d2dae4", "#121820", "#eef3f9", 8, 1, false)
                    : new Pal("#f7f8fa", "#ffffff", "#e6e9ee", "#1e2430", "#5c6675", "#8a93a2",
                        "#f3f5f8", "#e2e6ec", "#2a313d", "#f3f5f8", "#161c26", 8, 1, false);
            case "contrast":
                return dark
                    ? new Pal("#000000", "#0a0a0a", "#ffffff", "#ffffff", "#e2e2e2", "#bdbdbd",
                        "#000000", "#ffffff", "#ffffff", "#000000", "#ffffff", 6, 2, false)
                    : new Pal("#ffffff", "#ffffff", "#000000", "#000000", "#222222", "#444444",
                        "#ffffff", "#000000", "#000000", "#ffffff", "#000000", 6, 2, false);
            case "blueprint":
                return dark
                    ? new Pal("#0a1b2e", "#0e2a44", "#1f4e76", "#d4e9fb", "#89b3d4", "#5c84a6",
                        "#0f3152", "#1f5a86", "#cfe6fb", "#071726", "#e3f1ff", 6, 1, true)
                    : new Pal("#eef4fb", "#ffffff", "#b9d1e7", "#143050", "#486a8c", "#7d99b4",
                        "#eaf1f9", "#c3d7e9", "#1c3a5c", "#e7eff8", "#143050", 6, 1, true);
            case "tactical":
                return dark
                    ? new Pal("#20241a", "#2a2f20", "#3f4630", "#e4e7d5", "#b0b69a", "#80876a",
                        "#39402b", "#171a10", "#e4e7d5", "#0f1309", "#e9d94a", 4, 1, true)
                    : new Pal("#d8d2bd", "#e6e1cf", "#b3ac90", "#2a2b1f", "#5c5c45", "#86836a",
                        "#ded8c2", "#b3ac90", "#2a2b1f", "#1c2012", "#e9d94a", 4, 1, true);
            case "nord":
                return dark
                    ? new Pal("#2e3440", "#3b4252", "#434c5e", "#eceff4", "#d8dee9", "#9aa4b8",
                        "#434c5e", "#4c566a", "#eceff4", "#292f3a", "#eceff4", 10, 1, false,
                        "0 2 8 0 #40000000")
                    : new Pal("#eceff4", "#ffffff", "#d8dee9", "#2e3440", "#4c566a", "#8691a3",
                        "#f2f4f8", "#dde3ec", "#2e3440", "#e5e9f0", "#2e3440", 10, 1, false,
                        "0 2 10 0 #142e3440");
            case "night":
                return new Pal("#000000", "#0b0605", "#301512", "#f0675b", "#b24036", "#6f2a25",
                    "#140807", "#3d1714", "#f0675b", "#060202", "#ff5a4d", 6, 1, true);
            case "retro":
                return dark
                    ? RetroDark(accent)
                    : new Pal("#efe8d6", "#f6f0e1", "#cdc19e", "#2b2616", "#6b6346", "#938a66",
                        "#f1ead6", "#cabf9c", "#2b2616", "#1c2416", "#2b2616", 4, 1, true);
            case "soft":
            default:
                // Panel border is transparent (depth comes from the neumorphic
                // box-shadow); buttons get a faint border + slightly offset fill
                // so they read as raised without needing a button shadow.
                return dark
                    ? new Pal("#1b2029", "#1b2029", "#00000000", "#e7ecf4", "#9aa6b6", "#6d7888",
                        "#222834", "#2b3340", "#d6deea", "#171c24", "#f2f6fb", 20, 1, false,
                        "7 7 16 0 #11151b, -7 -7 16 0 #252d39")
                    // Light = warm "sand" (not cool gray). The page is a deeper
                    // sand, cards a lighter warm tone, so panels clearly read as
                    // raised over a large full-screen expanse.
                    : new Pal("#e1d4b7", "#efe8d6", "#00000000", "#3a3324", "#6e6448", "#978a68",
                        "#f3ecdb", "#d6c9a6", "#3a3324", "#ddd0b4", "#2c2718", 20, 1, false,
                        "6 6 14 0 #cabd9c, -6 -6 14 0 #fffdf6");
        }
    }

    // Retro dark is phosphor-on-black, tinted by the chosen accent.
    private static Pal RetroDark(string accent)
    {
        var c = Color.Parse(accent);
        string A(double a) => $"#{(byte)(a * 255):X2}{c.R:X2}{c.G:X2}{c.B:X2}";
        return new Pal("#050705", "#0a120a", A(0.35), accent, A(0.65), A(0.45),
            "#0a120a", A(0.4), accent, "#040704", accent, 4, 1, true);
    }
}
