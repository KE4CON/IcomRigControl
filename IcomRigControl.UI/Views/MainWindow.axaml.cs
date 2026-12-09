using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        AddHandler(KeyDownEvent, OnMainKeyDown, Avalonia.Interactivity.RoutingStrategies.Tunnel);
    }

    /// <summary>F1–F12 quick-run the macro bound to that key (if any). Tunneled so a focused
    /// control doesn't swallow it; harmless when no macro is bound to the key.</summary>
    private void OnMainKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        if (e.Key < Key.F1 || e.Key > Key.F12) return;
        string key = e.Key.ToString(); // "F1".."F12"
        _ = vm.RunMacroByFunctionKeyAsync(key);
    }

    // Window-fit-to-screen is now applied app-wide to every window via the
    // WindowFit behavior (see App.axaml), so no per-window clamp is needed here.

    private void OnDataContextChanged(object? sender, System.EventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
        {
            vm.TransceiverInstance.WaveformUpdated += (_, waveform) =>
            {
                Dispatcher.UIThread.Post(() =>
                {
                    Waterfall.PushSweep(waveform);
                    Trace.PushSweep(waveform);
                });
            };
            Trace.MarkerPlaced += OnTraceMarkerPlaced;
        }
    }

    /// The user clicked the spectrum trace in marker mode: turn the 0..1 position into a
    /// frequency (via the same center/span mapping the axis labels and click-to-tune use)
    /// and drop a labeled marker.
    private void OnTraceMarkerPlaced(object? sender, double fraction)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        long center = vm.TransceiverInstance.FrequencyHz;
        long span = vm.TransceiverInstance.CurrentSpanHz;
        int pixelX = (int)(fraction * 474);
        long freq = CivEngine.WaterfallFrequencyMapper.PixelToFrequency(pixelX, 475, center, span);
        Trace.AddMarker(fraction, CivEngine.WaterfallFrequencyMapper.FormatFrequencyLabel(freq));
    }

    private void ResetPeak_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => Trace.ResetPeakHold();
    private void ClearMarkers_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => Trace.ClearMarkers();

    /// Handles a click on the waterfall: computes the click position as a
    /// 0.0-1.0 fraction of the control's width and asks the ViewModel to
    /// tune the radio there (Phase 7 click-to-tune).
    private void Waterfall_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        if (sender is not Control control) return;

        var point = e.GetPosition(control);
        double fraction = control.Bounds.Width > 0 ? point.X / control.Bounds.Width : 0.5;
        fraction = System.Math.Clamp(fraction, 0.0, 1.0);

        if (vm.TuneToWaterfallPositionCommand.CanExecute(fraction))
        {
            vm.TuneToWaterfallPositionCommand.Execute(fraction);
        }
    }

    // --- Tuning dial ---------------------------------------------------------
    // The round knob is a rotary encoder: dragging it clockwise tunes up,
    // counter-clockwise tunes down, one step per ~15 degrees of rotation. The
    // step size (10 Hz / 100 Hz / 1 kHz) is chosen by the buttons under the dial
    // and lives in the ViewModel (TuningStepHz); each step calls NudgeFrequency.
    private Avalonia.Point _dialCenter;
    private double _dialLastAngle;
    private double _dialResidual;
    private bool _dialTracking;

    private void Dial_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Border b) return;
        _dialCenter = new Avalonia.Point(b.Bounds.Width / 2, b.Bounds.Height / 2);
        var p = e.GetPosition(b);
        _dialLastAngle = System.Math.Atan2(p.Y - _dialCenter.Y, p.X - _dialCenter.X);
        _dialResidual = 0;
        _dialTracking = true;
        UpdateDialVisual(_dialLastAngle);
        e.Pointer.Capture(b);
    }

    // Point the indicator dot at the cursor so the knob visibly turns as you drag.
    // The dot sits at the top (north) by default; a RotateTransform angle is
    // clockwise degrees, and north is -90 deg in the Atan2 screen convention, so
    // the clockwise turn from north to the cursor direction is (screenDeg + 90).
    private void UpdateDialVisual(double screenAngleRad)
    {
        if (DialKnob?.RenderTransform is Avalonia.Media.RotateTransform rt)
            rt.Angle = (screenAngleRad * 180.0 / System.Math.PI) + 90.0;
    }

    private void Dial_PointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_dialTracking || sender is not Border b) return;
        if (DataContext is not MainWindowViewModel vm) return;

        var p = e.GetPosition(b);
        double angle = System.Math.Atan2(p.Y - _dialCenter.Y, p.X - _dialCenter.X);
        double delta = angle - _dialLastAngle;
        // Normalize the wrap-around at ±pi so a sweep past the top counts once.
        if (delta > System.Math.PI) delta -= 2 * System.Math.PI;
        if (delta < -System.Math.PI) delta += 2 * System.Math.PI;
        _dialLastAngle = angle;
        UpdateDialVisual(angle); // keep the knob turning with the cursor, every move

        // ~15 degrees (pi/12) of rotation = one tuning step.
        _dialResidual += delta / (System.Math.PI / 12.0);
        int steps = (int)_dialResidual;
        if (steps == 0) return;
        _dialResidual -= steps;

        if (vm.NudgeFrequencyCommand.CanExecute(steps))
            vm.NudgeFrequencyCommand.Execute(steps);
    }

    private void Dial_PointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _dialTracking = false;
        _dialResidual = 0;
        e.Pointer.Capture(null);
    }
}