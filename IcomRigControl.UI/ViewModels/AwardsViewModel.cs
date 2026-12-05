using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// Award progress from your worked contacts — this app's log plus your HRD logbook:
/// DXCC entities and grid squares worked, with the DXCC 100-entity goal. See
/// CLAUDE.md award tracking.
/// </summary>
public partial class AwardsViewModel : ViewModelBase
{
    private readonly QsoLogger _qsoLogger;
    private readonly SettingsService _settingsService;
    private readonly CtyService _ctyService;

    [ObservableProperty] private int _entityCount;
    [ObservableProperty] private int _gridCount;
    [ObservableProperty] private int _stateCount;
    [ObservableProperty] private string _dxccStatus = "";
    [ObservableProperty] private string _wasStatus = "";
    [ObservableProperty] private string _status = "Loading…";

    // The DXCC country file (cty.dat) section.
    [ObservableProperty] private string _ctyStatus = "";
    [ObservableProperty] private bool _ctyBusy;

    public ObservableCollection<string> Entities { get; } = new();

    public AwardsViewModel(QsoLogger qsoLogger, SettingsService settingsService, CtyService ctyService)
    {
        _qsoLogger = qsoLogger;
        _settingsService = settingsService;
        _ctyService = ctyService;
        UpdateCtyStatus();
        _ = RefreshAsync();
    }

    [RelayCommand]
    private async Task Refresh() => await RefreshAsync();

    /// The cty.dat country file path to persist (empty = built-in list), so it reloads
    /// on the next startup. Load-then-modify to preserve other windows' settings.
    private void PersistCtyPath(string path)
    {
        var s = _settingsService.Load();
        s.CtyDatPath = path;
        _settingsService.Save(s);
    }

    private void UpdateCtyStatus() =>
        CtyStatus = DxccResolver.LoadedCty is { } cty
            ? $"Full DXCC: cty.dat loaded ({cty.PrefixCount:N0} prefixes, {cty.ExactCount:N0} exact callsigns)."
            : "Using the built-in country list (~150 common entities). Import a cty.dat for full, exact DXCC.";

    /// Called by the window's file picker with the chosen cty.dat path.
    public void ImportCty(string path)
    {
        CtyBusy = true;
        try
        {
            CtyLoadResult r = _ctyService.Import(path);
            CtyStatus = r.Message;
            if (r.Success)
            {
                PersistCtyPath(_ctyService.CachePath);
                _ = RefreshAsync();   // re-resolve entities with the fuller table
            }
        }
        finally { CtyBusy = false; }
    }

    [RelayCommand]
    private async Task DownloadCty()
    {
        CtyBusy = true;
        CtyStatus = "Downloading the latest country file…";
        try
        {
            CtyLoadResult r = await _ctyService.DownloadLatestAsync();
            CtyStatus = r.Message;
            if (r.Success)
            {
                PersistCtyPath(_ctyService.CachePath);
                await RefreshAsync();
            }
        }
        finally { CtyBusy = false; }
    }

    private async Task RefreshAsync()
    {
        Status = "Loading…";
        var contacts = new List<WorkedContact>(
            _qsoLogger.Qsos.Select(q => new WorkedContact(q.Callsign, q.Band, q.GridSquare, q.State)));

        var s = _settingsService.Load();
        int hrd = 0;
        if (s.HrdBridgeEnabled && !string.IsNullOrWhiteSpace(s.HrdDatabasePath))
        {
            try
            {
                var fromHrd = await new HrdSqliteBridge(s.HrdDatabasePath).ReadWorkedAsync();
                hrd = fromHrd.Count;
                contacts.AddRange(fromHrd);
            }
            catch { /* HRD unreachable */ }
        }

        var tracker = new AwardTracker(contacts);
        EntityCount = tracker.EntityCount;
        GridCount = tracker.GridCount;
        StateCount = tracker.StateCount;
        DxccStatus = tracker.EntityCount >= 100
            ? $"{tracker.EntityCount} / 100 entities — DXCC achieved! 🎉"
            : $"{tracker.EntityCount} / 100 entities for DXCC ({100 - tracker.EntityCount} to go)";
        WasStatus = tracker.StateCount >= 50
            ? "50 / 50 states — WAS achieved! 🎉"
            : $"{tracker.StateCount} / 50 states for WAS ({50 - tracker.StateCount} to go)";

        Entities.Clear();
        foreach (string e in tracker.Entities.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
            Entities.Add(e);

        Status = hrd > 0
            ? $"From {contacts.Count} contacts (this app + {hrd} from HRD)."
            : $"From {contacts.Count} contacts (this app's log — enable the HRD bridge in Settings to include your HRD history).";
    }
}
