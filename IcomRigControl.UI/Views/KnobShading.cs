using System;
using Avalonia;
using Avalonia.Media;

namespace IcomRigControl.UI.Views;

/// <summary>
/// The raised, three-dimensional look shared by the Console's small level knobs and its main tuning dial
/// (Jim, 2026-12-24: "can you make the knobs more 3D looking?"). Everything is drawn from the theme's own
/// face color, lightened and darkened, so the knobs suit every theme in light and dark mode: a soft
/// shadow under the knob, a bevelled rim lit from the top left, and a face that is lighter at the top
/// left and darker at the bottom right, like a real knob under a desk lamp. Looks only: nothing here
/// changes how a knob turns.
/// </summary>
internal static class KnobShading
{
    /// The theme color of a brush, or a neutral gray when it is not a plain color.
    public static Color ColorOf(IBrush? brush) =>
        brush is ISolidColorBrush s ? s.Color : Color.FromRgb(0x80, 0x80, 0x80);

    /// A color moved towards white (amount &gt; 0) or black (amount &lt; 0), keeping its alpha.
    public static Color Shade(Color c, double amount)
    {
        amount = Math.Clamp(amount, -1, 1);
        byte Mix(byte v) => amount >= 0
            ? (byte)Math.Round(v + (255 - v) * amount)
            : (byte)Math.Round(v * (1 + amount));
        return Color.FromArgb(c.A, Mix(c.R), Mix(c.G), Mix(c.B));
    }

    /// True for a dark face color, where the highlight must be stronger to show.
    private static bool IsDark(Color c) => (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) < 110;

    /// <summary>
    /// Draws a raised knob body at <paramref name="c"/> with outer radius <paramref name="r"/>: the
    /// shadow, the bevelled rim and a domed face of radius <paramref name="faceFraction"/> × r.
    /// </summary>
    public static void DrawRaised(DrawingContext ctx, Point c, double r, Color face, Color rim, double faceFraction = 0.82)
    {
        bool dark = IsDark(face);
        double lift = dark ? 0.5 : 0.6;     // how much lighter the lit side is
        double sink = dark ? -0.5 : -0.35;   // how much darker the shaded side is

        // Soft shadow, a little below and right, as if lit from the top left.
        double off = Math.Max(1, r * 0.08);
        ctx.DrawEllipse(new SolidColorBrush(Color.FromArgb(dark ? (byte)0x90 : (byte)0x55, 0, 0, 0)), null,
                        new Point(c.X + off * 0.6, c.Y + off), r, r);

        // Bevelled rim: lit at the top left, shaded at the bottom right.
        var rimBrush = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0.15, 0.0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0.85, 1.0, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Shade(face, lift), 0),
                new GradientStop(face, 0.5),
                new GradientStop(Shade(face, sink), 1),
            },
        };
        ctx.DrawEllipse(rimBrush, new Pen(new SolidColorBrush(Shade(rim, dark ? -0.2 : -0.1)), 1), c, r, r);

        // Domed face: the highlight sits up and to the left of center.
        double fr = r * faceFraction;
        var faceBrush = new RadialGradientBrush
        {
            Center = new RelativePoint(0.38, 0.32, RelativeUnit.Relative),
            GradientOrigin = new RelativePoint(0.35, 0.28, RelativeUnit.Relative),
            RadiusX = new RelativeScalar(0.75, RelativeUnit.Relative),
            RadiusY = new RelativeScalar(0.75, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Shade(face, lift * 0.9), 0),
                new GradientStop(face, 0.55),
                new GradientStop(Shade(face, sink * 0.7), 1),
            },
        };
        // A thin dark line where the face meets the rim, so the face reads as a separate step.
        ctx.DrawEllipse(faceBrush, new Pen(new SolidColorBrush(Color.FromArgb(0x50, 0, 0, 0)), 1), c, fr, fr);
    }

    /// A pen for the pointer mark with a darker outline under it, so the mark stays easy to read on a
    /// shaded face at the small knob size.
    public static void DrawPointer(DrawingContext ctx, Point from, Point to, IBrush? brush, double width)
    {
        ctx.DrawLine(new Pen(new SolidColorBrush(Color.FromArgb(0x70, 0, 0, 0)), width + 2, lineCap: PenLineCap.Round), from, to);
        ctx.DrawLine(new Pen(brush ?? Brushes.White, width, lineCap: PenLineCap.Round), from, to);
    }
}
