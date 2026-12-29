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
        Assert.Contains("Fraction=\"{Binding NeedleFraction}\"", tag);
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
        int other = xaml.IndexOf("{Binding OtherVfoCaption}", StringComparison.Ordinal);
        Assert.True(other > 0, "the Console has no other-VFO caption");
        // The other VFO's readout is outside the split-only row, so it shows with split off too.
        int splitRow = xaml.IndexOf("IsVisible=\"{Binding ShowSplitFrequency}\"", StringComparison.Ordinal);
        Assert.True(splitRow > other);
        Assert.Contains("{Binding SplitFrequencyDisplay}", xaml.Substring(other, splitRow - other));
        Assert.Contains("{Binding MainVfoCaption}", xaml);
        // On the HF radios the captions are the plain roles (the IC-705 adds the A / B letter when known).
        string vm = RepoText("IcomRigControl.UI", "ViewModels", "RadioPanelViewModel.Ic705Vfo.cs");
        Assert.Contains("partial void OnMainVfoRoleChanged(string value) { if (!IsIc705) MainVfoCaption = value; }", vm);
        Assert.Contains("partial void OnOtherVfoRoleChanged(string value) { if (!IsIc705) OtherVfoCaption = value; }", vm);
    }

    [Fact]
    public async Task StateSync_ReadsTheOtherVfo_WithSplitOff()
    {
        // The small readout uses the state-sync loop's read-back (PR #216), not a second poll of its own.
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();
        Assert.False(tx.SplitOn);
        byte[] read = new CivFrameBuilder(0x94, 0xE0).ReadUnselectedVfoFrequency();

        await tx.SyncOnceAsync();

        Assert.Contains(transport.WrittenFrames.ToArray(), f => f.SequenceEqual(read));
    }
}

/// <summary>
/// Jim, 2026-12-24: the needle meter showed only the S scale whichever of PO / SWR / ALC / Vd / Id was
/// picked. Each meter now has its own scale marks, at the same positions as its bar.
/// </summary>
public class NeedleMeterScaleTests
{
    [Theory]
    [InlineData(IcomRigControl.RigModel.RadioModel.IC705, "10")]
    [InlineData(IcomRigControl.RigModel.RadioModel.IC7300, "100")]
    public void PowerScale_EndsAtTheRadiosRatedPower(IcomRigControl.RigModel.RadioModel model, string last)
    {
        var ticks = IcomRigControl.RigModel.MeterBars.Ticks(IcomRigControl.RigModel.TxMeter.Power, model);
        Assert.Equal("0", ticks[0].Label);
        Assert.Equal(last, ticks[^1].Label);
        Assert.Equal(1.0, ticks[^1].At, 6);
    }

    [Fact]
    public void CurrentScale_FollowsTheModel()
    {
        Assert.Equal("4", IcomRigControl.RigModel.MeterBars.Ticks(IcomRigControl.RigModel.TxMeter.Current, IcomRigControl.RigModel.RadioModel.IC705)[^1].Label);
        Assert.Equal("25", IcomRigControl.RigModel.MeterBars.Ticks(IcomRigControl.RigModel.TxMeter.Current, IcomRigControl.RigModel.RadioModel.IC7300)[^1].Label);
    }

    [Fact]
    public void SwrScale_SitsWhereTheBarPutsEachRatio_AndIsRedFrom3()
    {
        var ticks = IcomRigControl.RigModel.MeterBars.Ticks(IcomRigControl.RigModel.TxMeter.Swr, IcomRigControl.RigModel.RadioModel.IC7300);
        Assert.Equal(IcomRigControl.RigModel.MeterBars.Swr(2), ticks.Single(t => t.Label == "2").At, 6);
        Assert.False(ticks.Single(t => t.Label == "2").Hot);
        Assert.True(ticks.Single(t => t.Label == "3").Hot);
    }

    [Fact]
    public void EveryMeter_HasMarksInOrder_ANameAndAPlainDescription()
    {
        foreach (IcomRigControl.RigModel.TxMeter m in Enum.GetValues(typeof(IcomRigControl.RigModel.TxMeter)))
        {
            var ticks = IcomRigControl.RigModel.MeterBars.Ticks(m, IcomRigControl.RigModel.RadioModel.IC7300);
            Assert.True(ticks.Count >= 3, $"{m} has too few marks");
            for (int i = 1; i < ticks.Count; i++) Assert.True(ticks[i].At > ticks[i - 1].At, $"{m} marks out of order");
            Assert.False(string.IsNullOrWhiteSpace(IcomRigControl.RigModel.MeterBars.ScaleName(m)));
            Assert.False(string.IsNullOrWhiteSpace(IcomRigControl.RigModel.MeterBars.Description(m)));
        }
        Assert.Contains("final amplifier", IcomRigControl.RigModel.MeterBars.Description(IcomRigControl.RigModel.TxMeter.SupplyVoltage));
        Assert.Contains("final amplifier", IcomRigControl.RigModel.MeterBars.Description(IcomRigControl.RigModel.TxMeter.Current));
    }

    [Fact]
    public void SScale_MatchesTheBar()
    {
        var s = IcomRigControl.RigModel.MeterBars.SScaleTicks;
        Assert.Equal(0.6, s.Single(t => t.Label == "9").At, 6);
        Assert.Equal(1.0, s.Single(t => t.Label == "+60").At, 6);
        Assert.All(s.Where(t => t.Label.StartsWith("+")), t => Assert.True(t.Hot));
    }

    [Fact]
    public void Console_NeedleReadsTheSelectedMeterWhileTransmitting()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "IcomRigControl.slnx"))) dir = dir.Parent;
        string xaml = File.ReadAllText(Path.Combine(dir!.FullName, "IcomRigControl.UI", "Views", "ConsolePanelView.axaml"));
        int needle = xaml.IndexOf("<views:NeedleMeterControl", StringComparison.Ordinal);
        string tag = xaml.Substring(needle, xaml.IndexOf("/>", needle, StringComparison.Ordinal) - needle);
        Assert.Contains("Fraction=\"{Binding NeedleFraction}\"", tag);
        Assert.Contains("LowerTicks=\"{Binding TxMeterTicks}\"", tag);
        Assert.Contains("LowerActive=\"{Binding PttActive}\"", tag);
        Assert.Contains("{Binding TxMeterDescription}", xaml);
        string vm = File.ReadAllText(Path.Combine(dir.FullName, "IcomRigControl.UI", "ViewModels", "RadioPanelViewModel.Console.cs"));
        Assert.Contains("NeedleFraction => PttActive ? TxMeterFraction : SMeterFraction", vm);
    }

    // Regression (Jim, 2026-12-24): the picked inner scale was drawn faded and small, so clicking
    // PO / SWR / ALC / Vd / Id looked as if it did nothing. The inner scale is never dimmed, is drawn in the
    // picked (accent) color, and a caption says in words which scale the needle reads.
    [Fact]
    public void PickedScale_IsNeverDimmed_AndTheCaptionSaysWhichScaleIsRead()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "IcomRigControl.slnx"))) dir = dir.Parent;
        string control = File.ReadAllText(Path.Combine(dir!.FullName, "IcomRigControl.UI", "Views", "NeedleMeterControl.cs"));
        Assert.Contains("LowerTicks, LowerName, outside: false, faded: false,", control);
        Assert.DoesNotContain("faded: !LowerActive", control);
        Assert.Contains("PickedBrush ?? ScaleBrush", control);

        string xaml = File.ReadAllText(Path.Combine(dir.FullName, "IcomRigControl.UI", "Views", "ConsolePanelView.axaml"));
        Assert.Contains("<Setter Property=\"PickedBrush\" Value=\"{DynamicResource ThemeAccentText}\"/>", xaml);
        Assert.Contains("{Binding NeedleCaption}", xaml);

        string vm = File.ReadAllText(Path.Combine(dir.FullName, "IcomRigControl.UI", "ViewModels", "RadioPanelViewModel.Console.cs"));
        Assert.Contains("NeedleCaption => NeedleCaptionFor(PttActive, TxMeterName)", vm);
        Assert.Contains("OnTxMeterNameChanged(string value) => OnPropertyChanged(nameof(NeedleCaption))", vm);
        Assert.Contains("The needle is reading S now. Inner scale: {innerName}, read while you transmit.", vm);
        Assert.Contains("The needle is reading the inner scale ({innerName}) while you transmit.", vm);
    }
}
