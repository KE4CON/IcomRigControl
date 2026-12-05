using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

public partial class BackupRestoreWindow : Window
{
    private static readonly FilePickerFileType BackupType = new("IcomRigControl backup")
    {
        Patterns = new[] { "*.ircbackup.zip", "*.zip" }
    };

    public BackupRestoreWindow()
    {
        InitializeComponent();
    }

    private async void OnCreateBackupClick(object? sender, RoutedEventArgs e)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null || DataContext is not BackupRestoreViewModel vm) return;

        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save backup as",
            SuggestedFileName = vm.SuggestedBackupFileName,
            FileTypeChoices = new[] { BackupType }
        });

        var path = file?.TryGetLocalPath();
        if (!string.IsNullOrEmpty(path))
            await vm.CreateBackupToAsync(path);
    }

    private async void OnRestoreClick(object? sender, RoutedEventArgs e)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null || DataContext is not BackupRestoreViewModel vm) return;

        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choose a backup to restore",
            AllowMultiple = false,
            FileTypeFilter = new[] { BackupType, FilePickerFileTypes.All }
        });

        var path = files.FirstOrDefault()?.TryGetLocalPath();
        if (!string.IsNullOrEmpty(path))
            await vm.RestoreFromAsync(path);
    }
}
