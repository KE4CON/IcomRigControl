using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace IcomRigControl.UI.Views;

/// <summary>
/// An immutable snapshot of the receive filter shape, all values live from the radio.
/// Pbt1/Pbt2/NotchPos are -1..+1 (0 = centered, as the radio's twin-PBT / notch controls
/// report 128 = center). NotchWidth is 0 = WIDE, 1 = MID, 2 = NAR. SoftShape true = SOFT
/// DSP skirt (false = SHARP). BaseWidth is a nominal fraction of the display for the mode.
/// </summary>
public sealed record PassbandModel(
    double Pbt1, double Pbt2, double NotchPos,
    bool NotchOn, int NotchWidth, bool SoftShape, double BaseWidth);

/// <summary>
/// A compact, live SCHEMATIC of the receive passband — the shape of the IF/DSP filter as the
/// twin PBT, manual notch, filter shape (SHARP/SOFT) and notch width set it, drawn the way the
/// radio's own FILTER screen shows it. It is a shape, not a calibrated Hz plot (clearly labeled
/// as such). Fed one immutable <see cref="PassbandModel"/> via the <see cref="Model"/> property;
/// repaints via AffectsRender when a new model is assigned. Fixed scope colors so it reads the
/// same under every theme, matching the waterfall / spectrum trace.
/// </summary>
public sealed class PassbandControl : Control
{
    public static readonly StyledProperty<PassbandModel?> ModelProperty =
        AvaloniaProperty.Register<PassbandControl, PassbandModel?>(nameof(Model));

    public PassbandModel? Model { get => GetValue(ModelProperty); set => SetValue(ModelProperty, value); }

    // How far (as a fraction of the display width) a fully-rotated PBT control shifts an edge.
    private const double ShiftRange = 0.34;

    private static readonly IBrush Background = new SolidColorBrush(Color.FromRgb(0x05, 0x0d, 0x08));
    private static readonly IBrush PassFill = new SolidColorBrush(Color.FromArgb(0x66, 0x00, 0xcc, 0x66));
    private static readonly IPen PassPen = new Pen(new SolidColorBrush(Color.FromRgb(0x33, 0xff, 0x99)), 1.4);
    private static readonly IPen CenterPen = new Pen(new SolidColorBrush(Color.FromArgb(0x99, 0xff, 0xdd, 0x55)), 1, new DashStyle(new double[] { 2, 2 }, 0));
    private static readonly IPen NotchPen = new Pen(new SolidColorBrush(Color.FromRgb(0xff, 0x66, 0x66)), 1.3);
    private static readonly IBrush NotchCut = Background;
    private static readonly IBrush LabelBrush = new SolidColorBrush(Color.FromRgb(0x66, 0xcc, 0x88));

    static PassbandControl() => AffectsRender<PassbandControl>(ModelProperty);

    public override void Render(DrawingContext ctx)
    {
        double w = Bounds.Width, h = Bounds.Height;
        ctx.FillRectangle(Background, new Rect(0, 0, w, h));
        if (w <= 2 || h <= 2) return;

        double baseY = h - 2;          // the "floor" of the filter
        double topY = 3;               // the flat top of the passband
        double cx = 0.5 * w;           // dial / center marker

        // Dial-frequency center marker (dashed).
        ctx.DrawLine(CenterPen, new Point(cx, 0), new Point(cx, h));

        var m = Model;
        if (m is null) return;

        double half = Math.Clamp(m.BaseWidth, 0.05, 1.0) / 2.0;
        // Twin PBT: the overlap of two copies of the filter, each moved by half its PBT's shift
        // (Services ControlReadouts.PbtEdgeShifts, after wfview: community, approximate). Moving both
        // knobs together slides the passband; moving them apart narrows it; it never gets wider.
        var (lowShift, highShift) = IcomRigControl.Services.ControlReadouts.PbtEdgeShifts(m.Pbt1, m.Pbt2);
        double lowFrac = 0.5 - half + lowShift * half;
        double highFrac = 0.5 + half + highShift * half;
        // If the operator has over-narrowed with the twin PBT, show a thin sliver rather than
        // an inside-out shape.
        if (highFrac - lowFrac < 0.03)
        {
            double mid = (lowFrac + highFrac) / 2;
            lowFrac = mid - 0.015;
            highFrac = mid + 0.015;
        }
        lowFrac = Math.Clamp(lowFrac, 0.015, 0.985);
        highFrac = Math.Clamp(highFrac, 0.015, 0.985);

        double skirt = (m.SoftShape ? 0.11 : 0.03) * w;   // SOFT = gentle slopes, SHARP = steep
        double lx = lowFrac * w, hx = highFrac * w;

        // Filled passband trapezoid (rising skirt -> flat top -> falling skirt).
        var geo = new StreamGeometry();
        using (var g = geo.Open())
        {
            g.BeginFigure(new Point(Math.Max(0, lx - skirt), baseY), isFilled: true);
            g.LineTo(new Point(lx, topY));
            g.LineTo(new Point(hx, topY));
            g.LineTo(new Point(Math.Min(w, hx + skirt), baseY));
            g.EndFigure(false);
        }
        ctx.DrawGeometry(PassFill, PassPen, geo);

        // Manual notch: a narrow wedge cut down through the passband at the notch position.
        if (m.NotchOn)
        {
            double nx = Math.Clamp(0.5 + m.NotchPos * ShiftRange, 0.02, 0.98) * w;
            double halfW = (m.NotchWidth switch { 2 => 0.018, 1 => 0.035, _ => 0.06 }) * w; // NAR/MID/WIDE
            var notch = new StreamGeometry();
            using (var g = notch.Open())
            {
                g.BeginFigure(new Point(nx - halfW, topY - 1), isFilled: true);
                g.LineTo(new Point(nx, baseY));
                g.LineTo(new Point(nx + halfW, topY - 1));
                g.EndFigure(false);
            }
            ctx.DrawGeometry(NotchCut, null, notch);        // erase the passband inside the wedge
            ctx.DrawLine(NotchPen, new Point(nx, topY - 1), new Point(nx, baseY));
        }

        // Corner labels: the filter shape, and NOTCH when engaged.
        DrawLabel(ctx, m.SoftShape ? "SOFT" : "SHARP", 3, 1);
        if (m.NotchOn) DrawLabel(ctx, "NOTCH", 3, h - 13);
    }

    private static void DrawLabel(DrawingContext ctx, string text, double x, double y)
    {
        var ft = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            Typeface.Default, 9, LabelBrush);
        ctx.DrawText(ft, new Point(x, y));
    }
}
