using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

/// <summary>
/// The net script's reading window. The arrow keys and the space bar step through the script;
/// a timer refills the step every few seconds so {LOCAL}, {UTC} and {COUNT} stay current.
/// </summary>
public partial class NetScriptWindow : Window
{
    private static readonly TimeSpan RefreshEvery = TimeSpan.FromSeconds(10);
    private readonly DispatcherTimer _timer = new() { Interval = RefreshEvery };

    public NetScriptWindow()
    {
        InitializeComponent();
        _timer.Tick += (_, _) => (DataContext as NetScriptReaderViewModel)?.Refresh();
        _timer.Start();
        Closed += (_, _) => _timer.Stop();
        AddHandler(KeyDownEvent, OnKey, RoutingStrategies.Tunnel);
    }

    private void OnKey(object? sender, KeyEventArgs e)
    {
        if (DataContext is not NetScriptReaderViewModel vm) return;
        switch (e.Key)
        {
            case Key.Right or Key.Space or Key.PageDown:
                if (vm.NextCommand.CanExecute(null)) vm.NextCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.Left or Key.PageUp:
                if (vm.BackCommand.CanExecute(null)) vm.BackCommand.Execute(null);
                e.Handled = true;
                break;
        }
    }
}
