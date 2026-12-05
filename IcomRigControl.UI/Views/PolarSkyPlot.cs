using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

/// <summary>
/// A polar "sky plot" (az/el radar): the center is straight up (90° elevation), the rim is the
/// horizon (0°), north is at the top and azimuth runs clockwise. Draws the elevation rings and
/// the N/E/S/W cardinals, the selected pass's track (faint arc), and the satellite's current
/// position (a bright dot). This is the compass-style "where do I point the antenna" picture;
/// the world ground-track map is a separate, later view.
///
/// A plain custom-drawn <see cref="Control"/> (not a templated control): it binds two point
/// collections and repaints when either changes. Colors are fixed scope-style greens so it reads
/// the same under every app theme, like the waterfall.
/// </summary>
public sealed class PolarSkyPlot : Control
{
    public static readonly StyledProperty<IEnumerable?> TrackPointsProperty =
        AvaloniaProperty.Register<PolarSkyPlot, IEnumerable?>(nameof(TrackPoints));

    public static readonly StyledProperty<IEnumerable?> CurrentPointProperty =
        AvaloniaProperty.Register<PolarSkyPlot, IEnumerable?>(nameof(CurrentPoint));

    public IEnumerable? TrackPoints
    {
        get => GetValue(TrackPointsProperty);
        set => SetValue(TrackPointsProperty, value);
    }

    public IEnumerable? CurrentPoint
    {
        get => GetValue(CurrentPointProperty);
        set => SetValue(CurrentPointProperty, value);
    }

    static PolarSkyPlot()
    {
        // AffectsRender covers a change of the bound collection *instance*. But the view-model
        // keeps the same ObservableCollection and mutates it each tick (clear + add), so we must
        // ALSO listen for collection changes and repaint — otherwise the satellite dot and track
        // would draw once and then never move. (CLAUDE.md: custom-drawn controls sometimes need
        // an explicit InvalidateVisual().)
        AffectsRender<PolarSkyPlot>(TrackPointsProperty, CurrentPointProperty);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TrackPointsProperty || change.Property == CurrentPointProperty)
        {
            if (change.OldValue is INotifyCollectionChanged oldC) oldC.CollectionChanged -= OnCollectionChanged;
            if (change.NewValue is INotifyCollectionChanged newC) newC.CollectionChanged += OnCollectionChanged;
        }
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => InvalidateVisual();

    private static readonly IBrush Background = new SolidColorBrush(Color.FromRgb(0x05, 0x10, 0x0A));
    private static readonly IPen GridPen = new Pen(new SolidColorBrush(Color.FromRgb(0x2a, 0x5a, 0x3a)), 1);
    private static readonly IPen RimPen = new Pen(new SolidColorBrush(Color.FromRgb(0x3a, 0x8a, 0x55)), 1.5);
    private static readonly IBrush LabelBrush = new SolidColorBrush(Color.FromRgb(0x7a, 0xcf, 0x9a));
    private static readonly IPen TrackPen = new Pen(new SolidColorBrush(Color.FromRgb(0x33, 0xaa, 0x66)), 2);
    private static readonly IBrush SatBrush = new SolidColorBrush(Color.FromRgb(0x66, 0xff, 0xaa));
    private static readonly IBrush SatGlow = new SolidColorBrush(Color.FromArgb(0x55, 0x66, 0xff, 0xaa));

    public override void Render(DrawingContext ctx)
    {
        double w = Bounds.Width, h = Bounds.Height;
        if (w < 10 || h < 10) return;

        double cx = w / 2.0, cy = h / 2.0;
        double radius = Math.Min(w, h) / 2.0 - 16;
        if (radius < 10) return;

        ctx.FillRectangle(Background, new Rect(0, 0, w, h));

        // Elevation rings: 0 (rim), 30, 60; 90 is the center point.
        for (int el = 0; el < 90; el += 30)
        {
            double r = radius * (90 - el) / 90.0;
            ctx.DrawEllipse(null, el == 0 ? RimPen : GridPen, new Point(cx, cy), r, r);
        }

        // Cross-hairs through the cardinals.
        ctx.DrawLine(GridPen, new Point(cx, cy - radius), new Point(cx, cy + radius));
        ctx.DrawLine(GridPen, new Point(cx - radius, cy), new Point(cx + radius, cy));

        // Cardinal labels.
        DrawLabel(ctx, "N", cx, cy - radius - 13);
        DrawLabel(ctx, "S", cx, cy + radius + 1);
        DrawLabel(ctx, "E", cx + radius + 7, cy - 8);
        DrawLabel(ctx, "W", cx - radius - 9, cy - 8);

        // Pass track (faint arc).
        var track = ToPoints(TrackPoints);
        if (track.Count > 1)
        {
            var geo = new StreamGeometry();
            using (var g = geo.Open())
            {
                g.BeginFigure(Project(track[0], cx, cy, radius), false);
                for (int i = 1; i < track.Count; i++)
                    g.LineTo(Project(track[i], cx, cy, radius));
            }
            ctx.DrawGeometry(null, TrackPen, geo);
        }

        // Current satellite position.
        var cur = ToPoints(CurrentPoint);
        if (cur.Count > 0)
        {
            Point p = Project(cur[0], cx, cy, radius);
            ctx.DrawEllipse(SatGlow, null, p, 10, 10);
            ctx.DrawEllipse(SatBrush, null, p, 4.5, 4.5);
        }
    }

    private static Point Project(SkyPoint sp, double cx, double cy, double radius)
    {
        double el = Math.Clamp(sp.ElevationDeg, 0, 90);
        double r = radius * (90 - el) / 90.0;
        double azRad = sp.AzimuthDeg * Math.PI / 180.0;
        return new Point(cx + r * Math.Sin(azRad), cy - r * Math.Cos(azRad));
    }

    private static List<SkyPoint> ToPoints(IEnumerable? source)
    {
        var list = new List<SkyPoint>();
        if (source is null) return list;
        foreach (object? o in source)
            if (o is SkyPoint sp) list.Add(sp);
        return list;
    }

    private void DrawLabel(DrawingContext ctx, string text, double x, double y)
    {
        var ft = new FormattedText(text, System.Globalization.CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight, Typeface.Default, 12, LabelBrush);
        ctx.DrawText(ft, new Point(x - ft.Width / 2, y));
    }
}
