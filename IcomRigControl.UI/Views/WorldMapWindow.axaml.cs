using System;
using Avalonia.Controls;

namespace IcomRigControl.UI.Views;

public partial class WorldMapWindow : Window
{
    public WorldMapWindow()
    {
        InitializeComponent();
    }

    protected override void OnClosed(EventArgs e)
    {
        (DataContext as IDisposable)?.Dispose();
        base.OnClosed(e);
    }
}
