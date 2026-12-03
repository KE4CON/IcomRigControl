using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

public partial class MemoryEditorWindow : Window
{
    public MemoryEditorWindow()
    {
        InitializeComponent();
    }

    /// Opens a file picker for an ICS-205 plan (CSV or fillable PDF) and hands
    /// the chosen file to the view-model to import.
    private async void OnImportIcs205Click(object? sender, RoutedEventArgs e)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null || DataContext is not MemoryEditorViewModel vm) return;

        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Import ICS-205 Communications Plan",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("ICS-205 plan (CSV or PDF)")
                {
                    Patterns = new[] { "*.csv", "*.tsv", "*.txt", "*.pdf" }
                },
                FilePickerFileTypes.All
            }
        });

        var file = files.FirstOrDefault();
        var path = file?.TryGetLocalPath();
        if (!string.IsNullOrEmpty(path))
            vm.ImportIcs205(path);
    }
}
