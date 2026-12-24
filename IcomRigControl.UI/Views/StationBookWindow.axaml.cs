using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

public partial class StationBookWindow : Window
{
    public StationBookWindow()
    {
        InitializeComponent();
    }

    /// <summary>Saves the whole address book as a CSV file the user picks.</summary>
    private async void OnSaveCsvClick(object? sender, RoutedEventArgs e)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null || DataContext is not StationBookViewModel vm) return;

        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save the station address book",
            SuggestedFileName = "station_address_book.csv",
            DefaultExtension = "csv",
            FileTypeChoices = new[]
            {
                new FilePickerFileType("Comma-separated values (*.csv)") { Patterns = new[] { "*.csv" } },
                FilePickerFileTypes.All
            }
        });
        var path = file?.TryGetLocalPath();
        if (string.IsNullOrEmpty(path)) return;

        try
        {
            await File.WriteAllTextAsync(path, vm.RenderCsv());
            vm.ReportSaved(path);
        }
        catch (Exception ex)
        {
            vm.ReportError($"Could not save: {ex.Message}");
        }
    }
}
