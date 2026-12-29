using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace IcomRigControl.Services;

/// <summary>The companion programs the launcher knows about.</summary>
public enum CompanionApp
{
    Wsjtx,
    N1mm,
    Hrd,
    AprsCommand,
    ActivationPlanner,
    Fldigi,
    Pat,
    GridTracker,
    JtAlert,
    Js8Call,
}

/// <summary>
/// Detects and launches the ham programs that can use IcomRigControl as their radio
/// (Phase 13 "companion launcher"). Detection is best-effort: it probes the common
/// install locations and otherwise relies on a user-supplied path (the UI offers a
/// Browse box and persists the choice), so we never assert a guessed path as fact —
/// we check the real filesystem, and the user corrects a miss. WSJT-X is also
/// auto-pointed at our rig server via <see cref="WsjtxConfigurator"/>; N1MM+ and HRD
/// are launch-and-guide (their configs are left to the user). Consumes nothing from
/// the radio layers — it only touches the filesystem and OS process table.
/// </summary>
public static class CompanionLauncher
{
    public static string DisplayName(CompanionApp app) => app switch
    {
        CompanionApp.Wsjtx => "WSJT-X",
        CompanionApp.N1mm => "N1MM Logger+",
        CompanionApp.Hrd => "Ham Radio Deluxe",
        CompanionApp.AprsCommand => "APRS-Command",
        CompanionApp.ActivationPlanner => "ActivationPlanner",
        CompanionApp.Fldigi => "fldigi",
        CompanionApp.Pat => "Pat (Winlink)",
        CompanionApp.GridTracker => "GridTracker",
        CompanionApp.JtAlert => "JTAlert",
        CompanionApp.Js8Call => "JS8Call",
        _ => app.ToString(),
    };

    /// The OS process name (no .exe) used to tell whether the program is already running.
    public static string ProcessName(CompanionApp app) => app switch
    {
        CompanionApp.Wsjtx => "wsjtx",
        CompanionApp.N1mm => "N1MM Logger",
        CompanionApp.Hrd => HrdPrograms.RigControl.ProcessName,
        CompanionApp.AprsCommand => "Aprs.Desktop",
        CompanionApp.ActivationPlanner => "ActivationPlanner.UI",
        CompanionApp.Fldigi => "fldigi",
        CompanionApp.Pat => "pat",
        CompanionApp.GridTracker => "GridTracker2",
        CompanionApp.JtAlert => "JTAlert",
        CompanionApp.Js8Call => "JS8Call",
        _ => app.ToString(),
    };

    /// <summary>
    /// Common install locations to probe for each program on Windows, most-likely first.
    /// Environment variables are expanded at call time. These are candidates to CHECK,
    /// not assumed truth — if none exists, the caller falls back to a user-set path.
    /// </summary>
    public static IReadOnlyList<string> CandidatePaths(CompanionApp app)
    {
        var raw = app switch
        {
            CompanionApp.Wsjtx => new[]
            {
                @"%ProgramFiles%\WSJT-X\bin\wsjtx.exe",
                @"%ProgramFiles(x86)%\WSJT-X\bin\wsjtx.exe",
                @"%LOCALAPPDATA%\Programs\WSJT-X\bin\wsjtx.exe",
                @"C:\WSJTX\bin\wsjtx.exe",
            },
            CompanionApp.N1mm => new[]
            {
                @"%LOCALAPPDATA%\N1MM Logger+\N1MM Logger.exe",
                @"%ProgramFiles(x86)%\N1MM Logger+\N1MM Logger.exe",
                @"%ProgramFiles%\N1MM Logger+\N1MM Logger.exe",
            },
            CompanionApp.Hrd => new[]
            {
                @"%ProgramFiles(x86)%\HRD Software LLC\Ham Radio Deluxe\HamRadioDeluxe.exe",
                @"%ProgramFiles%\HRD Software LLC\Ham Radio Deluxe\HamRadioDeluxe.exe",
                @"%ProgramFiles(x86)%\Amateur Radio\Ham Radio Deluxe\HamRadioDeluxe.exe", // version 5
            },
            // KE4CON's own apps. The executable names are grounded in their real projects
            // (Aprs.Desktop / ActivationPlanner.UI, both net10.0). Install locations vary, so
            // these include the dev-build output paths too — all are candidates to CHECK, and
            // the user's Browse override wins when none exists.
            CompanionApp.AprsCommand => new[]
            {
                @"%ProgramFiles%\APRS-Command\Aprs.Desktop.exe",
                @"%LOCALAPPDATA%\Programs\APRS-Command\Aprs.Desktop.exe",
                @"C:\Dev\APRS-Command\src\Aprs.Desktop\bin\Release\net10.0\Aprs.Desktop.exe",
                @"C:\Dev\APRS-Command\src\Aprs.Desktop\bin\Debug\net10.0\Aprs.Desktop.exe",
            },
            CompanionApp.ActivationPlanner => new[]
            {
                @"%ProgramFiles%\ActivationPlanner\ActivationPlanner.UI.exe",
                @"%LOCALAPPDATA%\Programs\ActivationPlanner\ActivationPlanner.UI.exe",
                @"C:\Dev\ActivationPlanner\ActivationPlanner.UI\bin\Release\net10.0\ActivationPlanner.UI.exe",
                @"C:\Dev\ActivationPlanner\ActivationPlanner.UI\bin\Debug\net10.0\ActivationPlanner.UI.exe",
            },
            CompanionApp.Fldigi => new[]
            {
                @"%ProgramFiles(x86)%\fldigi\fldigi.exe",
                @"%ProgramFiles%\fldigi\fldigi.exe",
            },
            CompanionApp.Pat => new[]
            {
                @"%ProgramFiles%\pat\pat.exe",
                @"%LOCALAPPDATA%\pat\pat.exe",
                @"%USERPROFILE%\pat\pat.exe",
            },
            // GridTracker2 (current, Electron) installs per-user or all-users; the older
            // GridTracker 1.x lived under Program Files\GridTracker. All are candidates to
            // CHECK; the Browse override wins on a miss.
            CompanionApp.GridTracker => new[]
            {
                @"%LOCALAPPDATA%\Programs\GridTracker2\GridTracker2.exe",
                @"%ProgramFiles%\GridTracker2\GridTracker2.exe",
                @"%ProgramFiles(x86)%\GridTracker\GridTracker.exe",
                @"%ProgramFiles%\GridTracker\GridTracker.exe",
            },
            CompanionApp.JtAlert => new[]
            {
                @"%ProgramFiles(x86)%\HamApps\JTAlert\JTAlert.exe",
                @"%ProgramFiles%\HamApps\JTAlert\JTAlert.exe",
            },
            // JS8Call (KN4CRD) is a WSJT-X-family Qt app; its executable is JS8Call.exe
            // (name grounded from the JS8Call build guide). Its Inno-Setup installer's
            // default folder isn't officially documented, so these are the likely
            // locations to CHECK — the user's Browse override wins on a miss.
            CompanionApp.Js8Call => new[]
            {
                @"%ProgramFiles%\JS8Call\JS8Call.exe",
                @"%ProgramFiles(x86)%\JS8Call\JS8Call.exe",
                @"%LOCALAPPDATA%\Programs\JS8Call\JS8Call.exe",
            },
            _ => Array.Empty<string>(),
        };
        var expanded = new List<string>(raw.Length);
        foreach (var p in raw) expanded.Add(Environment.ExpandEnvironmentVariables(p));
        return expanded;
    }

    /// <summary>
    /// Resolves the executable path for a program: a non-empty, existing user override
    /// wins; otherwise the first probed candidate that exists; otherwise null (not found).
    /// </summary>
    public static string? FindExecutable(CompanionApp app, string? userOverride = null)
        => FindExecutable(userOverride, CandidatePaths(app), File.Exists);

    /// Testable core: pure resolution over an injected existence check and candidate list.
    public static string? FindExecutable(string? userOverride, IReadOnlyList<string> candidates,
        Func<string, bool> exists)
    {
        if (!string.IsNullOrWhiteSpace(userOverride) && exists(userOverride)) return userOverride;
        foreach (var c in candidates)
            if (!string.IsNullOrWhiteSpace(c) && exists(c)) return c;
        return null;
    }

    /// <summary>True if a process with the program's name is currently running.</summary>
    public static bool IsRunning(CompanionApp app)
    {
        try { return Process.GetProcessesByName(ProcessName(app)).Length > 0; }
        catch { return false; }
    }

    /// <summary>
    /// Launches the program at <paramref name="exePath"/>. Returns true if the process
    /// was started. Never throws — a failure to launch is reported as false.
    /// </summary>
    public static bool Launch(string exePath)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath)) return false;
            var psi = new ProcessStartInfo
            {
                FileName = exePath,
                UseShellExecute = true,
                WorkingDirectory = Path.GetDirectoryName(exePath) ?? "",
            };
            return Process.Start(psi) is not null;
        }
        catch { return false; }
    }
}
