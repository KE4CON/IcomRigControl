using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using IcomRigControl.CivEngine;

namespace IcomRigControl.UI.Views;

/// <summary>A placed frequency marker: its 0..1 position across the span and a label.</summary>
public sealed record SpectrumMarker(double Fraction, string Label);

/// <summary>
/// The instantaneous spectrum trace drawn above the waterfall: the current sweep as a
/// filled line, an optional slow-decaying PEAK-HOLD line (catches brief signals), an
/// optional PERSISTENCE "phosphor" ghost of the last few sweeps, and user-placed vertical
/// frequency MARKERS. A plain custom-drawn <see cref="Control"/> fed imperatively by
/// <see cref="PushSweep"/> (like <see cref="WaterfallControl"/>), so it repaints on each
/// sweep and on a toggle change. Colors are fixed scope greens so it reads the same under
/// every theme, matching the waterfall.
/// </summary>
public sealed class SpectrumTraceControl : Control
{
    public static readonly StyledProperty<bool> PeakHoldEnabledProperty =
        AvaloniaProperty.Register<SpectrumTraceControl, bool>(nameof(PeakHoldEnabled));

    public static readonly StyledProperty<bool> PersistenceEnabledProperty =
        AvaloniaProperty.Register<SpectrumTraceControl, bool>(nameof(PersistenceEnabled));

    public static readonly StyledProperty<bool> MarkerModeEnabledProperty =
        AvaloniaProperty.Register<SpectrumTraceControl, bool>(nameof(MarkerModeEnabled));

    public bool PeakHoldEnabled { get => GetValue(PeakHoldEnabledProperty); set => SetValue(PeakHoldEnabledProperty, value); }
    public bool PersistenceEnabled { get => GetValue(PersistenceEnabledProperty); set => SetValue(PersistenceEnabledProperty, value); }
    public bool MarkerModeEnabled { get => GetValue(MarkerModeEnabledProperty); set => SetValue(MarkerModeEnabledProperty, value); }

    /// Raised when the user clicks the trace while marker mode is on; the argument is the
    /// 0..1 fraction across the span. The host turns it into a frequency and calls AddMarker.
    public event EventHandler<double>? MarkerPlaced;

    private const int PersistenceDepth = 8;   // how many recent sweeps the phosphor keeps

    private readonly SpectrumTrace _peak = new() { DecayPerSweep = 2 };
    private int[] _levels = Array.Empty<int>();
    private readonly Queue<int[]> _recent = new();
    private readonly List<SpectrumMarker> _markers = new();

    // A gentle gamma (<1) applied to the level→height mapping. The receiver noise floor
    // occupies only a narrow band of low levels, so a linear map squashes its texture into
    // an almost-flat line; this expands the low end so the floor reads as a lively, bumpy
    // line while the tall signal peaks stay tall.
    private const double DisplayGamma = 0.65;

    private static readonly IBrush Background = new SolidColorBrush(Color.FromRgb(0x05, 0x0d, 0x08));
    private static readonly IBrush TraceFill = new SolidColorBrush(Color.FromArgb(0x66, 0x00, 0xdd, 0x6e));
    private static readonly IPen TracePen = new Pen(new SolidColorBrush(Color.FromRgb(0x5a, 0xff, 0xb0)), 2.0);
    private static readonly IPen PeakPen = new Pen(new SolidColorBrush(Color.FromRgb(0xff, 0xdd, 0x55)), 1);
    private static readonly IPen MarkerPen = new Pen(new SolidColorBrush(Color.FromRgb(0xff, 0x66, 0xcc)), 1);
    private static readonly IBrush MarkerLabel = new SolidColorBrush(Color.FromRgb(0xff, 0x99, 0xdd));
    private static readonly IBrush GhostBase = new SolidColorBrush(Color.FromRgb(0x2a, 0x8a, 0x55));
    // The delineating line between the spectrum trace (above) and the waterfall (below).
    private static readonly IPen SeparatorPen = new Pen(new SolidColorBrush(Color.FromRgb(0x6f, 0xc8, 0x97)), 1.5);

    static SpectrumTraceControl()
    {
        AffectsRender<SpectrumTraceControl>(
            PeakHoldEnabledProperty, PersistenceEnabledProperty, MarkerModeEnabledProperty);
    }

    public SpectrumTraceControl()
    {
        PointerPressed += OnPointerPressed;
    }

    /// Feed one sweep of per-bin levels (0..255), the same data the waterfall receives.
    public void PushSweep(int[] levels)
    {
        _levels = levels;
        _peak.Push(levels);

        if (levels.Length > 0)
        {
            _recent.Enqueue((int[])levels.Clone());
            while (_recent.Count > PersistenceDepth) _recent.Dequeue();
        }
        InvalidateVisual();
    }

    public void ResetPeakHold() { _peak.Reset(); InvalidateVisual(); }

    public void AddMarker(double fraction, string label)
    {
        _markers.Add(new SpectrumMarker(Math.Clamp(fraction, 0, 1), label));
        InvalidateVisual();
    }

    public void ClearMarkers() { _markers.Clear(); InvalidateVisual(); }

    private void OnPointerPressed(object? sender, Avalonia.Input.PointerPressedEventArgs e)
    {
        if (!MarkerModeEnabled) return;              // otherwise clicks fall through to tuning
        double w = Bounds.Width;
        if (w <= 0) return;
        double fraction = Math.Clamp(e.GetPosition(this).X / w, 0, 1);
        MarkerPlaced?.Invoke(this, fraction);
        e.Handled = true;
    }

    public override void Render(DrawingContext ctx)
    {
        double w = Bounds.Width, h = Bounds.Height;
        ctx.FillRectangle(Background, new Rect(0, 0, w, h));
        if (w <= 1 || h <= 1) return;

        // Persistence ghosts: older recent sweeps, faintest first.
        if (PersistenceEnabled && _recent.Count > 1)
        {
            int idx = 0, n = _recent.Count;
            foreach (int[] sweep in _recent)
            {
                // Skip the newest (drawn solid below); fade older ones.
                if (idx < n - 1)
                {
                    byte a = (byte)(0x18 + 0x30 * idx / Math.Max(1, n - 1));
                    var ghost = new Pen(new SolidColorBrush(((SolidColorBrush)GhostBase).Color, a / 255.0), 1);
                    DrawTrace(ctx, sweep, w, h, null, ghost);
                }
                idx++;
            }
        }

        // Delineating line along the bottom edge — the visible separation between the
        // spectrum trace (above) and the waterfall (below).
        ctx.DrawLine(SeparatorPen, new Point(0, h - 0.5), new Point(w, h - 0.5));

        // Current trace (filled + line).
        DrawTrace(ctx, _levels, w, h, TraceFill, TracePen);

        // Peak-hold line.
        if (PeakHoldEnabled && _peak.Peak.Count > 0)
        {
            var peakArr = new int[_peak.Peak.Count];
            for (int i = 0; i < peakArr.Length; i++) peakArr[i] = _peak.Peak[i];
            DrawTrace(ctx, peakArr, w, h, null, PeakPen);
        }

        // Markers: vertical lines + labels.
        foreach (SpectrumMarker m in _markers)
        {
            double x = m.Fraction * w;
            ctx.DrawLine(MarkerPen, new Point(x, 0), new Point(x, h));
            var text = new FormattedText(m.Label, System.Globalization.CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, Typeface.Default, 10, MarkerLabel);
            double tx = Math.Min(x + 2, Math.Max(0, w - text.Width));
            ctx.DrawText(text, new Point(tx, 1));
        }
    }

    // Maps levels (0..255) to a trace across the control; fills under it if a brush is given.
    private static void DrawTrace(DrawingContext ctx, int[] levels, double w, double h, IBrush? fill, IPen pen)
    {
        int n = levels.Length;
        if (n < 2) return;

        // Map the levels into a band that leaves a clear margin at the bottom, so the
        // noise-floor baseline (level ~0) sits well up from the control's bottom edge and
        // is plainly visible as a continuous line across the width — not tucked against the
        // waterfall where it disappears. The data range 0..255 maps to [topPad, baseline].
        // Keep the baseline just above the bottom edge so the filled floor meets the
        // divider line (and the waterfall below it) with no black gap between them — the
        // noise floor itself still sits well up from the bottom because of the gamma lift.
        double bottomPad = Math.Max(2, h * 0.03);    // tiny gap to the divider, not a band
        double topPad = Math.Max(3, h * 0.05);       // keep the tallest peaks off the top edge
        double baseline = h - bottomPad;
        double span = baseline - topPad;

        var geo = new StreamGeometry();
        using (StreamGeometryContext g = geo.Open())
        {
            double Y(int lvl) => baseline - Math.Pow(Math.Clamp(lvl / 255.0, 0, 1), DisplayGamma) * span;
            double X(int i) => (double)i / (n - 1) * w;

            if (fill is not null)
            {
                g.BeginFigure(new Point(0, baseline), isFilled: true);
                for (int i = 0; i < n; i++) g.LineTo(new Point(X(i), Y(levels[i])));
                g.LineTo(new Point(w, baseline));
                g.EndFigure(true);
                ctx.DrawGeometry(fill, null, geo);
            }

            // The outline (reopen a fresh figure for a crisp line on top of any fill).
        }

        var line = new StreamGeometry();
        using (StreamGeometryContext g = line.Open())
        {
            double Y(int lvl) => baseline - Math.Pow(Math.Clamp(lvl / 255.0, 0, 1), DisplayGamma) * span;
            double X(int i) => (double)i / (n - 1) * w;
            g.BeginFigure(new Point(X(0), Y(levels[0])), isFilled: false);
            for (int i = 1; i < n; i++) g.LineTo(new Point(X(i), Y(levels[i])));
            g.EndFigure(false);
        }
        ctx.DrawGeometry(null, pen, line);
    }
}
