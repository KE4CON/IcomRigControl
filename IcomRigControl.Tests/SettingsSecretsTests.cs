using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Owner decision B (2026-12-12): settings live in the per-user app-data folder, secrets in
/// a separate secrets.json, and the old Documents/IcomRigControl/settings.json is moved once.
/// </summary>
public class SettingsSecretsTests
{
    private static void InTempDir(Action<string> test)
    {
        var dir = Path.Combine(Path.GetTempPath(), "ircset_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try { test(dir); }
        finally { try { Directory.Delete(dir, recursive: true); } catch { /* best effort */ } }
    }

    [Fact]
    public void SecretNames_AreExactlyThePasswordsKeysAndTokens()
    {
        string[] expected =
        {
            "RemoteAuthToken", "SecondRadioRemoteAuthToken", "WebRemoteToken", "MqttPassword",
            "QrzPassword", "HamQthPassword", "CloudlogApiKey", "ClubLogPassword", "ClubLogApiKey",
            "QrzLogbookApiKey", "EqslPassword", "IcomLanPassword",
        };
        Assert.Equal(expected.OrderBy(n => n), SettingsService.SecretNames.OrderBy(n => n));
    }

    [Fact]
    public void Save_PutsSecretsInSecretsJson_AndLoadPutsThemBack()
    {
        InTempDir(dir =>
        {
            var path = Path.Combine(dir, "settings.json");
            var service = new SettingsService(path);
            service.Save(new AppSettings { AprsCallsign = "KE4CON", QrzPassword = "qrz-pass", WebRemoteToken = "k7dm-x3qa-9fwe" });

            string settingsText = File.ReadAllText(path);
            Assert.Contains("KE4CON", settingsText);
            Assert.DoesNotContain("qrz-pass", settingsText);
            Assert.DoesNotContain("QrzPassword", settingsText);
            Assert.DoesNotContain("k7dm-x3qa-9fwe", settingsText);

            Assert.Equal(Path.Combine(dir, "secrets.json"), service.SecretsPath);
            string secretsText = File.ReadAllText(service.SecretsPath);
            Assert.Contains("qrz-pass", secretsText);
            Assert.Contains("k7dm-x3qa-9fwe", secretsText);
            Assert.DoesNotContain("KE4CON", secretsText);

            var loaded = service.Load();
            Assert.Equal("KE4CON", loaded.AprsCallsign);
            Assert.Equal("qrz-pass", loaded.QrzPassword);
            Assert.Equal("k7dm-x3qa-9fwe", loaded.WebRemoteToken);
        });
    }

    [Fact]
    public void NetworkMode_RadioLoginPasswordGoesToSecrets_AddressAndUserStayInSettings()
    {
        InTempDir(dir =>
        {
            var service = new SettingsService(Path.Combine(dir, "settings.json"));
            service.Save(new AppSettings
            {
                ConnectionMode = "Network", IcomLanHost = "192.168.1.50", IcomLanControlPort = 50011,
                IcomLanUser = "ke4con", IcomLanPassword = "radio-pass-123",
            });

            string settingsText = File.ReadAllText(Path.Combine(dir, "settings.json"));
            Assert.Contains("192.168.1.50", settingsText);
            Assert.Contains("ke4con", settingsText);
            Assert.DoesNotContain("radio-pass-123", settingsText);
            Assert.Contains("radio-pass-123", File.ReadAllText(service.SecretsPath));

            var loaded = service.Load();
            Assert.Equal("Network", loaded.ConnectionMode);
            Assert.Equal(50011, loaded.IcomLanControlPort);
            Assert.Equal("radio-pass-123", loaded.IcomLanPassword);
        });
    }

    [Fact]
    public void NetworkMode_Defaults_AreTheRadiosDefaultControlPortAndEmptyLogin()
    {
        var s = new AppSettings();
        Assert.Equal(50001, s.IcomLanControlPort);   // IC-705 Advanced Manual: Control Port (UDP) default
        Assert.Equal("", s.IcomLanHost);
        Assert.Equal("", s.IcomLanUser);
        Assert.Equal("", s.IcomLanPassword);
    }

    [Fact]
    public void SecretsFile_IsReadableOnlyByTheUser_OnMacAndLinux()
    {
        if (OperatingSystem.IsWindows()) return; // Windows: the per-user profile folder's own permissions apply
        InTempDir(dir =>
        {
            var service = new SettingsService(Path.Combine(dir, "settings.json"));
            service.Save(new AppSettings { MqttPassword = "x" });
            if (!OperatingSystem.IsWindows())
                Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(service.SecretsPath));
        });
    }

    [Fact]
    public void Load_OlderSettingsJsonWithSecrets_UsesThem_AndMovesThemIntoSecretsJson()
    {
        InTempDir(dir =>
        {
            var path = Path.Combine(dir, "settings.json");
            File.WriteAllText(path, "{\"AprsCallsign\":\"KE4CON\",\"QrzPassword\":\"from-old-file\"}");
            File.WriteAllText(Path.Combine(dir, "secrets.json"), "{\"QrzPassword\":\"stale\"}");

            var loaded = new SettingsService(path).Load();

            Assert.Equal("from-old-file", loaded.QrzPassword);
            Assert.DoesNotContain("from-old-file", File.ReadAllText(path));
            Assert.Contains("from-old-file", File.ReadAllText(Path.Combine(dir, "secrets.json")));
            Assert.Equal("from-old-file", new SettingsService(path).Load().QrzPassword);
        });
    }

    [Fact]
    public void MoveFromOldFolder_MovesEverything_DeletesTheOldFile_AndLeavesANote()
    {
        InTempDir(dir =>
        {
            var oldFolder = Path.Combine(dir, "Documents", "IcomRigControl");
            var newFile = Path.Combine(dir, "AppData", "IcomRigControl", "settings.json");
            Directory.CreateDirectory(oldFolder);
            File.WriteAllText(Path.Combine(oldFolder, "settings.json"),
                "{\"AprsCallsign\":\"KE4CON\",\"RadioModel\":\"IC705\",\"ClubLogApiKey\":\"cl-key\"}");

            string? message = SettingsService.MoveFromOldFolder(oldFolder, newFile);

            Assert.NotNull(message);
            Assert.StartsWith("Settings moved", message);
            Assert.False(File.Exists(Path.Combine(oldFolder, "settings.json")));
            Assert.True(File.Exists(Path.Combine(oldFolder, SettingsService.MovedNoteFileName)));
            var loaded = new SettingsService(newFile).Load();
            Assert.Equal("KE4CON", loaded.AprsCallsign);
            Assert.Equal("IC705", loaded.RadioModel);
            Assert.Equal("cl-key", loaded.ClubLogApiKey);
            Assert.DoesNotContain("cl-key", File.ReadAllText(newFile));
        });
    }

    [Fact]
    public void MoveFromOldFolder_LeavesEverythingAlone_WhenTheNewFileExists()
    {
        InTempDir(dir =>
        {
            var oldFolder = Path.Combine(dir, "old");
            var newFile = Path.Combine(dir, "new", "settings.json");
            Directory.CreateDirectory(oldFolder);
            File.WriteAllText(Path.Combine(oldFolder, "settings.json"), "{\"AprsCallsign\":\"OLD\"}");
            new SettingsService(newFile).Save(new AppSettings { AprsCallsign = "NEW" });

            Assert.Null(SettingsService.MoveFromOldFolder(oldFolder, newFile));
            Assert.True(File.Exists(Path.Combine(oldFolder, "settings.json")));
            Assert.Equal("NEW", new SettingsService(newFile).Load().AprsCallsign);
        });
    }

    [Fact]
    public void MoveFromOldFolder_NothingToMove_ReturnsNull()
    {
        InTempDir(dir =>
            Assert.Null(SettingsService.MoveFromOldFolder(Path.Combine(dir, "old"), Path.Combine(dir, "new", "settings.json"))));
    }

    [Fact]
    public void Backup_TakesSettingsAndSecretsFromTheSettingsFolder_AndRestoresThemThere()
    {
        InTempDir(dir =>
        {
            var data = Path.Combine(dir, "data");
            var settingsFolder = Path.Combine(dir, "appdata");
            var zip = Path.Combine(dir, "b.zip");
            Directory.CreateDirectory(Path.Combine(data, "Logs"));
            File.WriteAllText(Path.Combine(data, "Logs", "q.adi"), "<CALL:5>W1AW<EOR>");
            new SettingsService(Path.Combine(settingsFolder, "settings.json"))
                .Save(new AppSettings { AprsCallsign = "KE4CON", EqslPassword = "eq" });

            var svc = new BackupService(data, settingsFolder);
            Assert.True(svc.CreateBackup(zip, BackupService.DefaultCategories).Success);
            using (var archive = ZipFile.OpenRead(zip))
            {
                Assert.NotNull(archive.GetEntry("settings.json"));
                Assert.NotNull(archive.GetEntry("secrets.json"));
            }

            Directory.Delete(settingsFolder, recursive: true);
            var restore = svc.RestoreBackup(zip, BackupService.DefaultCategories, overwriteExisting: true);
            Assert.True(restore.Success, restore.Error);
            Assert.False(File.Exists(Path.Combine(data, "settings.json")));
            var loaded = new SettingsService(Path.Combine(settingsFolder, "settings.json")).Load();
            Assert.Equal("KE4CON", loaded.AprsCallsign);
            Assert.Equal("eq", loaded.EqslPassword);
        });
    }

    [Fact]
    public void Restore_OlderBackupWithSecretsInSettingsJson_GoesToTheSettingsFolder_AndLoadsThem()
    {
        InTempDir(dir =>
        {
            var data = Path.Combine(dir, "data");
            var settingsFolder = Path.Combine(dir, "appdata");
            var zip = Path.Combine(dir, "old.zip");
            Directory.CreateDirectory(data);
            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                var e = archive.CreateEntry("settings.json");
                using var w = new StreamWriter(e.Open());
                w.Write("{\"AprsCallsign\":\"KE4CON\",\"HamQthPassword\":\"hq\"}");
            }

            var restore = new BackupService(data, settingsFolder)
                .RestoreBackup(zip, BackupCategory.Settings, overwriteExisting: true);
            Assert.True(restore.Success, restore.Error);

            var loaded = new SettingsService(Path.Combine(settingsFolder, "settings.json")).Load();
            Assert.Equal("hq", loaded.HamQthPassword);
            Assert.DoesNotContain("\"hq\"", File.ReadAllText(Path.Combine(settingsFolder, "settings.json")));
        });
    }
}
