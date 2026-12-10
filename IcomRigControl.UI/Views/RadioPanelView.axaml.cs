using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

/// <summary>
/// One radio's front panel (VFO head, waterfall hero, meters, control drawer). The
/// code-behind here drives the waterfall/trace feed and the rotary tuning dial against
/// this panel's own <see cref="RadioPanelViewModel"/>, so each panel drives its own radio.
/// </summary>
public partial class RadioPanelView : UserControl
{
    public RadioPanelView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, System.EventArgs e)
    {
        if (DataContext is RadioPanelViewModel vm)
        {
            vm.Transceiver.WaveformUpdated += (_, waveform) =>
            {
                // One sweep feeds the single combined scope control (trace + waterfall).
                Dispatcher.UIThread.Post(() => Scope.PushSweep(waveform));
            };
            Scope.MarkerPlaced += OnScopeMarkerPlaced;
            Scope.FrequencyClicked += OnScopeFrequencyClicked;
        }
    }

    /// The user clicked the scope in marker mode: turn the 0..1 position into a frequency
    /// (via the same center/span mapping the axis labels and click-to-tune use) and drop a
    /// labeled marker.
    private void OnScopeMarkerPlaced(object? sender, double fraction)
    {
        if (DataContext is not RadioPanelViewModel vm) return;
        long center = vm.Transceiver.FrequencyHz;
        long span = vm.Transceiver.CurrentSpanHz;
        int pixelX = (int)(fraction * 474);
        long freq = CivEngine.WaterfallFrequencyMapper.PixelToFrequency(pixelX, 475, center, span);
        Scope.AddMarker(fraction, CivEngine.WaterfallFrequencyMapper.FormatFrequencyLabel(freq));
    }

    /// The user clicked the scope with marker mode OFF: tune the radio to that 0..1 position.
    private void OnScopeFrequencyClicked(object? sender, double fraction)
    {
        if (DataContext is not RadioPanelViewModel vm) return;
        fraction = System.Math.Clamp(fraction, 0.0, 1.0);
        if (vm.TuneToWaterfallPositionCommand.CanExecute(fraction))
            vm.TuneToWaterfallPositionCommand.Execute(fraction);
    }

    private void ResetPeak_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => Scope.ResetPeakHold();
    private void ClearMarkers_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e) => Scope.ClearMarkers();

    // --- Tuning dial ---------------------------------------------------------
    // The round knob is a rotary encoder: dragging it clockwise tunes up,
    // counter-clockwise tunes down, one step per ~15 degrees of rotation. The step
    // size (10 Hz / 100 Hz / 1 kHz) is chosen by the buttons under the dial and lives
    // in the ViewModel (TuningStepHz); each step calls NudgeFrequency.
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

    // Point the indicator dot at the cursor so the knob visibly turns as you drag. The
    // dot sits at the top (north) by default; a RotateTransform angle is clockwise
    // degrees, and north is -90 deg in the Atan2 screen convention, so the clockwise
    // turn from north to the cursor direction is (screenDeg + 90).
    private void UpdateDialVisual(double screenAngleRad)
    {
        if (DialKnob?.RenderTransform is Avalonia.Media.RotateTransform rt)
            rt.Angle = (screenAngleRad * 180.0 / System.Math.PI) + 90.0;
    }

    private void Dial_PointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_dialTracking || sender is not Border b) return;
        if (DataContext is not RadioPanelViewModel vm) return;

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
