using System.IO.Compression;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class BackupServiceTests
{
    // Runs a test against a throwaway data root and backup path, cleaning both up after.
    private static void InTempWorkspace(Action<string, string> test)
    {
        var baseDir = Path.Combine(Path.GetTempPath(), "ircbk_" + Guid.NewGuid().ToString("N"));
        var root = Path.Combine(baseDir, "data");
        var backup = Path.Combine(baseDir, "backup.ircbackup.zip");
        Directory.CreateDirectory(root);
        try { test(root, backup); }
        finally { try { Directory.Delete(baseDir, recursive: true); } catch { /* best effort */ } }
    }

    private static void Seed(string root)
    {
        File.WriteAllText(Path.Combine(root, "settings.json"), "{\"AprsCallsign\":\"KE4CON\"}");
        Directory.CreateDirectory(Path.Combine(root, "Logs"));
        File.WriteAllText(Path.Combine(root, "Logs", "qsolog_1.adi"), "<CALL:5>W1AW<EOR>");
        File.WriteAllText(Path.Combine(root, "contests.json"), "[]");
        Directory.CreateDirectory(Path.Combine(root, "Recordings"));
        File.WriteAllText(Path.Combine(root, "Recordings", "clip.wav"), "RIFFfake");
    }

    [Fact]
    public void CreateBackup_ThenRestore_RoundTripsFilesAndContent()
    {
        InTempWorkspace((root, backup) =>
        {
            Seed(root);
            var svc = new BackupService(root);

            var create = svc.CreateBackup(backup, BackupService.DefaultCategories);
            Assert.True(create.Success, create.Error);
            Assert.True(File.Exists(backup));
            Assert.True(create.FileCount >= 3); // settings + the log + contests.json

            // Wipe the data folder entirely, then restore into a fresh root.
            Directory.Delete(root, recursive: true);
            Directory.CreateDirectory(root);

            var restore = svc.RestoreBackup(backup, BackupService.DefaultCategories, overwriteExisting: true);
            Assert.True(restore.Success, restore.Error);

            Assert.Equal("{\"AprsCallsign\":\"KE4CON\"}", File.ReadAllText(Path.Combine(root, "settings.json")));
            Assert.Equal("<CALL:5>W1AW<EOR>", File.ReadAllText(Path.Combine(root, "Logs", "qsolog_1.adi")));
            Assert.Equal("[]", File.ReadAllText(Path.Combine(root, "contests.json")));
        });
    }

    [Fact]
    public void CreateBackup_DefaultCategories_ExcludesAudio()
    {
        InTempWorkspace((root, backup) =>
        {
            Seed(root);
            var svc = new BackupService(root);
            svc.CreateBackup(backup, BackupService.DefaultCategories);

            using var zip = ZipFile.OpenRead(backup);
            Assert.DoesNotContain(zip.Entries, e => e.FullName.StartsWith("Recordings/"));
            Assert.Contains(zip.Entries, e => e.FullName == "settings.json");
        });
    }

    [Fact]
    public void CreateBackup_AllCategories_IncludesAudio()
    {
        InTempWorkspace((root, backup) =>
        {
            Seed(root);
            var svc = new BackupService(root);
            svc.CreateBackup(backup, BackupCategory.All);

            using var zip = ZipFile.OpenRead(backup);
            Assert.Contains(zip.Entries, e => e.FullName == "Recordings/clip.wav");
        });
    }

    [Fact]
    public void Restore_WithoutOverwrite_KeepsExistingFileAndWarns()
    {
        InTempWorkspace((root, backup) =>
        {
            Seed(root);
            var svc = new BackupService(root);
            svc.CreateBackup(backup, BackupService.DefaultCategories);

            // Change the live settings, then restore WITHOUT overwrite.
            File.WriteAllText(Path.Combine(root, "settings.json"), "LOCAL-CHANGED");
            var restore = svc.RestoreBackup(backup, BackupCategory.Settings, overwriteExisting: false);

            Assert.True(restore.Success);
            Assert.Equal("LOCAL-CHANGED", File.ReadAllText(Path.Combine(root, "settings.json")));
            Assert.Contains(restore.Warnings, w => w.Contains("settings.json"));
        });
    }

    [Fact]
    public void Restore_WithOverwrite_ReplacesExistingFile()
    {
        InTempWorkspace((root, backup) =>
        {
            Seed(root);
            var svc = new BackupService(root);
            svc.CreateBackup(backup, BackupService.DefaultCategories);

            File.WriteAllText(Path.Combine(root, "settings.json"), "LOCAL-CHANGED");
            var restore = svc.RestoreBackup(backup, BackupCategory.Settings, overwriteExisting: true);

            Assert.True(restore.Success);
            Assert.Equal("{\"AprsCallsign\":\"KE4CON\"}", File.ReadAllText(Path.Combine(root, "settings.json")));
        });
    }

    [Fact]
    public void Restore_MissingFile_ReturnsFailureAndDoesNotThrow()
    {
        InTempWorkspace((root, _) =>
        {
            var svc = new BackupService(root);
            var result = svc.RestoreBackup(Path.Combine(root, "nope.zip"), BackupCategory.All, true);
            Assert.False(result.Success);
            Assert.NotNull(result.Error);
        });
    }

    [Fact]
    public void Restore_InvalidZip_ReturnsFailureNotThrow()
    {
        InTempWorkspace((root, backup) =>
        {
            File.WriteAllText(backup, "this is not a zip file");
            var svc = new BackupService(root);
            var result = svc.RestoreBackup(backup, BackupCategory.All, true);
            Assert.False(result.Success);
            Assert.NotNull(result.Error);
        });
    }

    [Fact]
    public void Restore_PathTraversalEntry_IsRejected()
    {
        InTempWorkspace((root, backup) =>
        {
            // Craft a malicious backup: an entry that looks like Logs data but escapes the root.
            using (var zip = ZipFile.Open(backup, ZipArchiveMode.Create))
            {
                var entry = zip.CreateEntry("Logs/../../../evil.txt");
                using var s = entry.Open();
                var bytes = System.Text.Encoding.UTF8.GetBytes("pwned");
                s.Write(bytes, 0, bytes.Length);
            }

            var svc = new BackupService(root);
            var result = svc.RestoreBackup(backup, BackupCategory.All, overwriteExisting: true);

            // The operation completes, but the unsafe entry is skipped with a warning and
            // nothing is written above the data root.
            Assert.True(result.Success);
            Assert.Contains(result.Warnings, w => w.Contains("unsafe", StringComparison.OrdinalIgnoreCase));
            var escaped = Path.GetFullPath(Path.Combine(root, "..", "..", "..", "evil.txt"));
            Assert.False(File.Exists(escaped));
        });
    }

    [Fact]
    public void InspectBackup_ReportsCategoriesAndCount()
    {
        InTempWorkspace((root, backup) =>
        {
            Seed(root);
            var svc = new BackupService(root);
            svc.CreateBackup(backup, BackupCategory.All);

            var manifest = svc.InspectBackup(backup);
            Assert.NotNull(manifest);
            Assert.True(manifest!.FileCount >= 4);
            Assert.True((manifest.CategoriesPresent & BackupCategory.Settings) != 0);
            Assert.True((manifest.CategoriesPresent & BackupCategory.Logs) != 0);
            Assert.True((manifest.CategoriesPresent & BackupCategory.Audio) != 0);
            Assert.NotNull(manifest.CreatedByVersion);
        });
    }

    [Fact]
    public void InspectBackup_NonBackupFile_ReturnsNull()
    {
        InTempWorkspace((root, backup) =>
        {
            File.WriteAllText(backup, "nope");
            var svc = new BackupService(root);
            Assert.Null(svc.InspectBackup(backup));
        });
    }

    [Fact]
    public void CreateBackup_EmptySelection_SucceedsWithEmptyWarning()
    {
        InTempWorkspace((root, backup) =>
        {
            Seed(root);
            var svc = new BackupService(root);
            var result = svc.CreateBackup(backup, BackupCategory.None);
            Assert.True(result.Success);
            Assert.Equal(0, result.FileCount);
            Assert.Contains(result.Warnings, w => w.Contains("empty", StringComparison.OrdinalIgnoreCase));
        });
    }
}
