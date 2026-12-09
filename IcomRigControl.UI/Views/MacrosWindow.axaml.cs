using Avalonia.Controls;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

public partial class MacrosWindow : Window
{
    public MacrosWindow()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            if (DataContext is MacrosViewModel vm)
                vm.ConfirmDeleteAsync = msg => ConfirmDialog.ShowAsync(this, msg);
        };
    }
}
