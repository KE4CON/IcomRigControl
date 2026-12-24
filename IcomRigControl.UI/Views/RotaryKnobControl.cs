using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using IcomRigControl.Services;

namespace IcomRigControl.UI.Views;

/// <summary>
/// A small round level knob for the Console layout (AF, RF gain, PBT, mic gain, power…). It shows its
/// value as an arc over a 270-degree sweep with a pointer. Press and move the mouse round it in a circle,
/// clockwise to turn it up (Services KnobTurn: relative, so grabbing it never makes it jump); the mouse
/// wheel and the arrow keys (when it has focus) move it in small steps.
/// <see cref="Value"/> binds two-way by default, like a Slider's.
/// </summary>
public sealed class RotaryKnobControl : Control
{
    public static readonly StyledProperty<double> MinimumProperty =
        AvaloniaProperty.Register<RotaryKnobControl, double>(nameof(Minimum), 0);
    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<RotaryKnobControl, double>(nameof(Maximum), 100);
    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<RotaryKnobControl, double>(nameof(Value), 0, defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<IBrush?> FaceBrushProperty =
        AvaloniaProperty.Register<RotaryKnobControl, IBrush?>(nameof(FaceBrush), Brushes.DimGray);
    public static readonly StyledProperty<IBrush?> RimBrushProperty =
        AvaloniaProperty.Register<RotaryKnobControl, IBrush?>(nameof(RimBrush), Brushes.Gray);
    public static readonly StyledProperty<IBrush?> AccentBrushProperty =
        AvaloniaProperty.Register<RotaryKnobControl, IBrush?>(nameof(AccentBrush), Brushes.Orange);
    public static readonly StyledProperty<IBrush?> PointerBrushProperty =
        AvaloniaProperty.Register<RotaryKnobControl, IBrush?>(nameof(PointerBrush), Brushes.White);

    public double Minimum { get => GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public double Maximum { get => GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public double Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public IBrush? FaceBrush { get => GetValue(FaceBrushProperty); set => SetValue(FaceBrushProperty, value); }
    public IBrush? RimBrush { get => GetValue(RimBrushProperty); set => SetValue(RimBrushProperty, value); }
    public IBrush? AccentBrush { get => GetValue(AccentBrushProperty); set => SetValue(AccentBrushProperty, value); }
    public IBrush? PointerBrush { get => GetValue(PointerBrushProperty); set => SetValue(PointerBrushProperty, value); }

    /// Start of the sweep (7:30 o'clock), in radians, screen convention (clockwise from +x).
    private const double StartAngle = 0.75 * Math.PI;
    private const double Sweep = 1.5 * Math.PI;

    private Point _lastPointer;
    private double _dragPosition;   // the knob's position during a turn, 0..1 (kept so a reversal at an end responds at once)
    private bool _dragging;

    static RotaryKnobControl()
    {
        AffectsRender<RotaryKnobControl>(MinimumProperty, MaximumProperty, ValueProperty,
            FaceBrushProperty, RimBrushProperty, AccentBrushProperty, PointerBrushProperty);
        FocusableProperty.OverrideDefaultValue<RotaryKnobControl>(true);
        // The ordinary arrow, not the up/down resize cursor: that big cursor sat on top of the small knob and
        // hid where the adjustment was landing (Jim, 2026-12-21). Drag, wheel and arrow keys work as before.
        CursorProperty.OverrideDefaultValue<RotaryKnobControl>(new Cursor(StandardCursorType.Arrow));
    }

    /// The knob's position, 0..1, for a value (exposed for tests and for the arc).
    public static double Position(double value, double min, double max) =>
        max <= min ? 0 : Math.Clamp((value - min) / (max - min), 0, 1);

    private void SetPosition(double p)
    {
        double min = Minimum, max = Maximum;
        Value = min + Math.Clamp(p, 0, 1) * (max - min);
    }

    private double Step => Math.Max((Maximum - Minimum) / 50.0, double.Epsilon);

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _lastPointer = e.GetPosition(this);
        _dragPosition = Position(Value, Minimum, Maximum);
        _dragging = true;
        Focus();
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_dragging) return;
        var p = e.GetPosition(this);
        double cx = Bounds.Width / 2, cy = Bounds.Height / 2;
        double change = KnobTurn.PositionChange(cx, cy, _lastPointer.X, _lastPointer.Y, p.X, p.Y);
        // Right at the center the angle means nothing: keep the old point, so the next move counts from there.
        if (Math.Abs(p.X - cx) + Math.Abs(p.Y - cy) >= KnobTurn.DeadZonePixels) _lastPointer = p;
        if (change == 0) { e.Handled = true; return; }
        _dragPosition = Math.Clamp(_dragPosition + change, 0, 1);
        SetPosition(_dragPosition);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        _dragging = false;
        e.Pointer.Capture(null);
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        Value = Math.Clamp(Value + Math.Sign(e.Delta.Y) * Step, Minimum, Maximum);
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        int dir = e.Key switch
        {
            Key.Up or Key.Right => 1,
            Key.Down or Key.Left => -1,
            _ => 0,
        };
        if (dir == 0) return;
        Value = Math.Clamp(Value + dir * Step, Minimum, Maximum);
        e.Handled = true;
    }

    public override void Render(DrawingContext ctx)
    {
        double size = Math.Min(Bounds.Width, Bounds.Height);
        if (size < 8) return;
        var c = new Point(Bounds.Width / 2, Bounds.Height / 2);
        double r = size / 2 - 1;

        double pos = Position(Value, Minimum, Maximum);
        // The value arc runs round the outside; the raised knob body sits inside it (KnobShading).
        double arcR = r - 2;
        double bodyR = r - 5.5;
        var track = new Pen(RimBrush ?? Brushes.Gray, 3, lineCap: PenLineCap.Round);
        var lit = new Pen(AccentBrush ?? Brushes.Orange, 3, lineCap: PenLineCap.Round);
        DrawArc(ctx, track, c, arcR, StartAngle, Sweep);
        if (pos > 0.001) DrawArc(ctx, lit, c, arcR, StartAngle, Sweep * pos);

        KnobShading.DrawRaised(ctx, c, bodyR, KnobShading.ColorOf(FaceBrush), KnobShading.ColorOf(RimBrush), faceFraction: 0.7);

        // The pointer: a line from near the middle to near the edge of the face, like a knob's index mark.
        double a = StartAngle + Sweep * pos;
        var from = new Point(c.X + Math.Cos(a) * bodyR * 0.25, c.Y + Math.Sin(a) * bodyR * 0.25);
        var tip = new Point(c.X + Math.Cos(a) * bodyR * 0.72, c.Y + Math.Sin(a) * bodyR * 0.72);
        KnobShading.DrawPointer(ctx, from, tip, PointerBrush, 2.5);

        if (IsFocused)
            ctx.DrawEllipse(null, new Pen(AccentBrush ?? Brushes.Orange, 1, new DashStyle(new double[] { 2, 2 }, 0)), c, r + 0.5, r + 0.5);
    }

    private static void DrawArc(DrawingContext ctx, IPen pen, Point c, double r, double start, double sweep)
    {
        var g = new StreamGeometry();
        using (var gc = g.Open())
        {
            var p0 = new Point(c.X + Math.Cos(start) * r, c.Y + Math.Sin(start) * r);
            double end = start + sweep;
            var p1 = new Point(c.X + Math.Cos(end) * r, c.Y + Math.Sin(end) * r);
            gc.BeginFigure(p0, false);
            gc.ArcTo(p1, new Size(r, r), 0, sweep > Math.PI, SweepDirection.Clockwise);
            gc.EndFigure(false);
        }
        ctx.DrawGeometry(null, pen, g);
    }
}
