using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

public partial class NetControlWindow : Window
{
    public NetControlWindow()
    {
        InitializeComponent();
    }

    private async void OnSaveReportTextClick(object? sender, RoutedEventArgs e)
        => await SaveAsync(vm => vm.RenderReportText(), "", "Plain text (*.txt)", "*.txt", ".txt", "net report as text");

    private async void OnSaveReportCsvClick(object? sender, RoutedEventArgs e)
        => await SaveAsync(vm => vm.RenderReportCsv(), "", "Comma-separated values (*.csv)", "*.csv", ".csv", "net report as CSV");

    private async void OnSaveIcs309TextClick(object? sender, RoutedEventArgs e)
        => await SaveAsync(vm => vm.RenderIcs309Text(), "_ics309", "Plain text (*.txt)", "*.txt", ".txt", "ICS 309 as text");

    private async void OnSaveIcs309CsvClick(object? sender, RoutedEventArgs e)
        => await SaveAsync(vm => vm.RenderIcs309Csv(), "_ics309", "Comma-separated values (*.csv)", "*.csv", ".csv", "ICS 309 as CSV");

    private async void OnSaveAdifClick(object? sender, RoutedEventArgs e)
        => await SaveAsync(vm => vm.RenderAdif(), "", "ADIF log (*.adi)", "*.adi", ".adi", "net as ADIF");

    /// <summary>Picks a member list file (text or CSV) and hands its text to the view-model.</summary>
    private async void OnLoadMemberListClick(object? sender, RoutedEventArgs e)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null || DataContext is not NetControlViewModel vm) return;

        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Load a member list (one station per line: call, name, location, state, county)",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Text or CSV (*.txt, *.csv)") { Patterns = new[] { "*.txt", "*.csv" } },
                FilePickerFileTypes.All
            }
        });
        if (files.Count == 0) return;
        var path = files[0].TryGetLocalPath();
        if (string.IsNullOrEmpty(path)) return;

        try
        {
            vm.ImportMemberList(await File.ReadAllTextAsync(path), Path.GetFileName(path));
        }
        catch (Exception ex)
        {
            vm.ReportError($"Could not read {Path.GetFileName(path)}: {ex.Message}");
        }
    }

    private async Task SaveAsync(Func<NetControlViewModel, string> render, string suffix,
        string typeName, string pattern, string ext, string title)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null || DataContext is not NetControlViewModel vm) return;

        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save " + title,
            SuggestedFileName = vm.SuggestedBaseName + suffix + ext,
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
            vm.ReportError($"Could not save: {ex.Message}");
        }
    }
}
