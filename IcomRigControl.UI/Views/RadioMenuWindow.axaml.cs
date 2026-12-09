using Avalonia.Controls;
using Avalonia.Interactivity;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

public partial class RadioMenuWindow : Window
{
    public RadioMenuWindow()
    {
        InitializeComponent();
    }

    protected override void OnOpened(System.EventArgs e)
    {
        base.OnOpened(e);
        // Read every shown setting's current value from the radio when the window appears.
        if (DataContext is RadioMenuViewModel vm && vm.RefreshCommand.CanExecute(null))
            vm.RefreshCommand.Execute(null);
    }

    protected override void OnClosed(System.EventArgs e)
    {
        if (DataContext is RadioMenuViewModel vm) vm.Dispose();
        base.OnClosed(e);
    }
}
