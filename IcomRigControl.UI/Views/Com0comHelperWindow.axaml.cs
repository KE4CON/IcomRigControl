using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

public partial class Com0comHelperWindow : Window
{
    private static readonly FilePickerFileType BatchType = new("Windows batch file")
    {
        Patterns = new[] { "*.bat" }
    };

    public Com0comHelperWindow()
    {
        InitializeComponent();
    }

    private async void OnSaveInstallClick(object? sender, RoutedEventArgs e)
    {
        var path = await PickBatchPathAsync("com0com-install.bat");
        if (path is not null && DataContext is Com0comHelperViewModel vm)
            vm.SaveStatus = await vm.SaveInstallBatchToAsync(path);
    }

    private async void OnSaveStartupClick(object? sender, RoutedEventArgs e)
    {
        var path = await PickBatchPathAsync("com0com-startup.bat");
        if (path is not null && DataContext is Com0comHelperViewModel vm)
            vm.SaveStatus = await vm.SaveStartupBatchToAsync(path);
    }

    private async System.Threading.Tasks.Task<string?> PickBatchPathAsync(string suggested)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null) return null;

        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save script as",
            SuggestedFileName = suggested,
            DefaultExtension = "bat",
            FileTypeChoices = new[] { BatchType }
        });
        return file?.TryGetLocalPath();
    }
}
