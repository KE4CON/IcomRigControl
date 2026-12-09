using Avalonia.Controls;
using Avalonia.Input;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        AddHandler(KeyDownEvent, OnMainKeyDown, Avalonia.Interactivity.RoutingStrategies.Tunnel);
    }

    // The per-radio waterfall/trace feed and the tuning dial now live in
    // RadioPanelView (one per radio). This window keeps only the shared chrome.

    // Window-fit-to-screen is applied app-wide to every window via the WindowFit
    // behavior (see App.axaml), so no per-window clamp is needed here.

    /// <summary>F1–F12 quick-run the macro bound to that key (if any). Tunneled so a focused
    /// control doesn't swallow it; harmless when no macro is bound to the key.</summary>
    private void OnMainKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        if (e.Key < Key.F1 || e.Key > Key.F12) return;
        string key = e.Key.ToString(); // "F1".."F12"
        _ = vm.RunMacroByFunctionKeyAsync(key);
    }
}
