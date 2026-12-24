using System;
using System.IO;
using System.Linq;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Net logging has its own NET LOGGING menu, right after LOGGING (Jim, 2026-12-24: "a separate
/// tab saying net logging"). These tests keep it from being folded back into LOGGING by accident,
/// and pin the Net Control window's crash-safe saving controls.
/// </summary>
public class NetLoggingMenuTests
{
    private static string Read(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "IcomRigControl.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return File.ReadAllText(Path.Combine(new[] { dir!.FullName }.Concat(parts).ToArray()));
    }

    [Fact]
    public void NetLoggingMenu_FollowsLogging_AndOpensNetControl()
    {
        string xaml = Read("IcomRigControl.UI", "Views", "MainWindow.axaml");
        int logging = xaml.IndexOf("Header=\"LOGGING\"", StringComparison.Ordinal);
        int netLogging = xaml.IndexOf("Header=\"NET LOGGING\"", StringComparison.Ordinal);
        int decode = xaml.IndexOf("Header=\"DECODE &amp; KEYER\"", StringComparison.Ordinal);
        int netControl = xaml.IndexOf("Command=\"{Binding OpenNetControlCommand}\"", StringComparison.Ordinal);

        Assert.True(logging >= 0 && netLogging > logging && decode > netLogging,
            "The menu order must be LOGGING, NET LOGGING, DECODE & KEYER.");
        Assert.True(netControl > netLogging && netControl < decode, "Net Control must sit in the NET LOGGING menu.");
        Assert.Equal(1, xaml.Split("OpenNetControlCommand").Length - 1); // only once — not also under LOGGING
    }

    [Fact]
    public void NetLoggingMenu_OffersAnotherNet_RightAfterNetControl()
    {
        string xaml = Read("IcomRigControl.UI", "Views", "MainWindow.axaml");
        int netControl = xaml.IndexOf("Command=\"{Binding OpenNetControlCommand}\"", StringComparison.Ordinal);
        int another = xaml.IndexOf("Header=\"Start another net (new window)\" Command=\"{Binding OpenAnotherNetCommand}\"", StringComparison.Ordinal);
        int decode = xaml.IndexOf("Header=\"DECODE &amp; KEYER\"", StringComparison.Ordinal);
        Assert.True(another > netControl && another < decode, "Start another net must follow Net Control in the NET LOGGING menu.");
    }

    [Fact]
    public void NetLoggingMenu_OffersTheStationAddressBook()
    {
        string xaml = Read("IcomRigControl.UI", "Views", "MainWindow.axaml");
        int another = xaml.IndexOf("Command=\"{Binding OpenAnotherNetCommand}\"", StringComparison.Ordinal);
        int book = xaml.IndexOf("Header=\"Station address book\" Command=\"{Binding OpenStationBookCommand}\"", StringComparison.Ordinal);
        int decode = xaml.IndexOf("Header=\"DECODE &amp; KEYER\"", StringComparison.Ordinal);
        Assert.True(book > another && book < decode, "Station address book must follow Start another net in the NET LOGGING menu.");
    }

    [Fact]
    public void NetControlWindow_OffersPastNets_AndCloseNet()
    {
        string xaml = Read("IcomRigControl.UI", "Views", "NetControlWindow.axaml");
        Assert.Contains("ItemsSource=\"{Binding PastNets}\"", xaml);
        Assert.Contains("Command=\"{Binding OpenPastNetCommand}\"", xaml);
        Assert.Contains("Content=\"Close net and start a new one\" Command=\"{Binding StartNewNetCommand}\"", xaml);
    }
}
