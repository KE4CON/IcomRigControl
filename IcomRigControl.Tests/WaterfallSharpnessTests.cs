using System;
using System.IO;
using System.Linq;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Regression guard (2026-12-20, Jim: "the waterfall doesn't look as sharp as it does in real life").
/// The waterfall bitmap is the radio's 475 scope points wide and is stretched to the window, so it
/// must be scaled nearest-neighbour; Avalonia's default smoothing blends the columns and blurs it.
/// The UI project is not referenced by the tests, so this reads the source, like HelpMenuTests.
/// </summary>
public class WaterfallSharpnessTests
{
    private static string RepoFile(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "IcomRigControl.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(new[] { dir!.FullName }.Concat(parts).ToArray());
    }

    [Fact]
    public void Main_scope_draws_its_waterfall_without_smoothing()
    {
        string src = File.ReadAllText(RepoFile("IcomRigControl.UI", "Views", "SpectrumScopeControl.cs"));
        int push = src.IndexOf("BitmapInterpolationMode = BitmapInterpolationMode.None", StringComparison.Ordinal);
        int draw = src.IndexOf("ctx.DrawImage(_bitmap", StringComparison.Ordinal);
        Assert.True(push > 0 && draw > push, "the waterfall DrawImage must sit inside a PushRenderOptions with interpolation None");
    }

    [Fact]
    public void Band_DVR_replay_waterfall_is_drawn_without_smoothing()
    {
        string xaml = File.ReadAllText(RepoFile("IcomRigControl.UI", "Views", "WaterfallControl.axaml"));
        Assert.Contains("RenderOptions.BitmapInterpolationMode=\"None\"", xaml);
    }
}
