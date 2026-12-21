using Avalonia.Controls;
using Avalonia.Input;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

public partial class MainWindow : Window
{
    private RadioPanelView? _classicPanel;
    private ConsolePanelView? _consolePanel;
    private MainWindowViewModel? _vm;

    public MainWindow()
    {
        InitializeComponent();
        AddHandler(KeyDownEvent, OnMainKeyDown, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        DataContextChanged += (_, _) => OnViewModelChanged();
    }

    // The per-radio waterfall/trace feed and the tuning dial live in the panel view (Classic
    // RadioPanelView or ConsolePanelView). This window keeps only the shared chrome and shows the
    // layout chosen in Settings. Each view is made once and kept, so switching back and forth
    // never builds a second copy of a panel.
    private void OnViewModelChanged()
    {
        if (_vm is not null) _vm.PropertyChanged -= OnVmPropertyChanged;
        _vm = DataContext as MainWindowViewModel;
        if (_vm is not null) _vm.PropertyChanged += OnVmPropertyChanged;
        ShowChosenPanel();
    }

    private void OnVmPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainWindowViewModel.UseConsoleLayout)) ShowChosenPanel();
    }

    private void ShowChosenPanel()
    {
        if (_vm is null) { PanelHost.Content = null; return; }
        Control view = _vm.UseConsoleLayout
            ? _consolePanel ??= new ConsolePanelView()
            : _classicPanel ??= new RadioPanelView();
        view.DataContext = _vm.Panel;
        if (!ReferenceEquals(PanelHost.Content, view)) PanelHost.Content = view;
    }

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
