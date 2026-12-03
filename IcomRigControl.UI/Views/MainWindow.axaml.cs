using Avalonia;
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
    }

    /// <summary>
    /// Fit the window to whatever screen it opens on. The dashboard is a tall
    /// layout; on a small display the designed height (900) can exceed the
    /// screen's usable area, pushing the bottom — including the Settings
    /// button — off-screen where no scrollbar can reach it. So once the window
    /// is open and we know which screen it's on, clamp its size to ~95% of that
    /// screen's working area (the ScrollViewer then scrolls any overflow) and
    /// re-center it. This adapts automatically to any computer's screen size.
    /// </summary>
    protected override void OnOpened(System.EventArgs e)
    {
        base.OnOpened(e);

        var screen = Screens.ScreenFromWindow(this) ?? Screens.Primary;
        if (screen is null) return;

        double scale = screen.Scaling <= 0 ? 1.0 : screen.Scaling;
        double workWidthDip = screen.WorkingArea.Width / scale;
        double workHeightDip = screen.WorkingArea.Height / scale;

        double maxW = workWidthDip * 0.95;
        double maxH = workHeightDip * 0.95;

        bool resized = false;
        if (Width > maxW) { Width = maxW; resized = true; }
        if (Height > maxH) { Height = maxH; resized = true; }

        if (resized)
        {
            // Re-center on the working area after shrinking.
            Position = new PixelPoint(
                screen.WorkingArea.X + (int)((screen.WorkingArea.Width - Width * scale) / 2),
                screen.WorkingArea.Y + (int)((screen.WorkingArea.Height - Height * scale) / 2));
        }
    }

    private void OnDataContextChanged(object? sender, System.EventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
        {
            vm.TransceiverInstance.WaveformUpdated += (_, waveform) =>
            {
                Dispatcher.UIThread.Post(() => Waterfall.PushSweep(waveform));
            };
        }
    }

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
}