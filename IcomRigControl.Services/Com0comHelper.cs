using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace IcomRigControl.Services;

/// <summary>
/// One virtual serial-port pair that com0com will create for sharing the radio's CAT
/// (CI-V) line among several programs.
///
/// A com0com pair is two linked virtual COM ports: whatever is written to one appears
/// on the other. We rename the CNCA side to a friendly COM number (the side a ham
/// program opens) and leave the CNCB side at its default name (the side hub4com connects
/// the real radio port to). Which side is "the program side" is arbitrary — the pair is
/// symmetric — but we fix the convention (program = renamed CNCA; hub = default CNCB) so
/// the generated commands are internally consistent.
/// </summary>
public record Com0comPair(int PairNumber, string VisiblePortName, string ProgramLabel)
{
    /// The hub-facing (hidden) side hub4com connects to. Default com0com name.
    public string HubPortName => $"CNCB{PairNumber}";

    /// The com0com device name of the program-facing side before renaming.
    public string VisibleDeviceName => $"CNCA{PairNumber}";
}

/// <summary>Everything needed to set up a com0com + hub4com CAT splitter, assembled for the UI.</summary>
public record Com0comPlan(
    string RealPortName,
    int Baud,
    IReadOnlyList<Com0comPair> Pairs,
    IReadOnlyList<string> SetupcCommandArgs,
    string Hub4comArgs,
    string InstallBatch,
    string StartupBatch);

/// <summary>
/// Builds the exact com0com <c>setupc</c> and <c>hub4com</c> commands to share one
/// physical radio CAT (CI-V) serial port among several Windows programs that can only
/// talk to a serial port (chiefly Ham Radio Deluxe's Rig Control / DM780 / Satellite).
/// Programs that can speak Hamlib NET rigctld should use IcomRigControl's Rig Server
/// instead — it is cleaner and cross-platform; com0com is a Windows-only last resort.
///
/// com0com is a Windows kernel-mode driver and hub4com is a Windows console program —
/// NEITHER exists on macOS or Linux. On those platforms the answer is the Rig Server,
/// or <c>socat</c> PTY pairs for the serial-only case (see <see cref="CrossPlatformNote"/>).
///
/// This class only COMPOSES text (commands and .bat scripts) and locates the two
/// executables — it never installs the driver or runs anything itself (installing com0com
/// pairs needs the kernel driver and Administrator rights, which is the user's step). The
/// command builders are pure and unit-tested.
///
/// GROUNDING (never-guess rule). Every command form below is taken verbatim from two
/// authoritative sources, not assumed:
///   1. The official com0com and hub4com ReadMe.txt
///      (https://com0com.sourceforge.net/com0com/ReadMe.txt and .../hub4com/ReadMe.txt):
///      - setupc pair creation: <c>install &lt;n&gt; PortName=COM# -</c> where the first
///        parameter set applies to the CNCA side and <c>-</c> keeps the CNCB default; the
///        hub4com ReadMe's own comment states <c>install 0 PortName=COM5 -</c> yields
///        "COM5&lt;-&gt;CNCB0".
///      - two-way routing with data AND modem signals: <c>--bi-route=0:1,2</c> ("Enable
///        route data and signals"), indices referring to the port list in command-line
///        order (endpoint 0 = first port listed).
///      - <c>--octs=off</c> placed before the real COM port disables CTS handshaking.
///   2. A verified worked walkthrough, Al Taylor KN3U, "Using com0com and hub4com to
///      Distribute a GPS Data Stream to Multiple Apps on a PC" (Feb 2025, mcacs.net),
///      whose hub4com invocation is, verbatim:
///        hub4com.exe --baud=19200 --octs=off --no-default-fc-route=All:All
///                    --route=All:All \\.\COM7 \\.\CNCA0 \\.\CNCA1 \\.\CNCA2
///      confirming the leading-options-then-port-list order, <c>--baud=</c>,
///      <c>--no-default-fc-route=All:All</c>, and the <c>\\.\</c> port syntax. KN3U uses a
///      one-way <c>--route</c> (GPS only flows to the apps); CAT must be two-way, so we
///      use <c>--bi-route</c> (grounded in source 1) in its place.
/// </summary>
public static class Com0comHelper
{
    /// com0com's default CAT baud guidance: match the radio's CI-V baud. The IC-7300 /
    /// IC-7300MK2 / IC-705 default to 115200 for CI-V over USB (changeable in the radio's
    /// menu), so that is the UI default — but the user must set whatever their radio uses.
    public const int DefaultBaud = 115200;

    /// <summary>True only on Windows, where com0com + hub4com exist at all.</summary>
    public static bool IsSupportedPlatform => OperatingSystem.IsWindows();

    private static string Env(string p) => Environment.ExpandEnvironmentVariables(p);

    /// <summary>Common install locations to probe for com0com's <c>setupc.exe</c>.</summary>
    public static IReadOnlyList<string> SetupcCandidatePaths() => new[]
    {
        Env(@"%ProgramFiles(x86)%\com0com\setupc.exe"),
        Env(@"%ProgramFiles%\com0com\setupc.exe"),
    };

    /// <summary>Common install locations to probe for <c>hub4com.exe</c>.</summary>
    public static IReadOnlyList<string> Hub4comCandidatePaths() => new[]
    {
        Env(@"%ProgramFiles(x86)%\hub4com\hub4com.exe"),
        Env(@"%ProgramFiles%\hub4com\hub4com.exe"),
        // Some distributions drop hub4com alongside com0com.
        Env(@"%ProgramFiles(x86)%\com0com\hub4com.exe"),
        Env(@"%ProgramFiles%\com0com\hub4com.exe"),
    };

    /// <summary>Resolves setupc.exe: an existing user override wins, else the first
    /// existing candidate, else null. Reuses the shared pure resolver.</summary>
    public static string? FindSetupc(string? userOverride = null)
        => CompanionLauncher.FindExecutable(userOverride, SetupcCandidatePaths(), File.Exists);

    /// <summary>Resolves hub4com.exe the same way.</summary>
    public static string? FindHub4com(string? userOverride = null)
        => CompanionLauncher.FindExecutable(userOverride, Hub4comCandidatePaths(), File.Exists);

    /// <summary>
    /// The <c>setupc</c> argument string that creates one pair, renaming the CNCA side to
    /// the chosen COM name and leaving the CNCB side at its default. Grounded form:
    /// <c>install &lt;n&gt; PortName=&lt;name&gt; -</c>.
    /// </summary>
    public static string BuildInstallArgs(Com0comPair pair)
        => $"install {pair.PairNumber} PortName={pair.VisiblePortName} -";

    /// <summary>
    /// The full <c>hub4com</c> argument string that bidirectionally bridges the real radio
    /// CAT port to every pair's hub (CNCB) side, so each program ↔ radio while the programs
    /// stay isolated from each other.
    ///
    /// Produces (for two pairs, real port COM5, 115200 baud):
    ///   --baud=115200 --octs=off --no-default-fc-route=All:All --bi-route=0:1,2 \\.\COM5 \\.\CNCB0 \\.\CNCB1
    /// Endpoint 0 is the real radio port; endpoints 1..N are the CNCB hub ports, matching
    /// the <c>\\.\</c> port list order. Leading options then ports, per the KN3U walkthrough.
    /// </summary>
    public static string BuildHub4comArgs(string realPortName, int baud, IReadOnlyList<Com0comPair> pairs)
    {
        if (pairs.Count == 0)
            throw new ArgumentException("Need at least one pair to build a hub4com route.", nameof(pairs));

        // Destination endpoint indices are 1..N (the real port is endpoint 0).
        string destinations = string.Join(",", Enumerable.Range(1, pairs.Count));
        var ports = new StringBuilder();
        ports.Append($@"\\.\{NormalizeRealPort(realPortName)}");
        foreach (var p in pairs) ports.Append($@" \\.\{p.HubPortName}");

        return $"--baud={baud} --octs=off --no-default-fc-route=All:All " +
               $"--bi-route=0:{destinations} {ports}";
    }

    /// <summary>
    /// A ready-to-run install batch file (run once, as Administrator): creates every pair
    /// with setupc. Pairs persist in the Windows registry, so this is a one-time step.
    /// </summary>
    public static string BuildInstallBatch(string setupcPath, IReadOnlyList<Com0comPair> pairs)
    {
        var sb = new StringBuilder();
        sb.AppendLine("@echo off");
        sb.AppendLine("REM IcomRigControl - create com0com virtual COM port pairs for CAT sharing.");
        sb.AppendLine("REM Run this file ONCE, as Administrator (right-click -> Run as administrator).");
        sb.AppendLine("REM The pairs are saved in Windows and persist across reboots.");
        sb.AppendLine();
        foreach (var p in pairs)
            sb.AppendLine($"\"{setupcPath}\" {BuildInstallArgs(p)}");
        sb.AppendLine();
        sb.AppendLine("echo Done. Virtual COM ports created:");
        foreach (var p in pairs)
            sb.AppendLine($"echo    {p.VisiblePortName}  ->  {p.ProgramLabel}");
        sb.AppendLine("pause");
        return sb.ToString();
    }

    /// <summary>
    /// A ready-to-run startup batch file: starts hub4com (the splitter). Unlike setupc,
    /// hub4com must run EVERY time Windows starts, so the UI tells the user to put this in
    /// their Startup folder. Leaving the window open keeps the split alive.
    /// </summary>
    public static string BuildStartupBatch(string hub4comPath, string realPortName, int baud,
        IReadOnlyList<Com0comPair> pairs)
    {
        var sb = new StringBuilder();
        sb.AppendLine("@echo off");
        sb.AppendLine("REM IcomRigControl - start the com0com/hub4com CAT splitter.");
        sb.AppendLine("REM hub4com must run every time Windows starts, so put a shortcut to this");
        sb.AppendLine("REM file (or the file itself) in your Startup folder:");
        sb.AppendLine("REM   %APPDATA%\\Microsoft\\Windows\\Start Menu\\Programs\\Startup");
        sb.AppendLine($"REM Real radio CAT port: {NormalizeRealPort(realPortName)} at {baud} baud.");
        sb.AppendLine();
        sb.AppendLine($"\"{hub4comPath}\" {BuildHub4comArgs(realPortName, baud, pairs)}");
        return sb.ToString();
    }

    /// <summary>Assembles the full plan (commands + both .bat scripts) for the UI.</summary>
    public static Com0comPlan BuildPlan(string setupcPath, string hub4comPath,
        string realPortName, int baud, IReadOnlyList<Com0comPair> pairs)
    {
        var installArgs = pairs.Select(BuildInstallArgs).ToList();
        string hubArgs = BuildHub4comArgs(realPortName, baud, pairs);
        return new Com0comPlan(
            NormalizeRealPort(realPortName), baud, pairs, installArgs, hubArgs,
            BuildInstallBatch(setupcPath, pairs),
            BuildStartupBatch(hub4comPath, realPortName, baud, pairs));
    }

    /// <summary>
    /// Windows needs COM ports above COM9 written as <c>\\.\COM10</c>; hub4com's port list
    /// already uses the <c>\\.\</c> device prefix, so here we only strip a prefix the user
    /// may have typed and return the bare name (e.g. "COM5"), letting the callers add
    /// <c>\\.\</c> exactly once.
    /// </summary>
    public static string NormalizeRealPort(string realPortName)
    {
        string s = (realPortName ?? "").Trim();
        if (s.StartsWith(@"\\.\", StringComparison.Ordinal)) s = s.Substring(4);
        return s;
    }

    /// <summary>
    /// What to do on macOS or Linux, where com0com/hub4com do not exist. Shown by the UI
    /// in place of the Windows setup when the app is not running on Windows.
    /// </summary>
    public static string CrossPlatformNote() =>
        "com0com and hub4com are Windows-only (com0com is a Windows kernel driver). " +
        "On macOS and Linux you do not need them:\n\n" +
        "\u2022 Best path: use IcomRigControl's Rig Server (REMOTE \u2192 Rig Server). It shares the " +
        "radio with every program over the network (Hamlib NET rigctld, 127.0.0.1:4532) on all " +
        "platforms \u2014 cleaner than virtual serial ports even on Windows.\n" +
        "\u2022 Serial-only programs: use socat to make virtual serial (PTY) pairs, e.g.\n" +
        "    socat -d -d pty,raw,echo=0 pty,raw,echo=0\n" +
        "  Linux also has the tty0tty null-modem kernel module (the closest com0com analog).";
}
