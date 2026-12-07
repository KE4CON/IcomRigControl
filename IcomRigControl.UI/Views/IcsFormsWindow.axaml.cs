using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

public partial class IcsFormsWindow : Window
{
    public IcsFormsWindow()
    {
        InitializeComponent();
    }

    private async void OnSaveTextClick(object? sender, RoutedEventArgs e)
        => await SaveAsync(csv: false, "Plain text (*.txt)", "*.txt", ".txt");

    private async void OnSaveCsvClick(object? sender, RoutedEventArgs e)
        => await SaveAsync(csv: true, "Comma-separated values (*.csv)", "*.csv", ".csv");

    private async Task SaveAsync(bool csv, string typeName, string pattern, string ext)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null || DataContext is not IcsFormsViewModel vm) return;

        // Rebuild so the file matches exactly what the preview shows.
        vm.GenerateCommand.Execute(null);

        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = csv ? "Save ICS form as CSV" : "Save ICS form as text",
            SuggestedFileName = vm.SuggestedBaseName + ext,
            DefaultExtension = ext.TrimStart('.'),
            FileTypeChoices = new[]
            {
                new FilePickerFileType(typeName) { Patterns = new[] { pattern } },
                FilePickerFileTypes.All
            }
        });

        var path = file?.TryGetLocalPath();
        if (string.IsNullOrEmpty(path)) return;

        try
        {
            await File.WriteAllTextAsync(path, csv ? vm.RenderCsv() : vm.RenderText());
            vm.ReportSaved(path);
        }
        catch (Exception ex)
        {
            vm.ReportError($"Could not save: {ex.Message}");
        }
    }
}
