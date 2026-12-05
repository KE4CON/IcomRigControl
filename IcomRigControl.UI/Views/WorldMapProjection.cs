using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Media;
using Avalonia.Platform;

namespace IcomRigControl.UI.Views;

/// <summary>
/// Shared equirectangular-projection helpers and the embedded Natural Earth coastline,
/// used by every in-app world map (the satellite ground track and the NCDXF beacon map)
/// so there is ONE coastline parser and ONE projection — never two copies that can drift.
/// The coastline is real public-domain data (never hand-drawn, never-guess rule); plain
/// custom drawing so the maps read the same under every theme.
/// </summary>
internal static class WorldMapProjection
{
    public static readonly IBrush Ocean = new SolidColorBrush(Color.FromRgb(0x08, 0x16, 0x24));
    public static readonly IPen CoastPen = new Pen(new SolidColorBrush(Color.FromRgb(0x4a, 0x7a, 0x5a)), 1);
    public static readonly IPen GridPen = new Pen(new SolidColorBrush(Color.FromArgb(0x55, 0x55, 0x77, 0x88)), 1);
    public static readonly IPen EquatorPen = new Pen(new SolidColorBrush(Color.FromArgb(0x88, 0x77, 0x88, 0x55)), 1);

    /// <summary>Longitude → x pixel (−180°..+180° spans 0..w).</summary>
    public static double ProjX(double lon, double w) => (lon + 180.0) / 360.0 * w;
    /// <summary>Latitude → y pixel (+90°..−90° spans 0..h).</summary>
    public static double ProjY(double lat, double h) => (90.0 - lat) / 180.0 * h;

    // Coastline polylines in (lon,lat), loaded once from the embedded resource.
    private static List<(double Lon, double Lat)[]>? _coast;
    private static readonly object _coastLock = new();

    public static List<(double Lon, double Lat)[]> Coast()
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

    /// <summary>Draw the ocean fill, a 30° graticule, and the coastlines — the common backdrop.</summary>
    public static void DrawBackdrop(DrawingContext ctx, double w, double h)
    {
        ctx.FillRectangle(Ocean, new Rect(0, 0, w, h));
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
        foreach (var poly in Coast())
            DrawGeoPolyline(ctx, poly, CoastPen, w, h);
    }

    /// <summary>
    /// Draw a lon/lat polyline, breaking the line where it wraps across the ±180°
    /// antimeridian (so it doesn't streak all the way across the map).
    /// </summary>
    public static void DrawGeoPolyline(DrawingContext ctx, (double Lon, double Lat)[] poly, IPen pen, double w, double h)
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
}
