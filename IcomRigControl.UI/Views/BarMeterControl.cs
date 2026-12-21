using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace IcomRigControl.UI.Views;

/// <summary>
/// A segmented bar meter for the Console layout, in the style of the radios' own bar meters: a row of
/// small blocks, lit from the left up to <see cref="Fraction"/>. Blocks at or beyond <see cref="HotFrom"/>
/// light in <see cref="HotBrush"/> (for example the S-meter above S9). Colors come from the theme
/// through the brush properties, so it follows every theme.
/// </summary>
public sealed class BarMeterControl : Control
{
    public static readonly StyledProperty<double> FractionProperty =
        AvaloniaProperty.Register<BarMeterControl, double>(nameof(Fraction));
    public static readonly StyledProperty<int> SegmentsProperty =
        AvaloniaProperty.Register<BarMeterControl, int>(nameof(Segments), 30);
    public static readonly StyledProperty<double> HotFromProperty =
        AvaloniaProperty.Register<BarMeterControl, double>(nameof(HotFrom), 2.0);
    public static readonly StyledProperty<IBrush?> OnBrushProperty =
        AvaloniaProperty.Register<BarMeterControl, IBrush?>(nameof(OnBrush), Brushes.Orange);
    public static readonly StyledProperty<IBrush?> HotBrushProperty =
        AvaloniaProperty.Register<BarMeterControl, IBrush?>(nameof(HotBrush), Brushes.OrangeRed);
    public static readonly StyledProperty<IBrush?> OffBrushProperty =
        AvaloniaProperty.Register<BarMeterControl, IBrush?>(nameof(OffBrush), Brushes.DimGray);

    /// How much of the bar is lit, 0..1.
    public double Fraction { get => GetValue(FractionProperty); set => SetValue(FractionProperty, value); }
    /// Number of blocks.
    public int Segments { get => GetValue(SegmentsProperty); set => SetValue(SegmentsProperty, value); }
    /// Fraction of the bar from which lit blocks use <see cref="HotBrush"/> (above 1 = never).
    public double HotFrom { get => GetValue(HotFromProperty); set => SetValue(HotFromProperty, value); }
    public IBrush? OnBrush { get => GetValue(OnBrushProperty); set => SetValue(OnBrushProperty, value); }
    public IBrush? HotBrush { get => GetValue(HotBrushProperty); set => SetValue(HotBrushProperty, value); }
    public IBrush? OffBrush { get => GetValue(OffBrushProperty); set => SetValue(OffBrushProperty, value); }

    static BarMeterControl() =>
        AffectsRender<BarMeterControl>(FractionProperty, SegmentsProperty, HotFromProperty,
                                       OnBrushProperty, HotBrushProperty, OffBrushProperty);

    public override void Render(DrawingContext ctx)
    {
        double w = Bounds.Width, h = Bounds.Height;
        int n = Math.Max(1, Segments);
        const double gap = 3;
        double seg = (w - gap * (n - 1)) / n;
        if (seg <= 0.5 || h <= 0) return;

        double f = double.IsNaN(Fraction) ? 0 : Math.Clamp(Fraction, 0, 1);
        int lit = (int)Math.Round(f * n);
        for (int i = 0; i < n; i++)
        {
            bool on = i < lit;
            bool hot = (i + 0.5) / n >= HotFrom;
            IBrush? brush = on ? (hot ? HotBrush : OnBrush) : OffBrush;
            if (brush is null) continue;
            ctx.DrawRectangle(brush, null, new Rect(i * (seg + gap), 0, seg, h), 2, 2);
        }
    }
}
