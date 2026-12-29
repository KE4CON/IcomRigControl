using System;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

public partial class RigServerWindow : Window
{
    public RigServerWindow()
    {
        InitializeComponent();
    }

    /// Copies what the program on the Ham Radio Deluxe link asked for, to send with a report.
    private async void OnCopyRequests(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not RigServerViewModel vm || Clipboard is not { } clipboard) return;
        try
        {
            await clipboard.SetTextAsync(string.Join(Environment.NewLine, vm.HrdRequests));
            vm.HrdStatus = $"Copied {vm.HrdRequests.Count} lines.";
        }
        catch (Exception ex)
        {
            vm.HrdStatus = $"Could not copy the list: {ex.Message}";
        }
    }
}
