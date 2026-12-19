using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using IcomRigControl.Services;

namespace IcomRigControl.UI.Views;

/// <summary>
/// What one SWR chart shows. ByFrequency true = SWR against frequency (the
/// analyzer-style curve, X from MinHz to MaxHz); false = SWR over the last
/// WindowSeconds (the trace while the motor or capacitor moves). Marker is the
/// best (lowest) point, drawn as a dashed line with its reading.
/// </summary>
public sealed record SwrChartModel(
    IReadOnlyList<SwrPoint> Points,
    SwrPoint? Marker,
    bool ByFrequency,
    long MinHz = 0,
    long MaxHz = 0,
    DateTimeOffset Now = default,
    double WindowSeconds = 30);

/// Shared SWR scale for the chart and the bar: logarithmic from 1.0 to 6.0, so
/// the part that matters when tuning (1.0 to 2.0) gets most of the room.
public static class SwrScale
{
    public const double Max = 6.0;
    public static readonly double[] Ticks = { 1.0, 1.5, 2.0, 3.0, 6.0 };
    public static double Fraction(double swr) =>
        Math.Clamp(Math.Log(Math.Max(1.0, swr)) / Math.Log(Max), 0, 1);
    public static IBrush ZoneBrush(double swr) =>
        swr < 1.5 ? Good : swr < 2.0 ? Fair : swr < 3.0 ? Caution : Bad;

    public static readonly IBrush Good = new SolidColorBrush(Color.FromRgb(0x33, 0xdd, 0x77));
    public static readonly IBrush Fair = new SolidColorBrush(Color.FromRgb(0xc8, 0xe0, 0x40));
    public static readonly IBrush Caution = new SolidColorBrush(Color.FromRgb(0xf0, 0xa0, 0x20));
    public static readonly IBrush Bad = new SolidColorBrush(Color.FromRgb(0xee, 0x44, 0x44));
}

/// <summary>
/// The Tune window's SWR graph, drawn like a handheld antenna analyzer's screen.
/// Fixed dark "instrument" colors so it reads the same under every theme (like the
/// waterfall). Fed one immutable <see cref="SwrChartModel"/>; repaints on a new one.
/// </summary>
public sealed class SwrChartControl : Control
{
    public static readonly StyledProperty<SwrChartModel?> ModelProperty =
        AvaloniaProperty.Register<SwrChartControl, SwrChartModel?>(nameof(Model));

    public SwrChartModel? Model { get => GetValue(ModelProperty); set => SetValue(ModelProperty, value); }

    private static readonly IBrush Background = new SolidColorBrush(Color.FromRgb(0x05, 0x0d, 0x08));
    private static readonly IBrush GoodZone = new SolidColorBrush(Color.FromArgb(0x26, 0x33, 0xdd, 0x77));
    private static readonly IPen GridPen = new Pen(new SolidColorBrush(Color.FromArgb(0x55, 0x66, 0xcc, 0x88)), 1, new DashStyle(new double[] { 2, 3 }, 0));
    private static readonly IPen TracePen = new Pen(new SolidColorBrush(Color.FromRgb(0x33, 0xff, 0x99)), 2);
    private static readonly IPen MarkerPen = new Pen(new SolidColorBrush(Color.FromRgb(0xff, 0xdd, 0x55)), 1.3, new DashStyle(new double[] { 4, 3 }, 0));
    private static readonly IBrush MarkerBrush = new SolidColorBrush(Color.FromRgb(0xff, 0xdd, 0x55));
    private static readonly IBrush LabelBrush = new SolidColorBrush(Color.FromRgb(0x88, 0xcc, 0xa0));
    private static readonly IBrush DotBrush = new SolidColorBrush(Color.FromRgb(0x33, 0xff, 0x99));

    private const double Left = 38, Right = 10, Top = 10, Bottom = 22;

    static SwrChartControl() => AffectsRender<SwrChartControl>(ModelProperty);

    public override void Render(DrawingContext ctx)
    {
        double w = Bounds.Width, h = Bounds.Height;
        ctx.FillRectangle(Background, new Rect(0, 0, w, h));
        double pw = w - Left - Right, ph = h - Top - Bottom;
        if (pw < 20 || ph < 20) return;

        double Y(double swr) => Top + ph * (1 - SwrScale.Fraction(swr));

        // The "good match" zone (below 1.5:1) and the SWR grid.
        ctx.FillRectangle(GoodZone, new Rect(Left, Y(1.5), pw, Y(1.0) - Y(1.5)));
        foreach (var t in SwrScale.Ticks)
        {
            double y = Y(t);
            ctx.DrawLine(GridPen, new Point(Left, y), new Point(Left + pw, y));
            Label(ctx, t >= SwrScale.Max ? "6+" : t.ToString("0.0#", CultureInfo.InvariantCulture), 4, y - 7);
        }

        var m = Model;
        if (m is null || m.Points.Count == 0)
        {
            Label(ctx, m?.ByFrequency == true
                ? "No readings yet — key a tune carrier, or run a sweep."
                : "No readings yet — key up (tune carrier, or the radio) to see SWR.", Left + 8, Top + ph / 2 - 7);
            DrawXLabels(ctx, m, pw, h);
            return;
        }

        double X(SwrPoint p)
        {
            if (m.ByFrequency)
            {
                double span = Math.Max(1, m.MaxHz - m.MinHz);
                return Left + pw * Math.Clamp((p.FrequencyHz - m.MinHz) / span, 0, 1);
            }
            double age = (m.Now - p.Time).TotalSeconds;
            return Left + pw * Math.Clamp(1 - age / m.WindowSeconds, 0, 1);
        }

        // Trace.
        var geo = new StreamGeometry();
        using (var g = geo.Open())
        {
            bool started = false;
            foreach (var p in m.Points)
            {
                if (!m.ByFrequency && (m.Now - p.Time).TotalSeconds > m.WindowSeconds) continue;
                var pt = new Point(X(p), Y(p.Swr));
                if (!started) { g.BeginFigure(pt, false); started = true; }
                else g.LineTo(pt);
            }
            if (started) g.EndFigure(false);
        }
        ctx.DrawGeometry(null, TracePen, geo);
        if (m.ByFrequency && m.Points.Count <= 60)
            foreach (var p in m.Points)
                ctx.DrawEllipse(DotBrush, null, new Point(X(p), Y(p.Swr)), 2.5, 2.5);

        // Best-point marker.
        if (m.Marker is { } best && (m.ByFrequency || (m.Now - best.Time).TotalSeconds <= m.WindowSeconds))
        {
            double x = X(best), y = Y(best.Swr);
            ctx.DrawLine(MarkerPen, new Point(x, Top), new Point(x, Top + ph));
            ctx.DrawEllipse(MarkerBrush, null, new Point(x, y), 4, 4);
            string text = m.ByFrequency
                ? $"{best.Swr:0.00}:1 @ {best.FrequencyHz / 1e6:0.0000} MHz"
                : $"best {best.Swr:0.00}:1";
            var ft = Text(text, MarkerBrush);
            double lx = Math.Clamp(x + 6, Left, Left + pw - ft.Width);
            ctx.DrawText(ft, new Point(lx, Math.Max(Top, y - 18)));
        }

        DrawXLabels(ctx, m, pw, h);
    }

    private static void DrawXLabels(DrawingContext ctx, SwrChartModel? m, double pw, double h)
    {
        if (m is null) return;
        string left, mid, right;
        if (m.ByFrequency)
        {
            if (m.MaxHz <= m.MinHz) return;
            left = $"{m.MinHz / 1e6:0.000}";
            mid = $"{(m.MinHz + m.MaxHz) / 2 / 1e6:0.000} MHz";
            right = $"{m.MaxHz / 1e6:0.000}";
        }
        else
        {
            left = $"−{m.WindowSeconds:0} s";
            mid = $"−{m.WindowSeconds / 2:0} s";
            right = "now";
        }
        double y = h - Bottom + 4;
        Label(ctx, left, Left, y);
        var midFt = Text(mid, LabelBrush);
        ctx.DrawText(midFt, new Point(Left + pw / 2 - midFt.Width / 2, y));
        var rightFt = Text(right, LabelBrush);
        ctx.DrawText(rightFt, new Point(Left + pw - rightFt.Width, y));
    }

    private static void Label(DrawingContext ctx, string text, double x, double y) =>
        ctx.DrawText(Text(text, LabelBrush), new Point(x, y));

    private static FormattedText Text(string text, IBrush brush) =>
        new(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Typeface.Default, 11, brush);
}

/// <summary>
/// A big horizontal SWR bar (same log scale as the chart): fill colored by zone
/// (green below 1.5, yellow-green to 2, amber to 3, red above), with a gold
/// tick at the best reading so far.
/// </summary>
public sealed class SwrBarControl : Control
{
    public static readonly StyledProperty<double> SwrProperty =
        AvaloniaProperty.Register<SwrBarControl, double>(nameof(Swr), 1.0);
    public static readonly StyledProperty<double> BestProperty =
        AvaloniaProperty.Register<SwrBarControl, double>(nameof(Best), 0);
    public static readonly StyledProperty<bool> LiveProperty =
        AvaloniaProperty.Register<SwrBarControl, bool>(nameof(Live));

    public double Swr { get => GetValue(SwrProperty); set => SetValue(SwrProperty, value); }
    /// Best reading so far; 0 = none yet.
    public double Best { get => GetValue(BestProperty); set => SetValue(BestProperty, value); }
    /// True while readings are coming in (the radio is putting out RF).
    public bool Live { get => GetValue(LiveProperty); set => SetValue(LiveProperty, value); }

    private static readonly IBrush Background = new SolidColorBrush(Color.FromRgb(0x05, 0x0d, 0x08));
    private static readonly IBrush Idle = new SolidColorBrush(Color.FromRgb(0x2a, 0x3a, 0x30));
    private static readonly IPen TickPen = new Pen(new SolidColorBrush(Color.FromArgb(0x88, 0x88, 0xcc, 0xa0)), 1);
    private static readonly IPen BestPen = new Pen(new SolidColorBrush(Color.FromRgb(0xff, 0xdd, 0x55)), 3);
    private static readonly IBrush LabelBrush = new SolidColorBrush(Color.FromRgb(0x88, 0xcc, 0xa0));

    static SwrBarControl() => AffectsRender<SwrBarControl>(SwrProperty, BestProperty, LiveProperty);

    public override void Render(DrawingContext ctx)
    {
        double w = Bounds.Width, h = Bounds.Height;
        ctx.FillRectangle(Background, new Rect(0, 0, w, h));
        double barH = Math.Max(6, h - 18);
        double pad = 6, pw = w - 2 * pad;
        if (pw < 20) return;

        double fill = Live ? Math.Max(0.01, SwrScale.Fraction(Swr)) : 0;
        ctx.FillRectangle(Idle, new Rect(pad, 4, pw, barH - 4));
        if (Live) ctx.FillRectangle(SwrScale.ZoneBrush(Swr), new Rect(pad, 4, pw * fill, barH - 4));

        foreach (var t in SwrScale.Ticks)
        {
            double x = pad + pw * SwrScale.Fraction(t);
            ctx.DrawLine(TickPen, new Point(x, 2), new Point(x, barH + 2));
            var ft = new FormattedText(t >= SwrScale.Max ? "6+" : t.ToString("0.0#", CultureInfo.InvariantCulture),
                CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Typeface.Default, 11, LabelBrush);
            ctx.DrawText(ft, new Point(Math.Clamp(x - ft.Width / 2, 0, w - ft.Width), barH + 2));
        }

        if (Best >= 1.0)
        {
            double x = pad + pw * SwrScale.Fraction(Best);
            ctx.DrawLine(BestPen, new Point(x, 0), new Point(x, barH + 2));
        }
    }
}
