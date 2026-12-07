using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using IcomRigControl.Services;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

public partial class RadiogramWindow : Window
{
    public RadiogramWindow()
    {
        InitializeComponent();
    }

    private async void OnSaveRowClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Control { Tag: Radiogram r }) return;
        var top = TopLevel.GetTopLevel(this);
        if (top is null || DataContext is not RadiogramViewModel vm) return;

        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = $"Save radiogram NR {r.Number}",
            SuggestedFileName = vm.SuggestedBaseName(r) + ".txt",
            DefaultExtension = "txt",
            FileTypeChoices = new[]
            {
                new FilePickerFileType("Plain text (*.txt)") { Patterns = new[] { "*.txt" } },
                FilePickerFileTypes.All
            }
        });

        var path = file?.TryGetLocalPath();
        if (string.IsNullOrEmpty(path)) return;

        try
        {
            // The printable form plus the on-air sending form, so one file has both.
            string body = vm.RenderText(r) + "\r\n--- SENDING FORM (on air) ---\r\n\r\n" + vm.RenderTransmit(r);
            await File.WriteAllTextAsync(path, body);
            vm.ReportSaved(path);
        }
        catch (Exception ex)
        {
            vm.ReportError($"Could not save: {ex.Message}");
        }
    }
}
