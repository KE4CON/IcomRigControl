using Avalonia.Controls;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

public partial class BatteryWindow : Window
{
    public BatteryWindow()
    {
        InitializeComponent();
    }

    protected override void OnClosed(System.EventArgs e)
    {
        base.OnClosed(e);
        (DataContext as BatteryViewModel)?.Detach();
    }
}
