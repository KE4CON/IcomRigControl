using System;
using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using IcomRigControl.Services.Satellites;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// The world ground-track map for one satellite: its path over the Earth for an orbit, where it
/// is right now (the sub-satellite point), the footprint it can currently hear, and the
/// operator's own location. Read-only — it drives nothing, just draws. The orbital math is the
/// tested core in IcomRigControl.Services.Satellites. See CLAUDE.md "WORLD GROUND-TRACK MAP".
/// </summary>
public partial class WorldMapViewModel : ViewModelBase, IDisposable
{
    private readonly SatelliteTracker _tracker;
    private readonly DispatcherTimer _timer;
    private int _tick;

    /// The ground track (one orbital period), recomputed occasionally as time advances.
    public ObservableCollection<GeoPoint> TrackPoints { get; } = new();
    /// The current sub-satellite point (a single item), updated every second.
    public ObservableCollection<GeoPoint> SubPoint { get; } = new();
    /// The operator's location (a single item), or empty if not set.
    public ObservableCollection<GeoPoint> ObserverPoint { get; } = new();

    [ObservableProperty] private double _footprintRadiusDeg;
    [ObservableProperty] private string _title = "";
    [ObservableProperty] private string _subPointText = "";

    public WorldMapViewModel(SatelliteTracker tracker, GeodeticObserver observer)
    {
        _tracker = tracker ?? throw new ArgumentNullException(nameof(tracker));
        Title = $"{tracker.Satellite.Name} — ground track";

        if (observer is not { LatitudeDeg: 0, LongitudeDeg: 0 })
            ObserverPoint.Add(new GeoPoint(observer.LatitudeDeg, observer.LongitudeDeg));

        RebuildTrack();
        Tick();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => Tick();
        _timer.Start();
    }

    private void RebuildTrack()
    {
        TrackPoints.Clear();
        double period = _tracker.PeriodMinutes;
        if (period <= 0 || double.IsNaN(period)) period = 95; // sane LEO fallback
        TimeSpan span = TimeSpan.FromMinutes(period);
        TimeSpan step = TimeSpan.FromMinutes(Math.Max(0.5, period / 180.0));
        try
        {
            foreach (var p in _tracker.GroundTrack(DateTime.UtcNow, span, step))
                TrackPoints.Add(new GeoPoint(p.LatitudeDeg, p.LongitudeDeg));
        }
        catch { /* best-effort; the live sub-point still draws */ }
    }

    private void Tick()
    {
        // Refresh the track roughly every 30 s so it keeps sliding with time; the sub-point
        // and footprint update every second.
        if (_tick++ % 30 == 0 && _tick > 1) RebuildTrack();

        try
        {
            SubSatellitePoint s = _tracker.SubPointAt(DateTime.UtcNow);
            SubPoint.Clear();
            SubPoint.Add(new GeoPoint(s.LatitudeDeg, s.LongitudeDeg));
            FootprintRadiusDeg = SatelliteObserver.FootprintRadiusDeg(s.AltitudeKm);
            SubPointText =
                $"Sub-point {Fmt(s.LatitudeDeg, "N", "S")}, {Fmt(s.LongitudeDeg, "E", "W")}   " +
                $"altitude {s.AltitudeKm:0} km   footprint radius {FootprintRadiusDeg * 111.2:0} km";
        }
        catch (Exception ex)
        {
            SubPointText = $"Tracking error: {ex.Message}";
        }
    }

    private static string Fmt(double deg, string pos, string neg) =>
        $"{Math.Abs(deg):0.0}°{(deg >= 0 ? pos : neg)}";

    public void Dispose() => _timer.Stop();
}
