using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// One program's row in the Companion Programs window: its detected/overridable
/// executable path, launch status, and (for WSJT-X) whether it can be auto-pointed
/// at the rig server.
/// </summary>
public partial class CompanionProgramRow : ObservableObject
{
    public CompanionApp App { get; }
    public string DisplayName { get; }
    public bool CanAutoConfigure { get; }   // WSJT-X only
    public bool CanConfigurePat { get; }     // Pat only
    public bool CanLaunch => !IsHrd;         // HRD has a button for each of its programs instead
    public bool IsHrd => App == CompanionApp.Hrd;
    public IReadOnlyList<HrdProgram> HrdModules => IsHrd ? HrdPrograms.All : Array.Empty<HrdProgram>();
    public string Instructions { get; }      // shown for launch-and-guide programs

    [ObservableProperty] private string _path = "";
    [ObservableProperty] private string _status = "";

    public CompanionProgramRow(CompanionApp app, string instructions)
    {
        App = app;
        DisplayName = CompanionLauncher.DisplayName(app);
        CanAutoConfigure = app == CompanionApp.Wsjtx;
        CanConfigurePat = app == CompanionApp.Pat;
        Instructions = instructions;
    }
}

/// <summary>
/// "Companion Programs" window: detects WSJT-X, N1MM+, and Ham Radio Deluxe, launches
/// them, and for WSJT-X writes its config to point at IcomRigControl's rig server (with
/// a backup). N1MM+ and HRD are launch-and-guide — the window shows the exact rig
/// address to enter. Consumes only Services; it does not touch the radio. The rig
/// server must be started separately (dashboard REMOTE → Rig Server) for the connection
/// to actually carry CAT. See CLAUDE.md "Rig Server" + companion launcher.
/// </summary>
public partial class CompanionLauncherViewModel : ViewModelBase
{
    private readonly SettingsService _settingsService;

    [ObservableProperty] private string _rigServerAddress;
    [ObservableProperty] private string _header;

    public ObservableCollection<CompanionProgramRow> Programs { get; } = new();

    public CompanionLauncherViewModel(SettingsService settingsService)
    {
        _settingsService = settingsService;
        var s = settingsService.Load();
        _rigServerAddress = $"127.0.0.1:{s.RigServerPort}";
        _header = $"Launch your station programs from here. Programs that use IcomRigControl as their " +
                  $"radio connect over the Rig Server (start it first: REMOTE → Rig Server), choosing " +
                  $"\"Hamlib NET rigctl\" at {_rigServerAddress}. Programs that drive the radio themselves " +
                  $"(APRS-Command, HRD's own rig control) run alongside by giving each its own CI-V path — " +
                  $"see each program's note below and User Manual chapter 13.";

        Programs.Add(new CompanionProgramRow(CompanionApp.Wsjtx,
            "WSJT-X is pointed at IcomRigControl automatically by the button below. " +
            "The one thing to set by hand (once): Settings → Radio → PTT Method = CAT.")
        { Path = s.WsjtxPath });

        Programs.Add(new CompanionProgramRow(CompanionApp.N1mm,
            $"In N1MM+: Config → Configure Ports… → Hardware tab → add a radio, choose the " +
            $"Hamlib/rigctld option, and enter {_rigServerAddress}.")
        { Path = s.N1mmPath });

        Programs.Add(new CompanionProgramRow(CompanionApp.Hrd,
            "Each button starts one Ham Radio Deluxe program (HRD is a separate, paid Windows " +
            "program). HRD's own Rig Control cannot take its radio from another program, so " +
            "to run HRD's DM780 or Satellite alongside IcomRigControl, give HRD a second control " +
            "path (the IC-7300MK2's two ports, or com0com + a splitter). HRD Logbook needs no " +
            "control cable and works alongside with no setup. See User Manual chapter 13.8.")
        { Path = s.HrdPath });

        Programs.Add(new CompanionProgramRow(CompanionApp.AprsCommand,
            "APRS-Command handles VHF/UHF APRS (IcomRigControl stays HF). To share one radio: turn on " +
            "Receive-Only (TX-Inhibit) here so APRS-Command owns transmit, and give each program its own " +
            "CI-V path with com0com + a splitter (a one-click helper is coming in the next update). " +
            "See User Manual chapter 13.")
        { Path = s.AprsCommandPath });

        Programs.Add(new CompanionProgramRow(CompanionApp.ActivationPlanner,
            "A planning tool for activations — it doesn't control the radio, so it just runs alongside " +
            "with nothing to set up.")
        { Path = s.ActivationPlannerPath });

        Programs.Add(new CompanionProgramRow(CompanionApp.Fldigi,
            "fldigi drives the radio over its own CAT (RigCAT / Hamlib / flrig), not a network rigctld, " +
            "so it can't share the Rig Server. To run it alongside IcomRigControl, give fldigi its own " +
            "CI-V path with com0com + a splitter (helper coming next update), or let IcomRigControl keep " +
            "CAT and use fldigi for audio only. See User Manual chapter 13.")
        { Path = s.FldigiPath });

        Programs.Add(new CompanionProgramRow(CompanionApp.Pat,
            $"Pat is the Winlink engine. The button below points Pat at IcomRigControl for you (your call " +
            $"sign and grid, the Rig Server at {_rigServerAddress}, and your chosen Winlink transport), " +
            $"keeping your other Pat settings. Start the Rig Server first. For a full session, use the " +
            $"REMOTE → Winlink window instead, which does this and runs Pat.")
        { Path = !string.IsNullOrWhiteSpace(s.PatPath) ? s.PatPath : (PatConfigWriter.BundledPatPath() ?? "") });

        Programs.Add(new CompanionProgramRow(CompanionApp.GridTracker,
            "GridTracker shows FT8/decode activity live on a grid map. It attaches to WSJT-X's UDP " +
            "decode stream, NOT the radio, so it needs nothing from IcomRigControl and runs alongside — " +
            "IcomRigControl stays the radio (Rig Server), WSJT-X runs FT8, GridTracker rides WSJT-X's " +
            "output. If more than one program reads WSJT-X's UDP (IcomRigControl's own logger listener " +
            "plus GridTracker and/or JTAlert), set WSJT-X → Settings → Reporting → UDP Server to a " +
            "multicast address (e.g. 239.255.0.0) so they all receive it. GridTracker runs on Windows, " +
            "macOS, and Linux.")
        { Path = s.GridTrackerPath });

        Programs.Add(new CompanionProgramRow(CompanionApp.JtAlert,
            "JTAlert pops alerts on WSJT-X decodes (wanted callsign, new DXCC/state/grid, CQ). Like " +
            "GridTracker it attaches to WSJT-X's UDP stream, not the radio, so it just runs alongside. " +
            "To avoid the classic HRD↔JTAlert clash: let JTAlert own the WSJT-X UDP stream and have " +
            "JTAlert log INTO Ham Radio Deluxe (its built-in HRD logging) — do NOT also turn on HRD's " +
            "own WSJT-X capture, or you get port contention and double-logged QSOs. JTAlert is " +
            "Windows-only (so is HRD); on macOS/Linux use GridTracker instead.")
        { Path = s.JtAlertPath });

        Programs.Add(new CompanionProgramRow(CompanionApp.Js8Call,
            $"JS8Call is keyboard-to-keyboard weak-signal messaging (a cousin of FT8). Like WSJT-X " +
            $"it's a separate program that uses the radio's USB sound card itself and controls the " +
            $"radio over CAT — so point it at IcomRigControl as its radio: in JS8Call open File → " +
            $"Settings → Radio, set Rig to \"Hamlib NET rigctl\", enter {_rigServerAddress}, and set " +
            $"PTT Method to CAT. Start the Rig Server first (REMOTE → Rig Server). IcomRigControl keeps " +
            $"CAT; JS8Call takes the sound card, so don't run it and another sound-card digital mode at " +
            $"once. Receive-Only and the SWR guard still protect transmit. JS8Call runs on Windows, " +
            $"macOS, and Linux.")
        { Path = s.Js8CallPath });

        foreach (var row in Programs) Detect(row);
    }

    private void SavePaths()
    {
        var s = _settingsService.Load();
        foreach (var row in Programs)
        {
            switch (row.App)
            {
                case CompanionApp.Wsjtx: s.WsjtxPath = row.Path; break;
                case CompanionApp.N1mm: s.N1mmPath = row.Path; break;
                case CompanionApp.Hrd: s.HrdPath = row.Path; break;
                case CompanionApp.AprsCommand: s.AprsCommandPath = row.Path; break;
                case CompanionApp.ActivationPlanner: s.ActivationPlannerPath = row.Path; break;
                case CompanionApp.Fldigi: s.FldigiPath = row.Path; break;
                case CompanionApp.Pat: s.PatPath = row.Path; break;
                case CompanionApp.GridTracker: s.GridTrackerPath = row.Path; break;
                case CompanionApp.JtAlert: s.JtAlertPath = row.Path; break;
                case CompanionApp.Js8Call: s.Js8CallPath = row.Path; break;
            }
        }
        _settingsService.Save(s);
    }

    [RelayCommand]
    private void Detect(CompanionProgramRow row)
    {
        if (row.IsHrd)
        {
            DetectHrd(row);
            return;
        }

        string? found = CompanionLauncher.FindExecutable(row.App, row.Path);
        if (found is not null)
        {
            row.Path = found;
            row.Status = CompanionLauncher.IsRunning(row.App) ? "Found — already running." : "Found.";
        }
        else
        {
            row.Status = "Not found. Paste the full path to its program file, then Launch.";
        }
    }

    [RelayCommand]
    private void Launch(CompanionProgramRow row)
    {
        SavePaths();
        string? exe = CompanionLauncher.FindExecutable(row.App, row.Path);
        if (exe is null)
        {
            row.Status = "Can't launch — program file not found. Paste its full path above.";
            return;
        }
        row.Path = exe;
        row.Status = CompanionLauncher.Launch(exe) ? "Launched." : "Could not launch it.";
    }

    private static void DetectHrd(CompanionProgramRow row)
    {
        var found = HrdPrograms.All.Where(p => HrdPrograms.Find(p, row.Path) is not null).ToList();
        if (found.Count == 0)
        {
            row.Status = OperatingSystem.IsWindows()
                ? "Not found. Paste the full path to your Ham Radio Deluxe folder, then press a button."
                : "Not found. Ham Radio Deluxe runs on Windows only.";
            return;
        }
        row.Path = HrdPrograms.Find(found[0], row.Path)!;
        row.Status = "Found: " + string.Join(", ", found.Select(p => p.Name)) + ".";
    }

    /// Starts one Ham Radio Deluxe program. It is only started: nothing here tunes or keys the radio.
    [RelayCommand]
    private void LaunchHrd(HrdProgram program)
    {
        var row = Programs.First(p => p.IsHrd);
        SavePaths();
        string? exe = HrdPrograms.Find(program, row.Path);
        if (exe is null)
            row.Status = $"Can't start {program.Name}: {program.ExeName} was not found. " +
                         "Paste the full path to your Ham Radio Deluxe folder above.";
        else if (HrdPrograms.IsRunning(program))
            row.Status = $"{program.Name} is already running.";
        else
            row.Status = CompanionLauncher.Launch(exe)
                ? $"Starting {program.Name}. {program.AfterStart}"
                : $"Windows could not start {program.Name}.";
    }

    [RelayCommand]
    private void OpenCom0comHelper()
    {
        var vm = new Com0comHelperViewModel(_settingsService);
        var window = new Views.Com0comHelperWindow { DataContext = vm };
        window.Show();
    }

    [RelayCommand]
    private void PointWsjtxAtRigServer()
    {
        var row = Programs.FirstOrDefault(p => p.App == CompanionApp.Wsjtx);
        if (row is null) return;

        var s = _settingsService.Load();
        string iniPath = !string.IsNullOrWhiteSpace(s.WsjtxIniPath)
            ? s.WsjtxIniPath
            : (WsjtxConfigurator.DefaultIniPath() ?? "");

        if (string.IsNullOrWhiteSpace(iniPath))
        {
            row.Status = "Could not work out where WSJT-X.ini is. Set its path in Settings and retry.";
            return;
        }

        var (_, _, message) = WsjtxConfigurator.Configure(
            iniPath, RigServerAddress, CompanionLauncher.IsRunning(CompanionApp.Wsjtx));
        row.Status = message ?? "Done.";
    }

    [RelayCommand]
    private void PointPatAtRigServer()
    {
        var row = Programs.FirstOrDefault(p => p.App == CompanionApp.Pat);
        if (row is null) return;

        string? configPath = PatConfigWriter.DefaultConfigPath();
        if (configPath is null)
        {
            row.Status = "Could not work out where Pat keeps its settings on this computer.";
            return;
        }

        var s = _settingsService.Load();
        var transport = System.Enum.TryParse<WinlinkTransport>(s.WinlinkTransport, out var t)
            ? t
            : WinlinkTransport.Pactor;

        var input = new PatConfigInput
        {
            MyCall = s.MyCallsign,
            Locator = s.MyGrid,
            HttpAddr = $"localhost:{(s.WinlinkHttpPort <= 0 ? 8080 : s.WinlinkHttpPort)}",
            RigctldAddress = $"localhost:{s.RigServerPort}",
            Transport = transport,
            PactorPath = s.WinlinkPactorPort,
            PactorBaud = s.WinlinkPactorBaud <= 0 ? 57600 : s.WinlinkPactorBaud,
            VaraAddr = string.IsNullOrWhiteSpace(s.WinlinkVaraAddr) ? "localhost:8300" : s.WinlinkVaraAddr,
            VaraBandwidth = s.WinlinkVaraBandwidth,
            VaraPttControl = true,
        };

        var (outcome, _, message) = PatConfigWriter.Configure(configPath, input);
        row.Status = outcome == PatConfigWriter.Result.InvalidJson
            ? (message ?? "Pat's settings file isn't valid — open Pat once to repair it, then retry.")
            : (message ?? "Pat is now pointed at IcomRigControl.");
    }
}
