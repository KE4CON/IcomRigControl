using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

public partial class SatelliteWindow : Window
{
    public SatelliteWindow()
    {
        InitializeComponent();
    }

    /// Opens a file picker for a TLE (two-line element) file the operator downloaded by hand,
    /// and hands it to the view-model to cache + load.
    private async void OnImportTleClick(object? sender, RoutedEventArgs e)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null || DataContext is not SatelliteViewModel vm) return;

        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Import a TLE (two-line element) file",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("TLE file") { Patterns = new[] { "*.tle", "*.txt" } },
                FilePickerFileTypes.All
            }
        });

        var path = files.FirstOrDefault()?.TryGetLocalPath();
        if (!string.IsNullOrEmpty(path))
            vm.ImportTleFile(path);
    }

    protected override void OnClosed(EventArgs e)
    {
        (DataContext as IDisposable)?.Dispose();
        base.OnClosed(e);
    }
}
