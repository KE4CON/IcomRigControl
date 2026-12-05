using Avalonia.Controls;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

public partial class GpsDPrsWindow : Window
{
    public GpsDPrsWindow()
    {
        InitializeComponent();
    }

    protected override void OnClosed(System.EventArgs e)
    {
        base.OnClosed(e);
        (DataContext as GpsDPrsViewModel)?.Detach();
    }
}
