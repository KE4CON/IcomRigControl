using System;
using System.IO;
using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Settings > Appearance > Main window layout (Classic / Console, 2026-12-20). Existing users must keep
/// the Classic look; the choice must survive a save and load; and the main window must host the panel
/// through PanelHost (the tests do not reference the UI project, so the window is checked by reading it,
/// as HelpMenuTests does).
/// </summary>
public class MainLayoutSettingTests
{
    private static string RepoFile(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "IcomRigControl.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(new[] { dir!.FullName }.Concat(parts).ToArray());
    }

    [Fact]
    public void Default_IsClassic() => Assert.Equal("Classic", new AppSettings().MainLayout);

    [Fact]
    public void Console_SurvivesSaveAndLoad()
    {
        string dir = Path.Combine(Path.GetTempPath(), "irc-layout-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var service = new SettingsService(Path.Combine(dir, "settings.json"));
            service.Save(new AppSettings { MainLayout = "Console" });
            Assert.Equal("Console", service.Load().MainLayout);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void MainWindow_HostsThePanelInPanelHost_AndOffersBothLayouts()
    {
        string xaml = File.ReadAllText(RepoFile("IcomRigControl.UI", "Views", "MainWindow.axaml"));
        Assert.Contains("x:Name=\"PanelHost\"", xaml);
        string code = File.ReadAllText(RepoFile("IcomRigControl.UI", "Views", "MainWindow.axaml.cs"));
        Assert.Contains("new ConsolePanelView()", code);
        Assert.Contains("new RadioPanelView()", code);
        Assert.True(File.Exists(RepoFile("IcomRigControl.UI", "Views", "ConsolePanelView.axaml")));
    }
}
