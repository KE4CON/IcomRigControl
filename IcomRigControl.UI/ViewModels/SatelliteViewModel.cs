using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using IcomRigControl.Services.Satellites;

namespace IcomRigControl.UI.ViewModels;

/// <summary>One point on the sky plot: azimuth (0 = north, clockwise) and elevation.</summary>
public readonly record struct SkyPoint(double AzimuthDeg, double ElevationDeg);

/// <summary>A geographic point (degrees) for the world map: ground track, sub-point, observer.</summary>
public readonly record struct GeoPoint(double LatitudeDeg, double LongitudeDeg)
{
    public double Lat => LatitudeDeg;
    public double Lon => LongitudeDeg;
}

/// <summary>One upcoming pass, formatted for the list.</summary>
public sealed class PassRow
{
    public SatellitePass Pass { get; }
    public string StartLocal { get; }
    public string MaxElevation { get; }
    public string Direction { get; }
    public string Duration { get; }

    public PassRow(SatellitePass p)
    {
        Pass = p;
        StartLocal = p.AosUtc.ToLocalTime().ToString("ddd HH:mm");
        MaxElevation = $"{p.MaxElevationDeg:0}°";
        Direction = $"{Compass(p.AosAzimuthDeg)}→{Compass(p.LosAzimuthDeg)}";
        Duration = $"{p.Duration.Minutes}m {p.Duration.Seconds:00}s";
    }

    private static string Compass(double deg)
    {
        string[] pts = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        return pts[(int)Math.Round(deg / 45.0) % 8];
    }
}

/// <summary>
/// The Satellite window: pick an amateur satellite, see its next passes and where it is in the
/// sky right now, and (when it is up and the radio is connected) auto-correct the receiver for
/// Doppler through the pass. RECEIVE-ONLY — it tunes the downlink and sets the mode; it never
/// keys the radio. The uplink correction is shown as a readout for manual transmit tuning.
///
/// Orbital math is the pure core in IcomRigControl.Services.Satellites (verified against official
/// SGP4 vectors). This view-model owns the clock, the TLE source, and the radio. See CLAUDE.md
/// "SATELLITE TRACKING" and the [[satellite-tracking]] memory.
/// </summary>
public partial class SatelliteViewModel : ViewModelBase, IDisposable
{
    private readonly SettingsService _settingsService;
    private readonly Transceiver? _transceiver;
    private readonly TleStore _tleStore;
    private readonly DispatcherTimer _timer;

    private SatelliteTracker? _tracker;
    private bool _modeSetThisSession;     // set the downlink mode once per auto-tune engage
    private long _lastTunedHz;            // throttle: only re-tune when it moves enough
    private bool _tuning;                 // guard against overlapping async tunes

    public ObservableCollection<AmateurSatellite> Satellites { get; } =
        new(SatelliteCatalog.All.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase));
    public ObservableCollection<PassRow> Passes { get; } = new();
    /// Current sky position (one point) — bound by the sky plot to draw the satellite dot.
    public ObservableCollection<SkyPoint> CurrentPoint { get; } = new();
    /// The selected satellite's pass track (AOS→LOS), for the sky-plot arc.
    public ObservableCollection<SkyPoint> TrackPoints { get; } = new();

    [ObservableProperty] private AmateurSatellite? _selectedSatellite;
    [ObservableProperty] private string _tleStatus = "";
    [ObservableProperty] private bool _hasElements;
    [ObservableProperty] private string _location = "";

    [ObservableProperty] private string _skyStatus = "Select a satellite.";
    [ObservableProperty] private string _azEl = "";
    [ObservableProperty] private string _rangeText = "";
    [ObservableProperty] private string _downlinkText = "";
    [ObservableProperty] private string _uplinkText = "";
    [ObservableProperty] private bool _isUp;

    [ObservableProperty] private bool _autoTune;
    [ObservableProperty] private string _autoTuneStatus = "";

    public SatelliteViewModel(SettingsService settingsService, Transceiver? transceiver = null)
    {
        _settingsService = settingsService;
        _transceiver = transceiver;
        _tleStore = new TleStore();

        var s = _settingsService.Load();
        if (s.AprsLatitude == 0 && s.AprsLongitude == 0)
            Location = "Location not set — set your latitude/longitude in Settings (the APRS location).";
        else
            Location = $"Observer: {s.AprsLatitude:F3}, {s.AprsLongitude:F3}";

        // Load whatever TLE file is cached; the operator refreshes it with Update.
        var load = _tleStore.LoadCachedIfPresent();
        HasElements = load.Success;
        TleStatus = load.Success ? CacheLine(load) : load.Message;

        // Restore the last-used satellite if its elements are present.
        if (!string.IsNullOrWhiteSpace(s.SatelliteLastSelected))
            SelectedSatellite = Satellites.FirstOrDefault(x => x.Name == s.SatelliteLastSelected);

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => Tick();
        _timer.Start();
    }

    private string CacheLine(TleLoadResult r)
    {
        string age = _tleStore.CacheAgeUtc is { } utc
            ? $" (elements from {utc.ToLocalTime():yyyy-MM-dd HH:mm})"
            : "";
        return r.Message + age;
    }

    partial void OnSelectedSatelliteChanged(AmateurSatellite? value)
    {
        AutoTune = false;
        _tracker = null;
        _modeSetThisSession = false;
        Passes.Clear();
        TrackPoints.Clear();
        CurrentPoint.Clear();
        if (value is null) { SkyStatus = "Select a satellite."; return; }

        // Persist the choice.
        var s = _settingsService.Load();
        s.SatelliteLastSelected = value.Name;
        _settingsService.Save(s);

        if (!HasElements)
        {
            SkyStatus = "No orbital elements loaded. Click Update elements (needs internet) or Import a TLE file.";
            return;
        }

        Tle? tle = _tleStore.FindFor(value);
        if (tle is null)
        {
            SkyStatus = $"No elements found for {value.Name} in the loaded TLE file. Try Update elements.";
            return;
        }

        var obs = ObserverFromSettings(s);
        try
        {
            _tracker = new SatelliteTracker(value, tle, obs);
        }
        catch (NotSupportedException)
        {
            SkyStatus = $"{value.Name} is in a deep-space orbit this tracker doesn't support.";
            return;
        }
        catch (Exception ex)
        {
            SkyStatus = $"Couldn't set up tracking: {ex.Message}";
            return;
        }

        SkyStatus = $"Tracking {value.Name} ({value.LongName}).";
        ComputePasses(obs, tle, value);
        Tick();
    }

    private static GeodeticObserver ObserverFromSettings(AppSettings s) =>
        new(s.AprsLatitude, s.AprsLongitude, s.StationAltitudeMeters);

    private void ComputePasses(GeodeticObserver obs, Tle tle, AmateurSatellite sat)
    {
        Passes.Clear();
        TrackPoints.Clear();
        if (obs is { LatitudeDeg: 0, LongitudeDeg: 0 }) return;
        try
        {
            var prop = new Sgp4Propagator(tle);
            var found = PassPredictor.FindPasses(prop, obs, DateTime.UtcNow, TimeSpan.FromHours(24), minMaxElevationDeg: 1.0);
            foreach (var p in found.Take(12)) Passes.Add(new PassRow(p));

            // Draw the next pass's arc on the sky plot.
            if (found.Count > 0)
            {
                var p0 = found[0];
                for (DateTime t = p0.AosUtc; t <= p0.LosUtc; t += TimeSpan.FromSeconds(15))
                {
                    var la = SatelliteObserver.ObserveAt(prop, obs, t);
                    if (la.ElevationDeg >= 0) TrackPoints.Add(new SkyPoint(la.AzimuthDeg, la.ElevationDeg));
                }
            }
        }
        catch
        {
            // pass prediction is best-effort; the live position still works
        }
    }

    private void Tick()
    {
        if (_tracker is null) return;
        SatelliteTrackSample s = _tracker.SampleNow();
        IsUp = s.IsUp;

        CurrentPoint.Clear();
        if (s.Look.ElevationDeg >= -2) // show it just below the horizon too, at the rim
            CurrentPoint.Add(new SkyPoint(s.Look.AzimuthDeg, Math.Max(0, s.Look.ElevationDeg)));

        AzEl = $"Az {s.Look.AzimuthDeg:0}°  El {s.Look.ElevationDeg:0}°";
        RangeText = $"{s.Look.RangeKm:0} km   {(s.Look.RangeRateKmPerSec >= 0 ? "receding" : "approaching")} {Math.Abs(s.Look.RangeRateKmPerSec):0.00} km/s";

        DownlinkText = FreqLine("Downlink", _tracker.Satellite.DownlinkHz, s.DownlinkTunedHz, s.DownlinkShiftHz, _tracker.Satellite.DownlinkMode);
        UplinkText = FreqLine("Uplink", _tracker.Satellite.UplinkHz, s.UplinkTunedHz, s.UplinkShiftHz, _tracker.Satellite.UplinkMode);

        SkyStatus = s.IsUp
            ? $"★ {_tracker.Satellite.Name} is UP — {s.Look.ElevationDeg:0}° elevation."
            : $"{_tracker.Satellite.Name} is below the horizon. See the next pass below.";

        if (AutoTune) _ = ApplyAutoTuneAsync(s);
    }

    private static string FreqLine(string label, long? nominalHz, double? tunedHz, double? shiftHz, string mode)
    {
        if (nominalHz is not { } nom || tunedHz is not { } tuned) return $"{label}: —";
        double shift = shiftHz ?? 0;
        return $"{label}: {tuned / 1e6:0.0000} MHz {mode}  ({(shift >= 0 ? "+" : "")}{shift / 1000.0:0.00} kHz)";
    }

    private async Task ApplyAutoTuneAsync(SatelliteTrackSample s)
    {
        if (_tuning) return;
        if (_transceiver is not { IsConnected: true }) { AutoTuneStatus = "Connect the radio to auto-tune."; return; }
        if (!s.IsUp) { AutoTuneStatus = "Waiting for the satellite to rise…"; return; }
        if (s.DownlinkTunedHz is not { } dnF) { AutoTuneStatus = "This satellite has no downlink to track."; return; }

        long targetHz = (long)Math.Round(dnF);
        // Only re-tune when the Doppler correction has moved enough to matter (~20 Hz),
        // to avoid hammering the CI-V bus every tick.
        if (Math.Abs(targetHz - _lastTunedHz) < 20 && _modeSetThisSession) return;

        _tuning = true;
        try
        {
            if (!_modeSetThisSession)
            {
                await _transceiver.SetModeAsync(_tracker!.Satellite.DownlinkMode);
                _modeSetThisSession = true;
            }
            await _transceiver.SetFrequencyAsync(targetHz);
            _lastTunedHz = targetHz;
            AutoTuneStatus = $"Auto-tuning downlink: {targetHz / 1e6:0.0000} MHz (receive only).";
        }
        catch (Exception ex)
        {
            AutoTuneStatus = $"Auto-tune error: {ex.Message}";
        }
        finally
        {
            _tuning = false;
        }
    }

    partial void OnAutoTuneChanged(bool value)
    {
        _modeSetThisSession = false;
        _lastTunedHz = 0;
        if (!value) { AutoTuneStatus = ""; return; }
        if (_tracker is null) { AutoTune = false; return; }
        if (_transceiver is not { IsConnected: true }) { AutoTuneStatus = "Connect the radio first."; AutoTune = false; return; }
        AutoTuneStatus = "Auto-tune armed — it tracks the downlink while the satellite is up (receive only).";
    }

    [RelayCommand]
    private async Task UpdateElements()
    {
        TleStatus = "Downloading current elements from Celestrak…";
        var r = await _tleStore.DownloadLatestAsync();
        HasElements = r.Success || _tleStore.Count > 0;
        TleStatus = r.Success ? CacheLine(r) : r.Message;
        if (r.Success && SelectedSatellite is { } sel)
        {
            var current = sel;
            SelectedSatellite = null;
            SelectedSatellite = current; // re-bind to the fresh TLE
        }
    }

    [RelayCommand]
    private void OpenWorldMap()
    {
        if (_tracker is null)
        {
            SkyStatus = "Pick a satellite with loaded elements first, then open the world map.";
            return;
        }
        var obs = ObserverFromSettings(_settingsService.Load());
        var vm = new WorldMapViewModel(_tracker, obs);
        new Views.WorldMapWindow { DataContext = vm }.Show();
    }

    /// <summary>Import a TLE file the operator downloaded by hand.</summary>
    public void ImportTleFile(string path)
    {
        var r = _tleStore.Import(path);
        HasElements = r.Success;
        TleStatus = r.Success ? CacheLine(r) : r.Message;
        if (r.Success && SelectedSatellite is { } sel)
        {
            var current = sel;
            SelectedSatellite = null;
            SelectedSatellite = current;
        }
    }

    public void Dispose() => _timer.Stop();
}
