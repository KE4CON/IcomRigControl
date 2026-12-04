using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

public partial class QsoLoggerWindow : Window
{
    public QsoLoggerWindow()
    {
        InitializeComponent();
    }

    /// Opens a file picker for an ADIF log (e.g. exported from N1MM+, HRD, or
    /// WSJT-X) and hands the chosen file to the view-model to import into this
    /// app's own backup-of-record log.
    private async void OnImportAdifClick(object? sender, RoutedEventArgs e)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null || DataContext is not QsoLoggerViewModel vm) return;

        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Import ADIF log",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("ADIF log (*.adi, *.adif)")
                {
                    Patterns = new[] { "*.adi", "*.adif" }
                },
                FilePickerFileTypes.All
            }
        });

        var path = files.FirstOrDefault()?.TryGetLocalPath();
        if (!string.IsNullOrEmpty(path))
            vm.ImportAdif(path);
    }
}
