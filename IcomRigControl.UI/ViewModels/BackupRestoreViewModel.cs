using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// Backs up and restores the IcomRigControl data folder (settings, logs, reference
/// files, decoded text, and optionally recorded audio) as a single ZIP. The window's
/// code-behind runs the file pickers and calls <see cref="CreateBackupToAsync"/> /
/// <see cref="RestoreFromAsync"/>; this view-model just assembles the category selection
/// and runs <see cref="BackupService"/> off the UI thread. Backup-of-record discipline
/// (CLAUDE.md), applied to the program itself.
/// </summary>
public partial class BackupRestoreViewModel : ViewModelBase
{
    private readonly BackupService _service;

    [ObservableProperty] private bool _includeSettings = true;
    [ObservableProperty] private bool _includeLogs = true;
    [ObservableProperty] private bool _includeReference = true;
    [ObservableProperty] private bool _includeDecoded = true;
    [ObservableProperty] private bool _includeAudio;      // large — off by default

    // Restore default is a safe MERGE: keep files you already have unless this is on.
    [ObservableProperty] private bool _overwriteOnRestore;

    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _status =
        "Create a backup ZIP you can copy to a USB stick or another PC, or restore one here.";

    /// <summary>The data folder being backed up, shown so the operator knows what's covered.</summary>
    public string DataFolder { get; }

    /// <summary>The folder holding settings.json and secrets.json (the app-data folder).</summary>
    public string SettingsFolder { get; }

    public BackupRestoreViewModel(string dataFolder, string settingsFolder)
    {
        DataFolder = dataFolder;
        SettingsFolder = settingsFolder;
        _service = new BackupService(dataFolder, settingsFolder);
    }

    /// <summary>A sensible default file name for the Save dialog.</summary>
    public string SuggestedBackupFileName =>
        $"IcomRigControl-backup-{DateTime.Now:yyyyMMdd-HHmmss}.ircbackup.zip";

    private BackupCategory SelectedCategories()
    {
        var c = BackupCategory.None;
        if (IncludeSettings) c |= BackupCategory.Settings;
        if (IncludeLogs) c |= BackupCategory.Logs;
        if (IncludeReference) c |= BackupCategory.ReferenceData;
        if (IncludeDecoded) c |= BackupCategory.Decoded;
        if (IncludeAudio) c |= BackupCategory.Audio;
        return c;
    }

    /// <summary>Writes a backup to <paramref name="zipPath"/> with the current category
    /// selection. Called by the window after the Save-file picker.</summary>
    public async Task CreateBackupToAsync(string zipPath)
    {
        if (IsBusy) return;
        IsBusy = true;
        Status = "Creating backup…";
        var categories = SelectedCategories();
        try
        {
            var result = await Task.Run(() => _service.CreateBackup(zipPath, categories));
            Status = DescribeResult("Backup", result, zipPath);
        }
        catch (Exception ex)
        {
            Status = $"Backup failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Restores from <paramref name="zipPath"/> with the current category
    /// selection and overwrite choice. Called by the window after the Open-file picker.</summary>
    public async Task RestoreFromAsync(string zipPath)
    {
        if (IsBusy) return;
        IsBusy = true;
        var categories = SelectedCategories();
        var overwrite = OverwriteOnRestore;
        try
        {
            var manifest = await Task.Run(() => _service.InspectBackup(zipPath));
            if (manifest == null)
            {
                Status = "That file is not a valid IcomRigControl backup.";
                return;
            }

            Status = overwrite ? "Restoring (overwriting existing files)…" : "Restoring (keeping existing files)…";
            var result = await Task.Run(() => _service.RestoreBackup(zipPath, categories, overwrite));
            Status = DescribeResult("Restore", result, zipPath)
                     + "  Some changes take effect after you restart IcomRigControl.";
        }
        catch (Exception ex)
        {
            Status = $"Restore failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static string DescribeResult(string verb, BackupResult result, string path)
    {
        if (!result.Success)
            return $"{verb} failed: {result.Error}";

        var size = result.TotalBytes >= 1024 * 1024
            ? $"{result.TotalBytes / (1024.0 * 1024.0):F1} MB"
            : $"{result.TotalBytes / 1024.0:F0} KB";
        var head = $"{verb} complete: {result.FileCount} file(s), {size}.";

        if (result.Warnings.Count > 0)
            head += "  Notes: " + string.Join("  •  ", result.Warnings);

        return head;
    }
}
