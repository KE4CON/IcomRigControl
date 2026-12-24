using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

public partial class StationBookWindow : Window
{
    private StationBookViewModel? _vm;

    public StationBookWindow()
    {
        InitializeComponent();
        DetailsForm.AddHandler(KeyDownEvent, OnFormKeyDown, RoutingStrategies.Tunnel);
        DataContextChanged += (_, _) =>
        {
            if (_vm is not null) _vm.ReadyForNextStation -= OnReadyForNextStation;
            _vm = DataContext as StationBookViewModel;
            if (_vm is not null) _vm.ReadyForNextStation += OnReadyForNextStation;
        };
    }

    // After a new station is saved the form is cleared: put the cursor back in Call for the next one.
    private void OnReadyForNextStation(object? sender, EventArgs e) => CallBox.Focus();

    // Enter in a one-line box of the form saves, so a roster can be typed in without the mouse.
    private void OnFormKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || e.Source is not TextBox box || box.AcceptsReturn || DataContext is not StationBookViewModel vm) return;
        if (vm.SaveCommand.CanExecute(null)) vm.SaveCommand.Execute(null);
        e.Handled = true;
    }

    /// <summary>Picks a roster file and shows how it was read. Nothing is saved until Save to the member list.</summary>
    private async void OnLoadRosterClick(object? sender, RoutedEventArgs e)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null || DataContext is not StationBookViewModel vm) return;
        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Load a roster file (CSV or tab-separated, with a heading row)",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Roster (*.csv, *.txt, *.tsv)") { Patterns = new[] { "*.csv", "*.txt", "*.tsv" } },
                FilePickerFileTypes.All
            }
        });
        if (files.Count == 0) return;
        var path = files[0].TryGetLocalPath();
        if (string.IsNullOrEmpty(path)) return;
        try
        {
            vm.BeginImport(await File.ReadAllTextAsync(path), Path.GetFileName(path));
        }
        catch (Exception ex)
        {
            vm.ReportError($"Could not read {Path.GetFileName(path)}: {ex.Message}");
        }
    }

    /// <summary>Saves an empty roster file with the headings in it, to fill in with a spreadsheet program.</summary>
    private async void OnSaveBlankRosterClick(object? sender, RoutedEventArgs e)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null || DataContext is not StationBookViewModel vm) return;
        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save a blank roster file",
            SuggestedFileName = "roster.csv",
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
            await File.WriteAllTextAsync(path, StationBookViewModel.BlankRosterText());
            vm.ReportSaved(path + ". Open it in a spreadsheet program, type one station per row under the headings, save it as CSV, then use Load roster file….");
        }
        catch (Exception ex)
        {
            vm.ReportError($"Could not save: {ex.Message}");
        }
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
