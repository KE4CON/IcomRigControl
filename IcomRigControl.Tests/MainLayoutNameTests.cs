using System;
using System.IO;
using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// The view name on the main window (2026-12-21): with a light theme Jim could not tell the Console layout
/// from Classic, so the window now says "Classic", "Light Console" or "Dark Console".
/// </summary>
public class MainLayoutNameTests
{
    [Theory]
    [InlineData("Classic", "Soft", "Light", "Classic")]
    [InlineData("Classic", "Soft", "Dark", "Classic")]
    [InlineData("", "Soft", "Light", "Classic")]
    [InlineData(null, "Soft", "Dark", "Classic")]
    [InlineData("Console", "Soft", "Light", "Light Console")]
    [InlineData("console", "Modern", "light", "Light Console")]
    [InlineData("Console", "Soft", "Dark", "Dark Console")]
    [InlineData("Console", "Night", "Light", "Dark Console")] // Night (red) is always dark
    public void Describe_NamesTheView(string? layout, string style, string mode, string expected)
        => Assert.Equal(expected, MainLayoutName.Describe(layout, style, mode));

    [Fact]
    public void Defaults_AreClassic() => Assert.Equal("Classic", MainLayoutName.Describe(new AppSettings()));

    [Fact]
    public void MainWindow_ShowsTheViewName()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "IcomRigControl.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        string xaml = File.ReadAllText(Path.Combine(dir!.FullName, "IcomRigControl.UI", "Views", "MainWindow.axaml"));
        Assert.Contains("x:Name=\"LayoutNameChip\"", xaml);
        Assert.Contains("{Binding LayoutName}", xaml);
    }
}
