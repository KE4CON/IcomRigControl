using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

/// <summary>
/// A flat world map (equirectangular projection) that shows a satellite's ground track, the
/// sub-satellite point (directly below it right now), its footprint (the circle on Earth that
/// can hear it), and the operator's own location. The coastline is real public-domain Natural
/// Earth data embedded as a resource — never hand-drawn (never-guess rule). Plain custom drawing
/// so it reads the same under every app theme, like the waterfall and the sky plot.
///
/// This is the deliberate, documented exception to the project's usual no-in-app-map stance,
/// for satellite work where "where on Earth is it, relative to me" is the whole point.
/// </summary>
public sealed class WorldMapControl : Control
{
    public static readonly StyledProperty<IEnumerable?> TrackPointsProperty =
        AvaloniaProperty.Register<WorldMapControl, IEnumerable?>(nameof(TrackPoints));
    public static readonly StyledProperty<IEnumerable?> SubPointProperty =
        AvaloniaProperty.Register<WorldMapControl, IEnumerable?>(nameof(SubPoint));
    public static readonly StyledProperty<IEnumerable?> ObserverPointProperty =
        AvaloniaProperty.Register<WorldMapControl, IEnumerable?>(nameof(ObserverPoint));
    public static readonly StyledProperty<double> FootprintRadiusDegProperty =
        AvaloniaProperty.Register<WorldMapControl, double>(nameof(FootprintRadiusDeg));

    public IEnumerable? TrackPoints { get => GetValue(TrackPointsProperty); set => SetValue(TrackPointsProperty, value); }
    public IEnumerable? SubPoint { get => GetValue(SubPointProperty); set => SetValue(SubPointProperty, value); }
    public IEnumerable? ObserverPoint { get => GetValue(ObserverPointProperty); set => SetValue(ObserverPointProperty, value); }
    public double FootprintRadiusDeg { get => GetValue(FootprintRadiusDegProperty); set => SetValue(FootprintRadiusDegProperty, value); }

    static WorldMapControl()
    {
        AffectsRender<WorldMapControl>(TrackPointsProperty, SubPointProperty, ObserverPointProperty, FootprintRadiusDegProperty);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        // The bound collections are mutated in place each tick, so AffectsRender alone never
        // repaints — also listen for collection changes (the CLAUDE.md custom-control rule).
        if (change.Property == TrackPointsProperty || change.Property == SubPointProperty || change.Property == ObserverPointProperty)
        {
            if (change.OldValue is INotifyCollectionChanged oldC) oldC.CollectionChanged -= OnCollectionChanged;
            if (change.NewValue is INotifyCollectionChanged newC) newC.CollectionChanged += OnCollectionChanged;
        }
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => InvalidateVisual();

    private static readonly IBrush Ocean = new SolidColorBrush(Color.FromRgb(0x08, 0x16, 0x24));
    private static readonly IPen CoastPen = new Pen(new SolidColorBrush(Color.FromRgb(0x4a, 0x7a, 0x5a)), 1);
    private static readonly IPen GridPen = new Pen(new SolidColorBrush(Color.FromArgb(0x55, 0x55, 0x77, 0x88)), 1);
    private static readonly IPen EquatorPen = new Pen(new SolidColorBrush(Color.FromArgb(0x88, 0x77, 0x88, 0x55)), 1);
    private static readonly IPen TrackPen = new Pen(new SolidColorBrush(Color.FromRgb(0xff, 0xcc, 0x33)), 2);
    private static readonly IBrush FootprintFill = new SolidColorBrush(Color.FromArgb(0x33, 0x66, 0xff, 0xaa));
    private static readonly IPen FootprintPen = new Pen(new SolidColorBrush(Color.FromArgb(0xaa, 0x66, 0xff, 0xaa)), 1.5);
    private static readonly IBrush SatBrush = new SolidColorBrush(Color.FromRgb(0x66, 0xff, 0xaa));
    private static readonly IBrush SatGlow = new SolidColorBrush(Color.FromArgb(0x55, 0x66, 0xff, 0xaa));
    private static readonly IBrush ObserverBrush = new SolidColorBrush(Color.FromRgb(0xff, 0x55, 0x55));

    // Coastline polylines in (lon,lat), loaded once from the embedded Natural Earth resource.
    private static List<(double Lon, double Lat)[]>? _coast;
    private static readonly object _coastLock = new();

    private static List<(double Lon, double Lat)[]> Coast()
    {
        if (_coast != null) return _coast;
        lock (_coastLock)
        {
            if (_coast != null) return _coast;
            var list = new List<(double, double)[]>();
            try
            {
                using var s = AssetLoader.Open(new Uri("avares://IcomRigControl.UI/Assets/world-coastline.txt"));
                using var r = new System.IO.StreamReader(s);
                string? line;
                while ((line = r.ReadLine()) != null)
                {
                    if (line.Length == 0) continue;
                    string[] pairs = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    var pts = new List<(double, double)>(pairs.Length);
                    foreach (string p in pairs)
                    {
                        int comma = p.IndexOf(',');
                        if (comma <= 0) continue;
                        if (double.TryParse(p.AsSpan(0, comma), NumberStyles.Float, CultureInfo.InvariantCulture, out double lon) &&
                            double.TryParse(p.AsSpan(comma + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out double lat))
                            pts.Add((lon, lat));
                    }
                    if (pts.Count >= 2) list.Add(pts.ToArray());
                }
            }
            catch { /* no coastline → the map still draws graticule + overlays */ }
            _coast = list;
            return _coast;
        }
    }

    public override void Render(DrawingContext ctx)
    {
        double w = Bounds.Width, h = Bounds.Height;
        if (w < 20 || h < 10) return;

        ctx.FillRectangle(Ocean, new Rect(0, 0, w, h));

        // Graticule every 30°.
        for (int lon = -150; lon <= 150; lon += 30)
        {
            double x = ProjX(lon, w);
            ctx.DrawLine(GridPen, new Point(x, 0), new Point(x, h));
        }
        for (int lat = -60; lat <= 60; lat += 30)
        {
            double y = ProjY(lat, h);
            ctx.DrawLine(lat == 0 ? EquatorPen : GridPen, new Point(0, y), new Point(w, y));
        }

        // Coastlines.
        foreach (var poly in Coast())
            DrawGeoPolyline(ctx, poly, CoastPen, w, h);

        // Footprint (filled small circle around the sub-point).
        var sub = FirstPoint(SubPoint);
        if (sub is { } s && FootprintRadiusDeg > 0.1)
            DrawFootprint(ctx, s.Lat, s.Lon, FootprintRadiusDeg, w, h);

        // Ground track.
        var track = ToPoints(TrackPoints);
        if (track.Count > 1)
        {
            var asLonLat = new (double Lon, double Lat)[track.Count];
            for (int i = 0; i < track.Count; i++) asLonLat[i] = (track[i].Lon, track[i].Lat);
            DrawGeoPolyline(ctx, asLonLat, TrackPen, w, h);
        }

        // Observer marker (red diamond).
        if (FirstPoint(ObserverPoint) is { } obs)
        {
            double ox = ProjX(obs.Lon, w), oy = ProjY(obs.Lat, h);
            var dia = new StreamGeometry();
            using (var g = dia.Open())
            {
                g.BeginFigure(new Point(ox, oy - 6), true);
                g.LineTo(new Point(ox + 6, oy));
                g.LineTo(new Point(ox, oy + 6));
                g.LineTo(new Point(ox - 6, oy));
                g.EndFigure(true);
            }
            ctx.DrawGeometry(ObserverBrush, null, dia);
        }

        // Current satellite sub-point (bright dot).
        if (sub is { } cur)
        {
            double cx = ProjX(cur.Lon, w), cy = ProjY(cur.Lat, h);
            ctx.DrawEllipse(SatGlow, null, new Point(cx, cy), 9, 9);
            ctx.DrawEllipse(SatBrush, null, new Point(cx, cy), 4, 4);
        }
    }

    private static double ProjX(double lon, double w) => (lon + 180.0) / 360.0 * w;
    private static double ProjY(double lat, double h) => (90.0 - lat) / 180.0 * h;

    /// Draw a lon/lat polyline, breaking the line where it wraps across the ±180° antimeridian
    /// (so it doesn't streak all the way across the map).
    private static void DrawGeoPolyline(DrawingContext ctx, (double Lon, double Lat)[] poly, IPen pen, double w, double h)
    {
        var geo = new StreamGeometry();
        using (var g = geo.Open())
        {
            bool open = false;
            double prevX = 0;
            for (int i = 0; i < poly.Length; i++)
            {
                double x = ProjX(poly[i].Lon, w), y = ProjY(poly[i].Lat, h);
                if (!open) { g.BeginFigure(new Point(x, y), false); open = true; }
                else if (Math.Abs(x - prevX) > w / 2.0) { g.EndFigure(false); g.BeginFigure(new Point(x, y), false); }
                else g.LineTo(new Point(x, y));
                prevX = x;
            }
            if (open) g.EndFigure(false);
        }
        ctx.DrawGeometry(null, pen, geo);
    }

    /// Draw the footprint as a filled small circle of angular radius (deg) around (lat,lon),
    /// computed with the spherical destination-point formula and split on antimeridian wrap.
    private static void DrawFootprint(DrawingContext ctx, double latDeg, double lonDeg, double radiusDeg, double w, double h)
    {
        const double d2r = Math.PI / 180.0, r2d = 180.0 / Math.PI;
        double lat1 = latDeg * d2r, lon1 = lonDeg * d2r, d = radiusDeg * d2r;
        var ring = new List<(double Lon, double Lat)>(73);
        for (int b = 0; b <= 360; b += 5)
        {
            double brng = b * d2r;
            double lat2 = Math.Asin(Math.Sin(lat1) * Math.Cos(d) + Math.Cos(lat1) * Math.Sin(d) * Math.Cos(brng));
            double lon2 = lon1 + Math.Atan2(Math.Sin(brng) * Math.Sin(d) * Math.Cos(lat1),
                                            Math.Cos(d) - Math.Sin(lat1) * Math.Sin(lat2));
            double lon = ((lon2 * r2d + 540.0) % 360.0) - 180.0; // normalize to [-180,180]
            ring.Add((lon, lat2 * r2d));
        }

        // Fill (best-effort; split into figures on wrap so the fill doesn't smear across).
        var fill = new StreamGeometry();
        using (var g = fill.Open())
        {
            bool open = false; double prevX = 0;
            foreach (var (lon, lat) in ring)
            {
                double x = ProjX(lon, w), y = ProjY(lat, h);
                if (!open) { g.BeginFigure(new Point(x, y), true); open = true; }
                else if (Math.Abs(x - prevX) > w / 2.0) { g.EndFigure(true); g.BeginFigure(new Point(x, y), true); }
                else g.LineTo(new Point(x, y));
                prevX = x;
            }
            if (open) g.EndFigure(true);
        }
        ctx.DrawGeometry(FootprintFill, FootprintPen, fill);
    }

    private static GeoPoint? FirstPoint(IEnumerable? src)
    {
        if (src is null) return null;
        foreach (object? o in src) if (o is GeoPoint gp) return gp;
        return null;
    }

    private static List<GeoPoint> ToPoints(IEnumerable? src)
    {
        var list = new List<GeoPoint>();
        if (src is null) return list;
        foreach (object? o in src) if (o is GeoPoint gp) list.Add(gp);
        return list;
    }
}
