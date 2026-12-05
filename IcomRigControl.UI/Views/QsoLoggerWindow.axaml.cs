using System.Linq;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

public partial class QsoLoggerWindow : Window
{
    private QsoLoggerViewModel? _subscribedVm;

    public QsoLoggerWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    // Subscribe to the view-model's "macro expanded" event so expanded contest
    // macros are copied to the system clipboard (a view concern, kept out of the VM).
    private void OnDataContextChanged(object? sender, System.EventArgs e)
    {
        if (_subscribedVm is not null)
            _subscribedVm.MacroExpandedToClipboard -= CopyMacroToClipboard;

        _subscribedVm = DataContext as QsoLoggerViewModel;
        if (_subscribedVm is not null)
            _subscribedVm.MacroExpandedToClipboard += CopyMacroToClipboard;
    }

    private async void CopyMacroToClipboard(string text)
    {
        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard is null || string.IsNullOrEmpty(text)) return;
        await clipboard.SetTextAsync(text);
    }

    /// Opens a file picker for a MASTER.SCP master callsign list and imports it for
    /// super-check-partial.
    private async void OnImportMasterScpClick(object? sender, RoutedEventArgs e)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null || DataContext is not QsoLoggerViewModel vm) return;

        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Import MASTER.SCP",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Super-check-partial list (*.scp)")
                {
                    Patterns = new[] { "*.scp", "MASTER.SCP" }
                },
                FilePickerFileTypes.All
            }
        });

        var path = files.FirstOrDefault()?.TryGetLocalPath();
        if (!string.IsNullOrEmpty(path))
            vm.ImportMasterScp(path);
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
