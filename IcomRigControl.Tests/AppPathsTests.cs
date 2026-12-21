using System;
using System.IO;
using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// The picture-taking tool (<c>--capture-shots</c>) must never touch the operator's own files. On
/// 2026-12-20 it ran on the owner's real settings, was closed partway, and left Receive-Only (TX Inhibit)
/// switched on in them. Redirecting is process-wide, so these tests never run beside others.
/// </summary>
[Collection("SerialIo")]
public class AppPathsTests
{
    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "IcomRigControl.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return dir!.FullName;
    }

    [Fact]
    public void Redirected_EveryFolderIsInsideTheThrowawayFolder_AndComesBackAfter()
    {
        string realSettings = AppPaths.SettingsFile, realData = AppPaths.DataFolder;
        string root = Directory.CreateTempSubdirectory("irc-paths-").FullName;
        try
        {
            using (AppPaths.RedirectTo(root))
            {
                Assert.True(AppPaths.IsRedirected);
                string?[] paths =
                {
                    AppPaths.SettingsFolder, AppPaths.SettingsFile, AppPaths.DataFolder, AppPaths.HomeFolder,
                    AppPaths.LocalAppDataFolder, ContestCatalog.DefaultCatalogPath, BandRecorder.RecordingsDir,
                    BandRecorder.QsoAudioDir, new CtyService().CachePath, new MasterScpStore().CachePath,
                    new WhisperModelStore().ModelDirectory, WsjtxConfigurator.DefaultIniPath(),
                    PatConfigWriter.DefaultConfigPath(),
                };
                Assert.All(paths, p => Assert.StartsWith(root + Path.DirectorySeparatorChar, p));
                Assert.Throws<InvalidOperationException>(() => AppPaths.RedirectTo(root));
            }
            Assert.False(AppPaths.IsRedirected);
            Assert.Equal(realSettings, AppPaths.SettingsFile);
            Assert.Equal(realData, AppPaths.DataFolder);
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public void Redirected_StartsInDemoMode_AndTurningOnReceiveOnlyStaysInTheThrowawayFolder()
    {
        string root = Directory.CreateTempSubdirectory("irc-paths-").FullName;
        try
        {
            using (AppPaths.RedirectTo(root))
            {
                var service = new SettingsService(AppPaths.SettingsFile);
                var settings = service.Load();
                Assert.Equal("Demo", settings.ConnectionMode); // never a real radio
                settings.TransmitInhibited = true;
                service.Save(settings);
            }
            Assert.True(File.Exists(Path.Combine(root, "AppData", AppPaths.FolderName, AppPaths.SettingsFileName)));
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public void OnlyAppPaths_AsksTheOperatingSystemForAPersonalFolder()
    {
        // A class that looks the folder up itself would slip past the redirection.
        string root = RepoRoot();
        var offenders = Directory.GetDirectories(root, "IcomRigControl.*")
            .Where(d => !d.EndsWith("IcomRigControl.Tests", StringComparison.Ordinal))
            .SelectMany(d => Directory.GetFiles(d, "*.cs", SearchOption.AllDirectories))
            .Where(f => !f.Split(Path.DirectorySeparatorChar).Any(part => part is "obj" or "bin"))
            .Where(f => Path.GetFileName(f) != "AppPaths.cs")
            .Where(f => File.ReadAllText(f).Contains("SpecialFolder.", StringComparison.Ordinal))
            .Select(f => Path.GetRelativePath(root, f));
        Assert.Empty(offenders);
    }

    [Fact]
    public void PictureTool_RedirectsBeforeTheProgramStarts_AndRefusesOtherwise()
    {
        // The tests do not reference the UI project, so its source is checked, as HelpMenuTests does.
        string main = File.ReadAllText(Path.Combine(RepoRoot(), "IcomRigControl.UI", "Program.cs"));
        int redirect = main.IndexOf("using (AppPaths.RedirectTo(", StringComparison.Ordinal);
        int start = main.IndexOf("BuildAvaloniaApp().StartWithClassicDesktopLifetime", StringComparison.Ordinal);
        Assert.InRange(redirect, 0, start);
        string tool = File.ReadAllText(Path.Combine(RepoRoot(), "IcomRigControl.UI", "Capture", "ShotCapture.cs"));
        Assert.Contains("if (!AppPaths.IsRedirected)", tool);
    }
}
