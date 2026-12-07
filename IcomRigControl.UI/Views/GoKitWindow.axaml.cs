using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using IcomRigControl.Services;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

public partial class GoKitWindow : Window
{
    public GoKitWindow()
    {
        InitializeComponent();
    }

    private async void OnExportJsonClick(object? sender, RoutedEventArgs e)
        => await ExportAsync(vm => vm.RenderBankJson(vm.CurrentBank!), "Go-kit bank (*.gokit.json)", "*.gokit.json", ".gokit.json", "share bank");

    private async void OnExportTextClick(object? sender, RoutedEventArgs e)
        => await ExportAsync(vm => vm.RenderBankText(vm.CurrentBank!), "Plain text (*.txt)", "*.txt", ".txt", "bank as text");

    private async void OnExportCsvClick(object? sender, RoutedEventArgs e)
        => await ExportAsync(vm => vm.RenderBankCsv(vm.CurrentBank!), "Comma-separated values (*.csv)", "*.csv", ".csv", "bank as CSV");

    private async void OnExport217ATextClick(object? sender, RoutedEventArgs e)
        => await ExportAsync(vm => vm.RenderBank217AText(vm.CurrentBank!), "Plain text (*.txt)", "*.txt", ".txt", "ICS 217A worksheet", use217AName: true);

    private async void OnExport217ACsvClick(object? sender, RoutedEventArgs e)
        => await ExportAsync(vm => vm.RenderBank217ACsv(vm.CurrentBank!), "Comma-separated values (*.csv)", "*.csv", ".csv", "ICS 217A worksheet (CSV)", use217AName: true);

    private async Task ExportAsync(Func<GoKitViewModel, string> render, string typeName, string pattern, string ext, string title, bool use217AName = false)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null || DataContext is not GoKitViewModel vm || vm.CurrentBank is null) return;

        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export " + title,
            SuggestedFileName = (use217AName ? vm.Suggested217ABaseName(vm.CurrentBank) : vm.SuggestedBaseName(vm.CurrentBank)) + ext,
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
            await File.WriteAllTextAsync(path, render(vm));
            vm.ReportSaved(path);
        }
        catch (Exception ex)
        {
            vm.ReportError($"Could not export: {ex.Message}");
        }
    }

    private async void OnImportClick(object? sender, RoutedEventArgs e)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null || DataContext is not GoKitViewModel vm) return;

        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Import a go-kit bank",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Go-kit bank (*.gokit.json, *.json)") { Patterns = new[] { "*.gokit.json", "*.json" } },
                FilePickerFileTypes.All
            }
        });

        var path = files is { Count: > 0 } ? files[0].TryGetLocalPath() : null;
        if (string.IsNullOrEmpty(path)) return;

        try
        {
            string json = await File.ReadAllTextAsync(path);
            var bank = GoKit.FromJson(json);
            if (bank is null)
            {
                vm.ReportError("That file isn't a go-kit bank (couldn't read a bank from it).");
                return;
            }
            vm.ImportBank(bank);
        }
        catch (Exception ex)
        {
            vm.ReportError($"Could not import: {ex.Message}");
        }
    }

    private async void OnImport217AClick(object? sender, RoutedEventArgs e)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null || DataContext is not GoKitViewModel vm) return;

        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Import an ICS 217A resource worksheet",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("ICS 217A worksheet (*.csv, *.pdf, *.txt)") { Patterns = new[] { "*.csv", "*.pdf", "*.txt", "*.tsv" } },
                FilePickerFileTypes.All
            }
        });

        var path = files is { Count: > 0 } ? files[0].TryGetLocalPath() : null;
        if (string.IsNullOrEmpty(path)) return;

        // Ics217A.Import reads the file (CSV or PDF) itself and never throws; the VM filters for
        // the current radio and fills the import report.
        vm.ImportIcs217A(path);
    }
}
