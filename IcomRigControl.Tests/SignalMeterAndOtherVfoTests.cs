using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Jim, 2026-12-24: (1) the Console SIGNAL box can show the S-meter as the bar (default) or a needle,
/// chosen in Settings > Appearance; (2) the other VFO's frequency is always shown, small, beside the
/// main readout, not only in split. The UI is checked by reading its files (the tests do not reference
/// the UI project, as in MainLayoutSettingTests).
/// </summary>
[Collection("SerialIo")]
public class SignalMeterAndOtherVfoTests
{
    private static string RepoText(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "IcomRigControl.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return File.ReadAllText(Path.Combine(new[] { dir!.FullName }.Concat(parts).ToArray()));
    }

    [Fact]
    public void Default_IsTheBar() => Assert.Equal(SignalMeterStyle.Bar, new AppSettings().SignalMeterStyle);

    [Theory]
    [InlineData("Needle", true)]
    [InlineData("needle", true)]
    [InlineData("Bar", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    [InlineData("Dial", false)]
    public void IsNeedle_OnlyForNeedle(string? style, bool expected) =>
        Assert.Equal(expected, SignalMeterStyle.IsNeedle(style));

    [Fact]
    public void Needle_SurvivesSaveAndLoad()
    {
        string dir = Path.Combine(Path.GetTempPath(), "irc-meter-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var service = new SettingsService(Path.Combine(dir, "settings.json"));
            service.Save(new AppSettings { SignalMeterStyle = SignalMeterStyle.Needle });
            Assert.Equal(SignalMeterStyle.Needle, service.Load().SignalMeterStyle);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Console_ShowsBarOrNeedle_FromTheSameReading()
    {
        string xaml = RepoText("IcomRigControl.UI", "Views", "ConsolePanelView.axaml");
        Assert.Contains("IsVisible=\"{Binding !UseNeedleMeter}\"", xaml);
        int needle = xaml.IndexOf("<views:NeedleMeterControl", StringComparison.Ordinal);
        Assert.True(needle > 0, "the SIGNAL box has no needle meter");
        string tag = xaml.Substring(needle, xaml.IndexOf("/>", needle, StringComparison.Ordinal) - needle);
        Assert.Contains("Fraction=\"{Binding SMeterFraction}\"", tag);
        Assert.Contains("IsVisible=\"{Binding UseNeedleMeter}\"", tag);

        string settingsXaml = RepoText("IcomRigControl.UI", "Views", "SettingsWindow.axaml");
        Assert.Contains("{Binding AvailableSignalMeters}", settingsXaml);
        string main = RepoText("IcomRigControl.UI", "ViewModels", "MainWindowViewModel.cs");
        Assert.Contains("Panel.UseNeedleMeter = SignalMeterStyle.IsNeedle(settings.SignalMeterStyle);", main);
    }

    [Fact]
    public void Console_AlwaysShowsTheOtherVfo_WithItsRole()
    {
        string xaml = RepoText("IcomRigControl.UI", "Views", "ConsolePanelView.axaml");
        int other = xaml.IndexOf("{Binding OtherVfoRole}", StringComparison.Ordinal);
        Assert.True(other > 0, "the Console has no other-VFO caption");
        // The other VFO's readout is outside the split-only row, so it shows with split off too.
        int splitRow = xaml.IndexOf("IsVisible=\"{Binding ShowSplitFrequency}\"", StringComparison.Ordinal);
        Assert.True(splitRow > other);
        Assert.Contains("{Binding SplitFrequencyDisplay}", xaml.Substring(other, splitRow - other));
        Assert.Contains("{Binding MainVfoRole}", xaml);
    }

    [Fact]
    public async Task Polling_ReadsTheOtherVfo_WithSplitOff()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();
        Assert.False(tx.SplitOn);
        byte[] read = new CivFrameBuilder(0x94, 0xE0).ReadUnselectedVfoFrequency();

        tx.StartPolling(TimeSpan.FromMilliseconds(30));
        try
        {
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (DateTime.UtcNow < deadline && !transport.WrittenFrames.ToArray().Any(f => f.SequenceEqual(read)))
                await Task.Delay(20);
        }
        finally { tx.StopPolling(); }

        Assert.Contains(transport.WrittenFrames.ToArray(), f => f.SequenceEqual(read));
    }
}
