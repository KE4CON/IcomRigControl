using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// KE4CON Engineering Standard 1.3.1: every program has a visible Help menu with User Manual (online),
/// What's new and About, and the manual address is one named constant. These tests keep it from being
/// forgotten or quietly removed.
/// </summary>
[Collection("SerialIo")] // HelpLinks.Opener is a static hook; keep these tests from running in parallel with each other
public class HelpMenuTests
{
    private static string RepoFile(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "IcomRigControl.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(new[] { dir!.FullName }.Concat(parts).ToArray());
    }

    [Fact]
    public void Main_window_has_a_help_menu_with_the_three_entries_in_order()
    {
        string xaml = File.ReadAllText(RepoFile("IcomRigControl.UI", "Views", "MainWindow.axaml"));
        Assert.Contains("x:Name=\"HelpMenu\" Header=\"HELP\"", xaml);
        int manual = xaml.IndexOf("Header=\"User Manual (online)\" Command=\"{Binding OpenManualCommand}\"", StringComparison.Ordinal);
        int news = xaml.IndexOf("Header=\"What's new\" Command=\"{Binding OpenWhatsNewCommand}\"", StringComparison.Ordinal);
        int about = xaml.IndexOf("Header=\"About IcomRigControl\" Command=\"{Binding OpenAboutCommand}\"", StringComparison.Ordinal);
        Assert.True(manual > 0 && news > manual && about > news, "HELP must list User Manual (online), What's new, About — in that order");
    }

    [Fact]
    public void Manual_addresses_point_at_the_published_web_manual()
    {
        Assert.Equal("https://ke4con.github.io/IcomRigControl/", AppInfo.ManualUrl);
        Assert.Equal(AppInfo.ManualUrl + "#cl-1", AppInfo.WhatsNewUrl);
        string reader = File.ReadAllText(RepoFile("docs", "build_reader.py"));
        Assert.Contains("\"id\": \"cl-1\"", reader); // the anchor What's new relies on
    }

    [Fact]
    public void HelpLinks_opens_the_address_and_reports_a_failure_instead_of_throwing()
    {
        var original = HelpLinks.Opener;
        try
        {
            var opened = new List<string>();
            HelpLinks.Opener = opened.Add;
            HelpLinks.Open(AppInfo.ManualUrl);
            Assert.Equal(new[] { AppInfo.ManualUrl }, opened);

            string? reported = null;
            Action<string> handler = m => reported = m;
            HelpLinks.Failed += handler;
            HelpLinks.Opener = _ => throw new InvalidOperationException("no browser");
            HelpLinks.Open(AppInfo.WhatsNewUrl);
            HelpLinks.Failed -= handler;
            Assert.NotNull(reported);
            Assert.Contains(AppInfo.WhatsNewUrl, reported);
        }
        finally { HelpLinks.Opener = original; }
    }

    [Fact]
    public void About_shows_name_version_copyright_and_the_GPL_notice()
    {
        Assert.StartsWith("IcomRigControl ", AppInfo.NameAndVersion(typeof(AppInfo).Assembly));
        Assert.Contains("KE4CON", AppInfo.Copyright);
        Assert.Contains("GNU General Public License", AppInfo.LicenseNotice);
        Assert.Contains(AppInfo.SourceUrl, AppInfo.LicenseNotice);
    }
}
