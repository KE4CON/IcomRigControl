using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

public partial class AntennaTuneWindow : Window
{
    public AntennaTuneWindow()
    {
        InitializeComponent();
        // Esc unkeys from anywhere in the window (tunnel, so a focused box can't swallow it).
        AddHandler(KeyDownEvent, OnWindowKeyDown, RoutingStrategies.Tunnel);
        Opened += (_, _) => (DataContext as AntennaTuneViewModel)?.Start();
        Closed += (_, _) => (DataContext as IDisposable)?.Dispose();
    }

    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        (DataContext as AntennaTuneViewModel)?.StopTransmit();
        e.Handled = true;
    }
}
