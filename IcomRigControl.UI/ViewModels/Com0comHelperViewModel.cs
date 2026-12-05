using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>One program that will get its own virtual COM port in the split.</summary>
public partial class Com0comPairRow : ObservableObject
{
    [ObservableProperty] private string _programLabel;
    [ObservableProperty] private string _visiblePortName;

    public Com0comPairRow(string programLabel, string visiblePortName)
    {
        _programLabel = programLabel;
        _visiblePortName = visiblePortName;
    }
}

/// <summary>
/// "CAT Port Sharing (com0com)" window. Builds the exact, grounded com0com + hub4com
/// commands to share one physical radio CAT (CI-V) serial port among several Windows
/// programs that can only talk to a serial port (chiefly HRD's Rig Control / DM780 /
/// Satellite). It never installs the driver or runs anything — the user installs com0com
/// (a signed kernel driver, their step) and runs the generated scripts as Administrator.
///
/// Programs that can speak Hamlib NET rigctld should use the Rig Server instead; com0com
/// is a Windows-only last resort. On macOS/Linux the window shows the cross-platform
/// answer (Rig Server, or socat) instead of the setup. Consumes only Services.
/// </summary>
public partial class Com0comHelperViewModel : ViewModelBase
{
    private readonly SettingsService _settingsService;

    public bool IsWindows => Com0comHelper.IsSupportedPlatform;
    public bool IsNotWindows => !IsWindows;
    public string CrossPlatformNote => Com0comHelper.CrossPlatformNote();

    [ObservableProperty] private string _setupcPath;
    [ObservableProperty] private string _hub4comPath;
    [ObservableProperty] private string _realPort;
    [ObservableProperty] private int _baud;
    [ObservableProperty] private string _detectionStatus = "";

    // Output, filled by Generate.
    [ObservableProperty] private string _installBatchText = "";
    [ObservableProperty] private string _startupBatchText = "";
    [ObservableProperty] private string _hub4comArgsText = "";
    [ObservableProperty] private bool _hasPlan;
    [ObservableProperty] private string _planStatus = "";
    [ObservableProperty] private string _saveStatus = "";

    public ObservableCollection<Com0comPairRow> Pairs { get; } = new();

    public Com0comHelperViewModel(SettingsService settingsService)
    {
        _settingsService = settingsService;
        var s = settingsService.Load();

        _setupcPath = Com0comHelper.FindSetupc(s.Com0comSetupcPath) ?? s.Com0comSetupcPath;
        _hub4comPath = Com0comHelper.FindHub4com(s.Com0comHub4comPath) ?? s.Com0comHub4comPath;
        _realPort = string.IsNullOrWhiteSpace(s.Com0comRealPort) ? "COM5" : s.Com0comRealPort;
        _baud = s.Com0comBaud > 0 ? s.Com0comBaud : Com0comHelper.DefaultBaud;

        // Two sensible starting rows: HRD's rig control and DM780 are the usual reason a
        // Windows ham needs a serial splitter. The user edits/adds/removes freely.
        Pairs.Add(new Com0comPairRow("Ham Radio Deluxe (Rig Control)", "COM14"));
        Pairs.Add(new Com0comPairRow("DM780 or another program", "COM15"));

        UpdateDetectionStatus();
    }

    private void UpdateDetectionStatus()
    {
        if (!IsWindows) { DetectionStatus = ""; return; }
        bool haveSetup = !string.IsNullOrWhiteSpace(SetupcPath) && File.Exists(SetupcPath);
        bool haveHub = !string.IsNullOrWhiteSpace(Hub4comPath) && File.Exists(Hub4comPath);
        DetectionStatus = (haveSetup, haveHub) switch
        {
            (true, true) => "Found com0com and hub4com.",
            (true, false) => "Found com0com. hub4com not found — paste its path (it installs to its own folder).",
            (false, true) => "Found hub4com. com0com's setupc not found — install com0com, then paste its path.",
            _ => "com0com / hub4com not found. Install com0com (signed version) from SourceForge, then paste the paths.",
        };
    }

    [RelayCommand]
    private void Redetect()
    {
        SetupcPath = Com0comHelper.FindSetupc(SetupcPath) ?? SetupcPath;
        Hub4comPath = Com0comHelper.FindHub4com(Hub4comPath) ?? Hub4comPath;
        UpdateDetectionStatus();
    }

    [RelayCommand]
    private void AddPair()
    {
        int n = Pairs.Count;
        Pairs.Add(new Com0comPairRow($"Program {n + 1}", $"COM{14 + n}"));
    }

    [RelayCommand]
    private void RemovePair(Com0comPairRow row)
    {
        if (Pairs.Contains(row)) Pairs.Remove(row);
    }

    private void SaveSettings()
    {
        var s = _settingsService.Load();     // load-then-modify: preserve every other setting
        s.Com0comSetupcPath = SetupcPath ?? "";
        s.Com0comHub4comPath = Hub4comPath ?? "";
        s.Com0comRealPort = RealPort ?? "";
        s.Com0comBaud = Baud;
        _settingsService.Save(s);
    }

    [RelayCommand]
    private void Generate()
    {
        SaveSettings();

        if (Pairs.Count == 0)
        {
            PlanStatus = "Add at least one program row first.";
            HasPlan = false;
            return;
        }

        // Numbering is assigned here (0..N-1) from row order, so it is always contiguous
        // even after the user adds/removes rows.
        var pairs = Pairs.Select((r, i) =>
            new Com0comPair(i, string.IsNullOrWhiteSpace(r.VisiblePortName) ? $"COM{14 + i}" : r.VisiblePortName.Trim(),
                            string.IsNullOrWhiteSpace(r.ProgramLabel) ? $"Program {i + 1}" : r.ProgramLabel.Trim()))
            .ToList();

        string setupc = string.IsNullOrWhiteSpace(SetupcPath) ? @"setupc.exe" : SetupcPath;
        string hub = string.IsNullOrWhiteSpace(Hub4comPath) ? @"hub4com.exe" : Hub4comPath;

        var plan = Com0comHelper.BuildPlan(setupc, hub, RealPort, Baud, pairs);
        InstallBatchText = plan.InstallBatch;
        StartupBatchText = plan.StartupBatch;
        Hub4comArgsText = plan.Hub4comArgs;
        HasPlan = true;
        PlanStatus = $"Generated. {pairs.Count} virtual port(s): " +
                     string.Join(", ", pairs.Select(p => $"{p.VisiblePortName}→{p.ProgramLabel}")) +
                     ". Save the install script and run it once as Administrator, then the startup script every boot.";
    }

    /// <summary>Writes the install batch to a file chosen in the view. Returns a status.</summary>
    public async Task<string> SaveInstallBatchToAsync(string path)
        => await SaveTextAsync(path, InstallBatchText, "install");

    /// <summary>Writes the startup (hub4com) batch to a file chosen in the view.</summary>
    public async Task<string> SaveStartupBatchToAsync(string path)
        => await SaveTextAsync(path, StartupBatchText, "startup");

    private static async Task<string> SaveTextAsync(string path, string text, string which)
    {
        try
        {
            await File.WriteAllTextAsync(path, text);
            return $"Saved the {which} script to {path}.";
        }
        catch (System.Exception ex)
        {
            return $"Could not save the {which} script: {ex.Message}";
        }
    }
}
