using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using IcomRigControl.RigModel;
using System.Collections.Generic;

namespace IcomRigControl.UI.Views;

/// <summary>
/// A needle meter for the Console layout's SIGNAL box, the other choice to the segmented bar (Settings >
/// Appearance > Signal meter). Our own plain design. Like a radio's meter face it carries two scales
/// (Jim, 2026-12-24): the S scale on the outer arc and, on the inner arc, the scale of the transmit meter
/// picked with PO / SWR / ALC / Vd / Id. The inner scale is drawn in the picked color (PickedBrush) with its
/// name in large bold letters, so a click on PO / SWR / ... visibly changes the face at once, even while
/// receiving (Jim, 2026-12-24: a faded inner scale looked as if the buttons did nothing). The inner scale
/// is never dimmed; the outer S scale is dimmed a little while transmitting, and the caption under the
/// meter (RadioPanelViewModel.NeedleCaption) says in words which scale the needle reads. Each scale's marks come from RigModel MeterBars at the same 0..1 positions as the bars, so the
/// needle, the bar and the numbers always agree. The red part of a scale starts at its first "hot" mark.
/// Colors come from the theme through the brush properties.
/// </summary>
public sealed class NeedleMeterControl : Control
{
    public static readonly StyledProperty<double> FractionProperty =
        AvaloniaProperty.Register<NeedleMeterControl, double>(nameof(Fraction));
    public static readonly StyledProperty<IReadOnlyList<MeterTick>?> UpperTicksProperty =
        AvaloniaProperty.Register<NeedleMeterControl, IReadOnlyList<MeterTick>?>(nameof(UpperTicks), MeterBars.SScaleTicks);
    public static readonly StyledProperty<IReadOnlyList<MeterTick>?> LowerTicksProperty =
        AvaloniaProperty.Register<NeedleMeterControl, IReadOnlyList<MeterTick>?>(nameof(LowerTicks));
    public static readonly StyledProperty<string?> UpperNameProperty =
        AvaloniaProperty.Register<NeedleMeterControl, string?>(nameof(UpperName), "S");
    public static readonly StyledProperty<string?> LowerNameProperty =
        AvaloniaProperty.Register<NeedleMeterControl, string?>(nameof(LowerName));
    public static readonly StyledProperty<bool> LowerActiveProperty =
        AvaloniaProperty.Register<NeedleMeterControl, bool>(nameof(LowerActive));
    public static readonly StyledProperty<IBrush?> ScaleBrushProperty =
        AvaloniaProperty.Register<NeedleMeterControl, IBrush?>(nameof(ScaleBrush), Brushes.Gray);
    public static readonly StyledProperty<IBrush?> HotBrushProperty =
        AvaloniaProperty.Register<NeedleMeterControl, IBrush?>(nameof(HotBrush), Brushes.OrangeRed);
    public static readonly StyledProperty<IBrush?> NeedleBrushProperty =
        AvaloniaProperty.Register<NeedleMeterControl, IBrush?>(nameof(NeedleBrush), Brushes.Orange);
    public static readonly StyledProperty<IBrush?> PickedBrushProperty =
        AvaloniaProperty.Register<NeedleMeterControl, IBrush?>(nameof(PickedBrush), Brushes.DarkOrange);
    public static readonly StyledProperty<IBrush?> FaceBrushProperty =
        AvaloniaProperty.Register<NeedleMeterControl, IBrush?>(nameof(FaceBrush));

    /// Where the needle points, 0..1 along whichever scale is active.
    public double Fraction { get => GetValue(FractionProperty); set => SetValue(FractionProperty, value); }
    /// Marks of the outer scale (the S scale by default).
    public IReadOnlyList<MeterTick>? UpperTicks { get => GetValue(UpperTicksProperty); set => SetValue(UpperTicksProperty, value); }
    /// Marks of the inner scale (the selected transmit meter); none = one scale only.
    public IReadOnlyList<MeterTick>? LowerTicks { get => GetValue(LowerTicksProperty); set => SetValue(LowerTicksProperty, value); }
    public string? UpperName { get => GetValue(UpperNameProperty); set => SetValue(UpperNameProperty, value); }
    public string? LowerName { get => GetValue(LowerNameProperty); set => SetValue(LowerNameProperty, value); }
    /// True while the needle reads the inner scale (transmitting); false while it reads the S scale.
    public bool LowerActive { get => GetValue(LowerActiveProperty); set => SetValue(LowerActiveProperty, value); }
    public IBrush? ScaleBrush { get => GetValue(ScaleBrushProperty); set => SetValue(ScaleBrushProperty, value); }
    public IBrush? HotBrush { get => GetValue(HotBrushProperty); set => SetValue(HotBrushProperty, value); }
    public IBrush? NeedleBrush { get => GetValue(NeedleBrushProperty); set => SetValue(NeedleBrushProperty, value); }
    /// Color of the inner (picked transmit meter) scale and its name.
    public IBrush? PickedBrush { get => GetValue(PickedBrushProperty); set => SetValue(PickedBrushProperty, value); }
    public IBrush? FaceBrush { get => GetValue(FaceBrushProperty); set => SetValue(FaceBrushProperty, value); }

    // Half the swing of the needle, either side of straight up.
    private const double HalfSweepDegrees = 40;
    // Room between the two arcs for the inner scale's numbers.
    private const double ArcGap = 22;
    // How strongly the scale the needle is NOT reading is drawn: dimmed a little, never so faint that a
    // changed scale goes unnoticed.
    public const double FadedOpacity = 0.6;

    static NeedleMeterControl() =>
        AffectsRender<NeedleMeterControl>(FractionProperty, UpperTicksProperty, LowerTicksProperty, UpperNameProperty,
                                          LowerNameProperty, LowerActiveProperty, ScaleBrushProperty,
                                          HotBrushProperty, NeedleBrushProperty, PickedBrushProperty,
                                          FaceBrushProperty);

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

        bool two = LowerTicks is { Count: > 0 };
        // Pivot well below the bottom edge, so each arc is a wide, shallow bow that fits the box. The outer
        // arc's top sits 24 px down (room for its numbers above it); its ends stay above the inner arc.
        double half = HalfSweepDegrees * Math.PI / 180;
        double bottomRoom = two ? ArcGap + 28 : 10;
        double arcR = Math.Min((w - 50) / 2 / Math.Sin(half), (h - 24 - bottomRoom) / (1 - Math.Cos(half)));
        var pivot = new Point(w / 2, 24 + arcR);

        DrawScale(ctx, pivot, arcR, UpperTicks, UpperName, outside: true, faded: two && LowerActive, ScaleBrush);
        if (two) DrawScale(ctx, pivot, arcR - ArcGap, LowerTicks, LowerName, outside: false, faded: false,
                           PickedBrush ?? ScaleBrush);

        // The needle, from the bottom edge (the pivot itself is hidden below the box) to past the outer arc.
        double a = AngleFor(Fraction);
        double baseR = (pivot.Y - (h - 2)) / Math.Cos(a);
        var needlePen = new Pen(NeedleBrush, 2, lineCap: PenLineCap.Round);
        ctx.DrawLine(needlePen, Polar(pivot, a, Math.Max(baseR, 0)), Polar(pivot, a, arcR + 6));
    }

    private static Point Polar(Point pivot, double angle, double r) =>
        new(pivot.X + r * Math.Sin(angle), pivot.Y - r * Math.Cos(angle));

    private void DrawScale(DrawingContext ctx, Point pivot, double r, IReadOnlyList<MeterTick>? ticks, string? name,
                           bool outside, bool faded, IBrush? color)
    {
        if (ticks is null || ticks.Count == 0) return;
        using var _ = ctx.PushOpacity(faded ? FadedOpacity : 1);

        double hotFrom = 2;
        foreach (var t in ticks) if (t.Hot) { hotFrom = Math.Min(hotFrom, t.At); }
        var scalePen = new Pen(color, outside ? 1.5 : 2);
        var hotPen = new Pen(HotBrush ?? color, 3);
        DrawArc(ctx, scalePen, pivot, r, 0, Math.Min(hotFrom, 1));
        if (hotFrom < 1) DrawArc(ctx, hotPen, pivot, r, hotFrom, 1);

        double dir = outside ? 1 : -1;       // marks and numbers outside (above) or inside (below) the arc
        var typeface = new Typeface(FontFamily.Default);
        foreach (var t in ticks)
        {
            double a = AngleFor(t.At);
            var brush = t.Hot ? HotBrush ?? color : color;
            ctx.DrawLine(new Pen(brush, 1.5), Polar(pivot, a, r), Polar(pivot, a, r + dir * 6));
            var ft = new FormattedText(t.Label, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, outside ? 10 : 11, brush);
            var p = Polar(pivot, a, r + dir * 14);
            ctx.DrawText(ft, new Point(p.X - ft.Width / 2, p.Y - ft.Height / 2));
        }

        if (!string.IsNullOrEmpty(name))
        {
            // The scale's name just left of its first mark, in bold, so it is always clear which scale to read.
            // The inner (picked) scale's name is larger, so a click on PO / SWR / ... is seen at once.
            var ft = new FormattedText(name, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                                       new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Bold),
                                       outside ? 10 : 13, color);
            var p = Polar(pivot, AngleFor(0), r);
            ctx.DrawText(ft, new Point(p.X - ft.Width - 6, p.Y - ft.Height / 2));
        }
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
                var p = Polar(pivot, AngleFor(from + (to - from) * i / steps), r);
                if (i == 0) g.BeginFigure(p, false); else g.LineTo(p);
            }
            g.EndFigure(false);
        }
        ctx.DrawGeometry(null, pen, geo);
    }
}
