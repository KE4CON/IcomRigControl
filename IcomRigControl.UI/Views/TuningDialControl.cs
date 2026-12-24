using System;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace IcomRigControl.UI.Views;

/// <summary>
/// The Console layout's big main tuning dial. It works like the Classic panel's small dial: drag around
/// it clockwise to tune up, counter-clockwise to tune down, one tuning step per ~15 degrees. The mouse
/// wheel and the arrow keys tune one step at a time. Each step runs <see cref="StepCommand"/> with +1 or
/// -1 (in the Console this is the panel's NudgeFrequencyCommand, so the step size and the radio's
/// coverage limits are the same as everywhere else).
/// </summary>
public sealed class TuningDialControl : Control
{
    public static readonly StyledProperty<ICommand?> StepCommandProperty =
        AvaloniaProperty.Register<TuningDialControl, ICommand?>(nameof(StepCommand));
    public static readonly StyledProperty<IBrush?> FaceBrushProperty =
        AvaloniaProperty.Register<TuningDialControl, IBrush?>(nameof(FaceBrush), Brushes.DimGray);
    public static readonly StyledProperty<IBrush?> RimBrushProperty =
        AvaloniaProperty.Register<TuningDialControl, IBrush?>(nameof(RimBrush), Brushes.Gray);
    public static readonly StyledProperty<IBrush?> AccentBrushProperty =
        AvaloniaProperty.Register<TuningDialControl, IBrush?>(nameof(AccentBrush), Brushes.Orange);

    public ICommand? StepCommand { get => GetValue(StepCommandProperty); set => SetValue(StepCommandProperty, value); }
    public IBrush? FaceBrush { get => GetValue(FaceBrushProperty); set => SetValue(FaceBrushProperty, value); }
    public IBrush? RimBrush { get => GetValue(RimBrushProperty); set => SetValue(RimBrushProperty, value); }
    public IBrush? AccentBrush { get => GetValue(AccentBrushProperty); set => SetValue(AccentBrushProperty, value); }

    /// Rotation (radians) for one tuning step.
    private const double RadiansPerStep = Math.PI / 12.0;
    private const int TickCount = 60;

    private double _angle;          // where the finger dimple is drawn
    private double _lastPointerAngle;
    private double _residual;
    private bool _dragging;

    static TuningDialControl()
    {
        AffectsRender<TuningDialControl>(FaceBrushProperty, RimBrushProperty, AccentBrushProperty);
        FocusableProperty.OverrideDefaultValue<TuningDialControl>(true);
        CursorProperty.OverrideDefaultValue<TuningDialControl>(new Cursor(StandardCursorType.Hand));
    }

    private Point Center => new(Bounds.Width / 2, Bounds.Height / 2);

    private double PointerAngle(PointerEventArgs e)
    {
        var p = e.GetPosition(this);
        return Math.Atan2(p.Y - Center.Y, p.X - Center.X);
    }

    private void Step(int steps)
    {
        if (steps == 0) return;
        if (StepCommand?.CanExecute(steps) == true) StepCommand.Execute(steps);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _lastPointerAngle = PointerAngle(e);
        _residual = 0;
        _dragging = true;
        Focus();
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_dragging) return;
        double a = PointerAngle(e);
        double delta = a - _lastPointerAngle;
        if (delta > Math.PI) delta -= 2 * Math.PI;      // a sweep past ±180° counts once
        if (delta < -Math.PI) delta += 2 * Math.PI;
        _lastPointerAngle = a;
        _angle += delta;
        InvalidateVisual();

        _residual += delta / RadiansPerStep;
        int steps = (int)_residual;
        _residual -= steps;
        Step(steps);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        _dragging = false;
        _residual = 0;
        e.Pointer.Capture(null);
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        int dir = Math.Sign(e.Delta.Y);
        _angle += dir * RadiansPerStep;
        InvalidateVisual();
        Step(dir);
        e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        int dir = e.Key switch { Key.Up or Key.Right => 1, Key.Down or Key.Left => -1, _ => 0 };
        if (dir == 0) return;
        _angle += dir * RadiansPerStep;
        InvalidateVisual();
        Step(dir);
        e.Handled = true;
    }

    public override void Render(DrawingContext ctx)
    {
        double size = Math.Min(Bounds.Width, Bounds.Height);
        if (size < 20) return;
        var c = Center;
        double r = size / 2 - 1;

        // Raised knob body (KnobShading), then the knurled ring: ticks around the outside, turning with the knob.
        var face = KnobShading.ColorOf(FaceBrush);
        KnobShading.DrawRaised(ctx, c, r - 2, face, KnobShading.ColorOf(RimBrush), faceFraction: 0.76);
        var tick = new Pen(new SolidColorBrush(KnobShading.Shade(face, -0.35)), 2);
        for (int i = 0; i < TickCount; i++)
        {
            double a = _angle + i * 2 * Math.PI / TickCount;
            ctx.DrawLine(tick, new Point(c.X + Math.Cos(a) * r * 0.84, c.Y + Math.Sin(a) * r * 0.84),
                               new Point(c.X + Math.Cos(a) * r * 0.95, c.Y + Math.Sin(a) * r * 0.95));
        }

        // The finger dimple: a small dish, shaded the opposite way to the dome so it looks pressed in.
        double da = _angle - Math.PI / 4;
        var dimple = new Point(c.X + Math.Cos(da) * r * 0.46, c.Y + Math.Sin(da) * r * 0.46);
        var dish = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0.2, 0.0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0.8, 1.0, RelativeUnit.Relative),
            GradientStops = { new GradientStop(KnobShading.Shade(face, -0.3), 0), new GradientStop(KnobShading.Shade(face, 0.25), 1) },
        };
        ctx.DrawEllipse(dish, new Pen(AccentBrush ?? Brushes.Orange, 2.5), dimple, r * 0.13, r * 0.13);

        if (IsFocused)
            ctx.DrawEllipse(null, new Pen(AccentBrush ?? Brushes.Orange, 1, new DashStyle(new double[] { 3, 3 }, 0)), c, r, r);
    }
}
