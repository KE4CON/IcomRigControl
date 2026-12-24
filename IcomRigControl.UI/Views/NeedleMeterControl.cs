using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace IcomRigControl.UI.Views;

/// <summary>
/// A needle meter for the Console layout's SIGNAL box, the other choice to the segmented bar (Settings >
/// Appearance > Signal meter). Our own plain design: one arc with tick marks, S-unit numbers above it,
/// the part past S9 drawn in <see cref="HotBrush"/>, and a needle from a pivot below the arc.
/// It takes the SAME 0..1 <see cref="Fraction"/> as the bar (MeterBars.SMeter: S1-S9 fill the first
/// 60 %, +60 dB the end), so the two always agree. Colors come from the theme through the brush
/// properties.
/// </summary>
public sealed class NeedleMeterControl : Control
{
    public static readonly StyledProperty<double> FractionProperty =
        AvaloniaProperty.Register<NeedleMeterControl, double>(nameof(Fraction));
    public static readonly StyledProperty<double> HotFromProperty =
        AvaloniaProperty.Register<NeedleMeterControl, double>(nameof(HotFrom), 0.6);
    public static readonly StyledProperty<IBrush?> ScaleBrushProperty =
        AvaloniaProperty.Register<NeedleMeterControl, IBrush?>(nameof(ScaleBrush), Brushes.Gray);
    public static readonly StyledProperty<IBrush?> HotBrushProperty =
        AvaloniaProperty.Register<NeedleMeterControl, IBrush?>(nameof(HotBrush), Brushes.OrangeRed);
    public static readonly StyledProperty<IBrush?> NeedleBrushProperty =
        AvaloniaProperty.Register<NeedleMeterControl, IBrush?>(nameof(NeedleBrush), Brushes.Orange);
    public static readonly StyledProperty<IBrush?> FaceBrushProperty =
        AvaloniaProperty.Register<NeedleMeterControl, IBrush?>(nameof(FaceBrush));

    /// Where the needle points, 0..1 along the scale.
    public double Fraction { get => GetValue(FractionProperty); set => SetValue(FractionProperty, value); }
    /// Fraction of the scale from which the arc is drawn in <see cref="HotBrush"/> (S9 = 0.6).
    public double HotFrom { get => GetValue(HotFromProperty); set => SetValue(HotFromProperty, value); }
    public IBrush? ScaleBrush { get => GetValue(ScaleBrushProperty); set => SetValue(ScaleBrushProperty, value); }
    public IBrush? HotBrush { get => GetValue(HotBrushProperty); set => SetValue(HotBrushProperty, value); }
    public IBrush? NeedleBrush { get => GetValue(NeedleBrushProperty); set => SetValue(NeedleBrushProperty, value); }
    public IBrush? FaceBrush { get => GetValue(FaceBrushProperty); set => SetValue(FaceBrushProperty, value); }

    // The scale's numbers and where they sit, on the bar's own scale (MeterBars.SMeter).
    private static readonly (string Text, double At, bool Hot)[] Labels =
    {
        ("1", 1 / 9.0 * 0.6, false), ("3", 3 / 9.0 * 0.6, false), ("5", 5 / 9.0 * 0.6, false),
        ("7", 7 / 9.0 * 0.6, false), ("9", 0.6, false),
        ("+20", 0.6 + 0.4 / 3, true), ("+40", 0.6 + 0.8 / 3, true), ("+60", 1.0, true),
    };

    // Half the swing of the needle, either side of straight up.
    private const double HalfSweepDegrees = 40;

    static NeedleMeterControl() =>
        AffectsRender<NeedleMeterControl>(FractionProperty, HotFromProperty, ScaleBrushProperty,
                                          HotBrushProperty, NeedleBrushProperty, FaceBrushProperty);

    /// The needle angle in radians for a scale fraction, 0 = straight up (pure, for tests and drawing).
    public static double AngleFor(double fraction)
    {
        double f = double.IsNaN(fraction) ? 0 : Math.Clamp(fraction, 0, 1);
        return (f * 2 - 1) * HalfSweepDegrees * Math.PI / 180;
    }

    public override void Render(DrawingContext ctx)
    {
        double w = Bounds.Width, h = Bounds.Height;
        if (w < 40 || h < 30) return;

        if (FaceBrush is not null) ctx.DrawRectangle(FaceBrush, null, new Rect(0, 0, w, h), 6, 6);

        // Pivot well below the bottom edge, so the arc is a wide, shallow bow that fits the box.
        double half = HalfSweepDegrees * Math.PI / 180;
        // The arc's ends sit near the bottom edge; 24 px above it leaves room for the numbers.
        double arcR = Math.Min((w - 50) / 2 / Math.Sin(half), (h - 34) / (1 - Math.Cos(half)));
        var pivot = new Point(w / 2, 24 + arcR);

        Point At(double fraction, double r)
        {
            double a = AngleFor(fraction);
            return new Point(pivot.X + r * Math.Sin(a), pivot.Y - r * Math.Cos(a));
        }

        var scalePen = new Pen(ScaleBrush, 1.5);
        var hotPen = new Pen(HotBrush ?? ScaleBrush, 3);
        DrawArc(ctx, scalePen, pivot, arcR, 0, Math.Min(HotFrom, 1));
        if (HotFrom < 1) DrawArc(ctx, hotPen, pivot, arcR, HotFrom, 1);

        // Ticks: one per S-unit up to S9, then every 10 dB to +60.
        for (int s = 0; s <= 9; s++)
        {
            double f = s / 9.0 * 0.6;
            ctx.DrawLine(s % 2 == 1 ? scalePen : new Pen(ScaleBrush, 1), At(f, arcR), At(f, arcR + (s % 2 == 1 ? 7 : 4)));
        }
        for (int db = 10; db <= 60; db += 10)
        {
            double f = 0.6 + db / 60.0 * 0.4;
            ctx.DrawLine(new Pen(HotBrush ?? ScaleBrush, db % 20 == 0 ? 1.5 : 1), At(f, arcR), At(f, arcR + (db % 20 == 0 ? 7 : 4)));
        }

        var typeface = new Typeface(FontFamily.Default);
        foreach (var (text, at, hot) in Labels)
        {
            var ft = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, 10,
                                       hot ? HotBrush ?? ScaleBrush : ScaleBrush);
            var p = At(at, arcR + 15);
            ctx.DrawText(ft, new Point(p.X - ft.Width / 2, p.Y - ft.Height / 2));
        }

        // The needle, from just above the bottom edge (the pivot itself is hidden below the box).
        double baseR = (pivot.Y - (h - 2)) / Math.Cos(AngleFor(Fraction)); // ends on the bottom edge
        var needlePen = new Pen(NeedleBrush, 2, lineCap: PenLineCap.Round);
        ctx.DrawLine(needlePen, At(Fraction, Math.Max(baseR, 0)), At(Fraction, arcR + 6));
    }

    private static void DrawArc(DrawingContext ctx, IPen pen, Point pivot, double r, double from, double to)
    {
        if (to <= from) return;
        var geo = new StreamGeometry();
        using (var g = geo.Open())
        {
            const int steps = 32;
            for (int i = 0; i <= steps; i++)
            {
                double a = AngleFor(from + (to - from) * i / steps);
                var p = new Point(pivot.X + r * Math.Sin(a), pivot.Y - r * Math.Cos(a));
                if (i == 0) g.BeginFigure(p, false); else g.LineTo(p);
            }
            g.EndFigure(false);
        }
        ctx.DrawGeometry(null, pen, geo);
    }
}
