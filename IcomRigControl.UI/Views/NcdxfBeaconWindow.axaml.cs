using System;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace IcomRigControl.UI.Views;

public partial class NcdxfBeaconWindow : Window
{
    public NcdxfBeaconWindow()
    {
        InitializeComponent();
    }

    // Stop the 1-second schedule timer when the window closes.
    protected override void OnClosed(EventArgs e)
    {
        (DataContext as IDisposable)?.Dispose();
        base.OnClosed(e);
    }
}
