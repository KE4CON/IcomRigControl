using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>One hour's opening for a band, for the 24-hour outlook grid.</summary>
public sealed record OutlookCell(int Hour, BandOpening Opening);

/// <summary>One band's row in the 24-hour outlook grid (24 hourly cells).</summary>
public sealed record OutlookRow(string Band, IReadOnlyList<OutlookCell> Cells);

/// <summary>
/// Live propagation / band-conditions display (from hamqsl.com): solar flux, A/K index,
/// sunspots, and the modeled day/night opening for each band — plus a LIVE "right now"
/// band forecast for your location (or a DX grid you enter), with a 24-hour outlook of how
/// the openings shift as day and night sweep the path. This is a live estimate, not a
/// forward VOACAP prediction — see CLAUDE.md propagation and the User Manual chapter.
/// </summary>
public partial class PropagationViewModel : ViewModelBase
{
    private readonly SolarDataService _service = new(new HttpClient());
    private readonly SettingsService? _settings;
    private SolarData? _lastData;   // kept so the Forecast button can rebuild without refetching

    [ObservableProperty] private string _solarFlux = "…";
    [ObservableProperty] private string _aIndex = "…";
    [ObservableProperty] private string _kIndex = "…";
    [ObservableProperty] private string _sunspots = "…";
    [ObservableProperty] private string _status = "Loading…";

    // Live forecast surface.
    [ObservableProperty] private string _targetGrid = "";
    [ObservableProperty] private string _observerLabel = "";
    [ObservableProperty] private string _forecastSummary = "";

    public ObservableCollection<BandCondition> Bands { get; } = new();
    public ObservableCollection<BandForecast> NowBands { get; } = new();
    public ObservableCollection<OutlookRow> OutlookRows { get; } = new();

    public PropagationViewModel(SettingsService? settings = null)
    {
        _settings = settings;
        _ = RefreshAsync();
    }

    [RelayCommand]
    private async Task Refresh() => await RefreshAsync();

    /// Rebuild only the forecast (e.g. after the operator types a DX grid) from the last
    /// fetched solar numbers — no need to hit the network again.
    [RelayCommand]
    private void Forecast() => BuildForecast();

    private async Task RefreshAsync()
    {
        Status = "Loading propagation data…";
        SolarData? d = await _service.FetchAsync();
        if (d is null) { Status = "Couldn't fetch propagation data — check your internet connection."; return; }

        _lastData = d;
        SolarFlux = d.SolarFlux;
        AIndex = d.AIndex;
        KIndex = d.KIndex;
        Sunspots = d.Sunspots;

        Bands.Clear();
        foreach (var b in d.Bands) Bands.Add(b);
        Status = string.IsNullOrWhiteSpace(d.Updated) ? "Updated." : $"Updated {d.Updated}. Source: hamqsl.com";

        BuildForecast();
    }

    private void BuildForecast()
    {
        NowBands.Clear();
        OutlookRows.Clear();
        if (_lastData is null) return;

        // Where are we? Prefer the station lat/lon; fall back to deriving it from MyGrid.
        (double lat, double lon)? obs = ResolveObserver();
        if (obs is not { } o)
        {
            ObserverLabel = "Set your location (latitude/longitude or grid) in Settings for a forecast.";
            ForecastSummary = "";
            return;
        }

        double sfi = PropagationForecast.ParseSfi(_lastData.SolarFlux);
        int k = PropagationForecast.ParseK(_lastData.KIndex);
        DateTime now = DateTime.UtcNow;

        // Optional DX target grid.
        double? tLat = null, tLon = null;
        string pathLabel;
        string tg = TargetGrid.Trim();
        if (tg.Length >= 4 && MaidenheadLocator.ToLatLon(tg) is { } t)
        {
            tLat = t.Latitude; tLon = t.Longitude;
            double km = GeoMath.DistanceKm(o.lat, o.lon, t.Latitude, t.Longitude);
            double bearing = GeoMath.BearingDeg(o.lat, o.lon, t.Latitude, t.Longitude);
            pathLabel = $"Path to {tg.ToUpperInvariant()}: {km:N0} km, bearing {bearing:0}°";
        }
        else
        {
            pathLabel = tg.Length == 0
                ? "Forecast for your location (no DX grid entered)."
                : "Enter a 4+ character grid (e.g. IO91) for a path forecast; showing your location.";
        }

        ObserverLabel = pathLabel;

        PropagationSnapshot nowSnap = PropagationForecast.ForecastAt(o.lat, o.lon, tLat, tLon, sfi, k, now);
        foreach (BandForecast b in nowSnap.Bands) NowBands.Add(b);

        string best = string.Join(", ",
            nowSnap.Bands.Where(b => b.Opening == BandOpening.Good).Select(b => b.Band).DefaultIfEmpty("none").ToList());
        ForecastSummary =
            $"Right now ({now:HH:mm} UTC): best bands {best}. " +
            $"{(nowSnap.DaylightAtMidpoint ? "Daylight" : "Darkness")} on the path" +
            $"{(nowSnap.GreyLineActive ? ", grey line active" : "")}.";

        // 24-hour outlook: sun geometry advances, solar numbers held constant (labeled so).
        IReadOnlyList<PropagationSnapshot> outlook =
            PropagationForecast.Outlook(o.lat, o.lon, tLat, tLon, sfi, k, now, 24);
        foreach ((string band, double _) in PropagationForecast.HfBands)
        {
            var cells = new List<OutlookCell>(24);
            for (int h = 0; h < outlook.Count; h++)
            {
                BandForecast bf = outlook[h].Bands.First(b => b.Band == band);
                cells.Add(new OutlookCell(outlook[h].TimeUtc.Hour, bf.Opening));
            }
            OutlookRows.Add(new OutlookRow(band, cells));
        }
    }

    private (double lat, double lon)? ResolveObserver()
    {
        AppSettings? s = _settings?.Load();
        if (s is null) return null;
        if (s.AprsLatitude != 0 || s.AprsLongitude != 0) return (s.AprsLatitude, s.AprsLongitude);
        if (!string.IsNullOrWhiteSpace(s.MyGrid) && MaidenheadLocator.ToLatLon(s.MyGrid) is { } g)
            return (g.Latitude, g.Longitude);
        return null;
    }
}
