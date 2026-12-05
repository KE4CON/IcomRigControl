using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

public partial class AwardsWindow : Window
{
    public AwardsWindow()
    {
        InitializeComponent();
    }

    /// Opens a file picker for a cty.dat country file and hands the chosen file to the
    /// view-model to import (cache + load for full, exact DXCC resolution).
    private async void OnImportCtyClick(object? sender, RoutedEventArgs e)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null || DataContext is not AwardsViewModel vm) return;

        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Import cty.dat country file",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("cty.dat country file")
                {
                    Patterns = new[] { "cty.dat", "*.dat", "*.txt" }
                },
                FilePickerFileTypes.All
            }
        });

        var path = files.FirstOrDefault()?.TryGetLocalPath();
        if (!string.IsNullOrEmpty(path))
            vm.ImportCty(path);
    }
}
