using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>One worked grid square, with the lat/lon bounds the map draws it as.</summary>
public sealed record GridCell(string Grid, double South, double West, double North, double East);

/// <summary>
/// The worked-grid-squares map (VUCC). Plots every Maidenhead grid square you've worked —
/// from this app's log plus your HRD logbook — as a filled cell on the shared world map, so
/// you can see your grid coverage at a glance and how it builds toward VUCC. Read-only: it
/// draws from the log, it drives nothing.
///
/// VUCC (VHF/UHF Century Club) is awarded for CONFIRMED grid squares on a band (100 on 6 m
/// and 2 m; 50 on 70 cm and higher). This map counts the UNIQUE grids in your log across all
/// bands as a working progress view — the 100-grid line is the headline VUCC milestone. See
/// CLAUDE.md award tracking and [[satellite-tracking]] for the shared map projection.
/// </summary>
public partial class GridMapViewModel : ViewModelBase
{
    private readonly QsoLogger _qsoLogger;
    private readonly SettingsService _settingsService;

    [ObservableProperty] private int _gridCount;
    [ObservableProperty] private string _vuccStatus = "";
    [ObservableProperty] private string _status = "Loading…";

    /// The worked grid cells the map fills in.
    public ObservableCollection<GridCell> Cells { get; } = new();
    /// The operator's own station (0 or 1 point), drawn as a diamond. Reuses the map's GeoPoint.
    public ObservableCollection<GeoPoint> ObserverPoint { get; } = new();

    public GridMapViewModel(QsoLogger qsoLogger, SettingsService settingsService)
    {
        _qsoLogger = qsoLogger;
        _settingsService = settingsService;
        _ = RefreshAsync();
    }

    [RelayCommand]
    private async Task Refresh() => await RefreshAsync();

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
            catch { /* HRD unreachable — the app log still maps */ }
        }

        var tracker = new AwardTracker(contacts);
        GridCount = tracker.GridCount;
        VuccStatus = tracker.GridCount >= 100
            ? $"{tracker.GridCount} grid squares — past the 100-grid VUCC milestone! 🎉"
            : $"{tracker.GridCount} / 100 grid squares toward VUCC ({100 - tracker.GridCount} to go)";

        Cells.Clear();
        foreach (string g in tracker.Grids.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            if (MaidenheadLocator.GridSquareBounds(g) is { } b)
                Cells.Add(new GridCell(g, b.South, b.West, b.North, b.East));
        }

        // Observer from the APRS lat/lon in Settings (same source the other maps use).
        ObserverPoint.Clear();
        if (s.AprsLatitude is >= -90 and <= 90 && s.AprsLongitude is >= -180 and <= 180 &&
            !(s.AprsLatitude == 0 && s.AprsLongitude == 0))
            ObserverPoint.Add(new GeoPoint(s.AprsLatitude, s.AprsLongitude));

        int plotted = Cells.Count;
        string from = hrd > 0
            ? $"this app + {hrd} from HRD"
            : "this app's log — enable the HRD bridge in Settings to include your HRD history";
        Status = $"{plotted} grid square{(plotted == 1 ? "" : "s")} plotted ({from}).";
    }
}
