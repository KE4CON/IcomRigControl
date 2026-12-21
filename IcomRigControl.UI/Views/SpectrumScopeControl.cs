using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using IcomRigControl.CivEngine;

namespace IcomRigControl.UI.Views;

/// <summary>A placed frequency marker: its 0..1 position across the span and a label.</summary>
public sealed record SpectrumMarker(double Fraction, string Label);

/// <summary>
/// The whole spectrum scope — the instantaneous TRACE and the scrolling WATERFALL — drawn
/// as ONE control with a single coordinate system, so the two bands can never butt together
/// at a fragile seam (the problem that plagued the earlier separate SpectrumTraceControl +
/// WaterfallControl pair, where the waterfall's hard top edge clipped the trace's noise
/// floor). Here the layout is drawn deliberately, once:
///
///   • a TOP band is the trace — a filled line with an optional slow-decay PEAK-HOLD line,
///     an optional PERSISTENCE "phosphor" ghost of recent sweeps, and user-placed MARKERS —
///     over an operator-chosen background color (<see cref="TraceBackground"/>);
///   • a single DIVIDER line is drawn beneath the trace band;
///   • a BOTTOM band is the waterfall — a scrolling <see cref="WriteableBitmap"/> drawn with
///     <c>DrawImage</c>.
///
/// The trace's noise floor is mapped into the trace band only (never below the divider), so
/// it always sits with clear headroom above the divider and can never be clipped by the
/// waterfall. Fed imperatively by <see cref="PushSweep"/> — one sweep updates both bands.
/// (<see cref="WaterfallControl"/> still exists for the Band DVR replay window; this control
/// replaces the trace+waterfall pair on the main radio panel.)
/// </summary>
public sealed class SpectrumScopeControl : Control
{
    // ── Public styled properties (same surface the old trace control exposed) ──
    public static readonly StyledProperty<bool> PeakHoldEnabledProperty =
        AvaloniaProperty.Register<SpectrumScopeControl, bool>(nameof(PeakHoldEnabled));

    public static readonly StyledProperty<bool> PersistenceEnabledProperty =
        AvaloniaProperty.Register<SpectrumScopeControl, bool>(nameof(PersistenceEnabled));

    public static readonly StyledProperty<bool> MarkerModeEnabledProperty =
        AvaloniaProperty.Register<SpectrumScopeControl, bool>(nameof(MarkerModeEnabled));

    /// The default scope-backing color (near-black green) used when the operator has not
    /// chosen a custom one. Exposed so the view-model and the Reset action share one source.
    public static readonly Color DefaultBackground = Color.FromRgb(0x05, 0x0d, 0x08);

    /// The background color of the trace band. Operator-selectable via the scope color
    /// picker; persisted in AppSettings.ScopeTraceBackground.
    public static readonly StyledProperty<Color> TraceBackgroundProperty =
        AvaloniaProperty.Register<SpectrumScopeControl, Color>(nameof(TraceBackground), DefaultBackground);

    public bool PeakHoldEnabled { get => GetValue(PeakHoldEnabledProperty); set => SetValue(PeakHoldEnabledProperty, value); }
    public bool PersistenceEnabled { get => GetValue(PersistenceEnabledProperty); set => SetValue(PersistenceEnabledProperty, value); }
    public bool MarkerModeEnabled { get => GetValue(MarkerModeEnabledProperty); set => SetValue(MarkerModeEnabledProperty, value); }
    public Color TraceBackground { get => GetValue(TraceBackgroundProperty); set => SetValue(TraceBackgroundProperty, value); }

    /// Raised when the user clicks inside the scope while MARKER mode is on; the argument is
    /// the 0..1 fraction across the span. The host turns it into a frequency and calls AddMarker.
    public event EventHandler<double>? MarkerPlaced;

    /// Raised when the user clicks inside the scope while marker mode is OFF; the argument is
    /// the 0..1 fraction across the span. The host turns it into a frequency and tunes there.
    public event EventHandler<double>? FrequencyClicked;

    // ── Trace state / colors ──
    private const int PersistenceDepth = 8;   // how many recent sweeps the phosphor keeps

    // A gentle gamma (<1) applied to the level→height mapping, so the narrow band of low
    // levels the receiver noise floor occupies is expanded and reads as a lively, bumpy line
    // rather than an almost-flat one, while tall signal peaks stay tall.
    private const double DisplayGamma = 0.65;

    private readonly SpectrumTrace _peak = new() { DecayPerSweep = 2 };
    private int[] _levels = Array.Empty<int>();
    private readonly Queue<int[]> _recent = new();
    private readonly List<SpectrumMarker> _markers = new();

    // Cached brush for the (operator-settable) trace background; rebuilt when it changes.
    private IBrush? _backgroundBrush;
    private static readonly IBrush TraceFill = new SolidColorBrush(Color.FromArgb(0x66, 0x00, 0xdd, 0x6e));
    private static readonly IPen TracePen = new Pen(new SolidColorBrush(Color.FromRgb(0x5a, 0xff, 0xb0)), 2.0);
    private static readonly IPen PeakPen = new Pen(new SolidColorBrush(Color.FromRgb(0xff, 0xdd, 0x55)), 1);
    private static readonly IPen MarkerPen = new Pen(new SolidColorBrush(Color.FromRgb(0xff, 0x66, 0xcc)), 1);
    private static readonly IBrush MarkerLabel = new SolidColorBrush(Color.FromRgb(0xff, 0x99, 0xdd));
    private static readonly IBrush GhostBase = new SolidColorBrush(Color.FromRgb(0x2a, 0x8a, 0x55));

    // The one deliberate divider between the trace band (above) and the waterfall (below).
    private const double DividerThickness = 2.0;
    private static readonly IBrush DividerBrush = new SolidColorBrush(Color.FromRgb(0x6f, 0xc8, 0x97));

    // ── Waterfall state ──
    private const int DataPoints = 475;       // bitmap width = number of scope bins
    private WriteableBitmap? _bitmap;
    private byte[]? _pixelBuffer;
    private int _bitmapHeight;
    private static readonly IBrush WaterfallBacking = new SolidColorBrush(Color.FromRgb(0x00, 0x00, 0x08));

    static SpectrumScopeControl()
    {
        AffectsRender<SpectrumScopeControl>(
            PeakHoldEnabledProperty, PersistenceEnabledProperty, MarkerModeEnabledProperty,
            TraceBackgroundProperty);
    }

    public SpectrumScopeControl()
    {
        PointerPressed += OnPointerPressed;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TraceBackgroundProperty)
            _backgroundBrush = null;   // rebuilt from the new color on the next Render
    }

    /// The height of the trace band as a fraction of the whole control; the waterfall gets
    /// the rest. Clamped so the trace stays readable but the waterfall remains the hero.
    private static double TraceBandHeight(double totalHeight) => Math.Clamp(totalHeight * 0.44, 56, 92);

    // ── Feed ──

    /// Feed one sweep of per-bin levels (0..255): updates the trace (and peak/persistence)
    /// AND scrolls one new row into the waterfall.
    public void PushSweep(int[] levels)
    {
        _levels = levels;
        _peak.Push(levels);
        if (levels.Length > 0)
        {
            _recent.Enqueue((int[])levels.Clone());
            while (_recent.Count > PersistenceDepth) _recent.Dequeue();
        }
        PushWaterfallRow(levels);
        InvalidateVisual();
    }

    public void ResetPeakHold() { _peak.Reset(); InvalidateVisual(); }

    public void AddMarker(double fraction, string label)
    {
        _markers.Add(new SpectrumMarker(Math.Clamp(fraction, 0, 1), label));
        InvalidateVisual();
    }

    public void ClearMarkers() { _markers.Clear(); InvalidateVisual(); }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        double w = Bounds.Width;
        if (w <= 0) return;
        double fraction = Math.Clamp(e.GetPosition(this).X / w, 0, 1);
        if (MarkerModeEnabled) MarkerPlaced?.Invoke(this, fraction);
        else FrequencyClicked?.Invoke(this, fraction);
        e.Handled = true;
    }

    // ── Waterfall bitmap ──

    private void EnsureBitmap(int height)
    {
        height = Math.Max(1, height);
        if (_bitmap != null && height == _bitmapHeight) return;
        _bitmapHeight = height;
        _bitmap = new WriteableBitmap(
            new PixelSize(DataPoints, height), new Vector(96, 96),
            PixelFormat.Bgra8888, AlphaFormat.Opaque);
        _pixelBuffer = new byte[DataPoints * height * 4];
    }

    private void PushWaterfallRow(int[] levels)
    {
        // Sized in Render once the waterfall-band height is known; skip until then.
        if (_bitmap == null || _pixelBuffer == null) return;

        int rowBytes = DataPoints * 4;
        Array.Copy(_pixelBuffer, 0, _pixelBuffer, rowBytes, _pixelBuffer.Length - rowBytes);
        for (int x = 0; x < DataPoints; x++)
        {
            int level = x < levels.Length ? levels[x] : 0;
            var (b, g, r) = LevelToColor(level);
            int o = x * 4;
            _pixelBuffer[o] = b; _pixelBuffer[o + 1] = g; _pixelBuffer[o + 2] = r; _pixelBuffer[o + 3] = 255;
        }
        using var fb = _bitmap.Lock();
        System.Runtime.InteropServices.Marshal.Copy(_pixelBuffer, 0, fb.Address, _pixelBuffer.Length);
    }

    // ── Render ──

    public override void Render(DrawingContext ctx)
    {
        double w = Bounds.Width, h = Bounds.Height;
        if (w <= 1 || h <= 1) return;

        double traceH = TraceBandHeight(h);
        double wfTop = traceH + DividerThickness;
        double wfH = Math.Max(1, h - wfTop);

        // Keep the waterfall bitmap sized to its band so rows are crisp.
        EnsureBitmap((int)wfH);

        // ── Trace band background (operator color) ──
        ctx.FillRectangle(_backgroundBrush ??= new SolidColorBrush(TraceBackground), new Rect(0, 0, w, traceH));

        // Persistence ghosts: older recent sweeps, faintest first.
        if (PersistenceEnabled && _recent.Count > 1)
        {
            int idx = 0, n = _recent.Count;
            foreach (int[] sweep in _recent)
            {
                if (idx < n - 1)
                {
                    byte a = (byte)(0x18 + 0x30 * idx / Math.Max(1, n - 1));
                    var ghost = new Pen(new SolidColorBrush(((SolidColorBrush)GhostBase).Color, a / 255.0), 1);
                    DrawTrace(ctx, sweep, w, traceH, null, ghost);
                }
                idx++;
            }
        }

        // Current trace (filled + line).
        DrawTrace(ctx, _levels, w, traceH, TraceFill, TracePen);

        // Peak-hold line.
        if (PeakHoldEnabled && _peak.Peak.Count > 0)
        {
            var peakArr = new int[_peak.Peak.Count];
            for (int i = 0; i < peakArr.Length; i++) peakArr[i] = _peak.Peak[i];
            DrawTrace(ctx, peakArr, w, traceH, null, PeakPen);
        }

        // ── The one deliberate divider ──
        ctx.FillRectangle(DividerBrush, new Rect(0, traceH, w, DividerThickness));

        // ── Waterfall band ──
        if (_bitmap != null)
        {
            // Nearest-neighbour scaling: each of the radio's 475 scope points stays a hard-edged
            // column, as on the radio's own screen. The default (smoothing) blends neighbouring
            // columns together and makes the waterfall look soft.
            using (ctx.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.None }))
                ctx.DrawImage(_bitmap, new Rect(0, wfTop, w, wfH));
        }
        else
            ctx.FillRectangle(WaterfallBacking, new Rect(0, wfTop, w, wfH));

        // Markers: vertical lines through the WHOLE scope (both bands) + labels at the top.
        foreach (SpectrumMarker m in _markers)
        {
            double x = m.Fraction * w;
            ctx.DrawLine(MarkerPen, new Point(x, 0), new Point(x, h));
            var text = new FormattedText(m.Label, CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, Typeface.Default, 10, MarkerLabel);
            double tx = Math.Min(x + 2, Math.Max(0, w - text.Width));
            ctx.DrawText(text, new Point(tx, 1));
        }
    }

    // Maps levels (0..255) into the TRACE BAND [0, bandHeight); fills under the line if a
    // brush is given. The noise floor sits with clear headroom above the band's bottom, so
    // it is never tucked against the divider/waterfall.
    private static void DrawTrace(DrawingContext ctx, int[] levels, double w, double bandHeight, IBrush? fill, IPen pen)
    {
        int n = levels.Length;
        if (n < 2) return;

        // Baseline sits a hair BELOW the band's bottom so the filled floor runs right down to
        // (and just under) the divider — which is drawn on top afterwards and covers the
        // overlap — leaving NO background sliver between the floor and the waterfall. There is
        // no clipping risk: the waterfall is a separate rect drawn below the divider, so the
        // trace never reaches it. The noise floor LINE still rides well up from the bottom
        // because of the gamma lift; only the fill under it extends down past the divider.
        double topPad = Math.Max(3, bandHeight * 0.06);     // keep the tallest peaks off the top
        double baseline = bandHeight + 1;
        double span = baseline - topPad;
        if (span <= 1) return;

        double Y(int lvl) => baseline - Math.Pow(Math.Clamp(lvl / 255.0, 0, 1), DisplayGamma) * span;
        double X(int i) => (double)i / (n - 1) * w;

        if (fill is not null)
        {
            var geo = new StreamGeometry();
            using (StreamGeometryContext g = geo.Open())
            {
                g.BeginFigure(new Point(0, baseline), isFilled: true);
                for (int i = 0; i < n; i++) g.LineTo(new Point(X(i), Y(levels[i])));
                g.LineTo(new Point(w, baseline));
                g.EndFigure(true);
            }
            ctx.DrawGeometry(fill, null, geo);
        }

        var line = new StreamGeometry();
        using (StreamGeometryContext g = line.Open())
        {
            g.BeginFigure(new Point(X(0), Y(levels[0])), isFilled: false);
            for (int i = 1; i < n; i++) g.LineTo(new Point(X(i), Y(levels[i])));
            g.EndFigure(false);
        }
        ctx.DrawGeometry(null, pen, line);
    }

    // The waterfall colormap: black → red → yellow → green → cyan as level rises.
    private static (byte b, byte g, byte r) LevelToColor(int level)
    {
        double t = Math.Clamp(level / 255.0, 0, 1);
        if (t < 0.25) { double s = t / 0.25; return ((byte)(s * 255), 0, 0); }
        if (t < 0.5) { double s = (t - 0.25) / 0.25; return ((byte)((1 - s) * 255), (byte)(s * 255), 0); }
        if (t < 0.75) { double s = (t - 0.5) / 0.25; return (0, 255, (byte)(s * 255)); }
        else { double s = (t - 0.75) / 0.25; return (0, (byte)((1 - s) * 255), 255); }
    }
}
