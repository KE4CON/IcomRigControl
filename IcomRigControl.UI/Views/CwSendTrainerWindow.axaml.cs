using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

/// <summary>
/// Code-behind for the CW Send Trainer. It turns the on-screen KEY pad's pointer
/// press/release and the space bar into straight-key down/up events on the view-model's
/// <see cref="CwSendTrainerViewModel.StraightKeyDown"/> / StraightKeyUp — the raw timing the
/// grader needs. All grading logic lives in the view-model and CivEngine; this only forwards
/// key edges.
/// </summary>
public partial class CwSendTrainerWindow : Window
{
    private bool _spaceHeld;

    public CwSendTrainerWindow()
    {
        InitializeComponent();

        var pad = this.FindControl<Border>("KeyPad");
        if (pad is not null)
        {
            pad.PointerPressed += OnPadPressed;
            pad.PointerReleased += OnPadReleased;
            pad.PointerExited += OnPadReleased; // dragging off the pad releases the key
        }

        AddHandler(KeyDownEvent, OnWindowKeyDown, RoutingStrategies.Tunnel);
        AddHandler(KeyUpEvent, OnWindowKeyUp, RoutingStrategies.Tunnel);
    }

    private CwSendTrainerViewModel? Vm => DataContext as CwSendTrainerViewModel;

    private void OnPadPressed(object? sender, PointerPressedEventArgs e) => Vm?.StraightKeyDown();
    private void OnPadReleased(object? sender, RoutedEventArgs e) => Vm?.StraightKeyUp();

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Space) return;
        e.Handled = true;              // don't let Space click a focused button
        if (_spaceHeld) return;        // ignore OS auto-repeat
        _spaceHeld = true;
        Vm?.StraightKeyDown();
    }

    private void OnWindowKeyUp(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Space) return;
        e.Handled = true;
        _spaceHeld = false;
        Vm?.StraightKeyUp();
    }
}
