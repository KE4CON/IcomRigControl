using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// The Console layout's knobs and switches in sections (Jim, 2026-12-24: each control beside the picture
/// or meter that shows what it does). ControlSections says where each control goes; ControlReadouts gives
/// the knobs readouts in words. The UI is not referenced by the tests, so its source is read.
/// </summary>
public class ControlSectionsTests
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "IcomRigControl.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return dir!.FullName;
    }

    private static string Read(params string[] parts) => File.ReadAllText(Path.Combine(new[] { Root() }.Concat(parts).ToArray()));

    [Theory]
    [InlineData("PBT 1", ControlSections.Filter)]
    [InlineData("PBT 2", ControlSections.Filter)]
    [InlineData("Filter", ControlSections.Filter)]
    [InlineData("Notch pos", ControlSections.Filter)]
    [InlineData("AF / volume", ControlSections.Receiver)]
    [InlineData("Squelch", ControlSections.Receiver)]
    [InlineData("Preamp", ControlSections.Receiver)]
    [InlineData("NB level", ControlSections.Noise)]
    [InlineData("RF power", ControlSections.Transmit)]
    [InlineData("Mic gain", ControlSections.Transmit)]
    [InlineData("CW speed", ControlSections.Cw)]
    [InlineData("BK-IN delay", ControlSections.Cw)]
    [InlineData("TSQL", ControlSections.Fm)]
    [InlineData("Dial lock", ControlSections.Radio)]
    public void EachControl_IsInTheSectionOfWhatItDoes(string label, string section) =>
        Assert.Equal(section, ControlSections.For(label));

    [Fact]
    public void AControlWithNoSectionYet_GoesToRadio_SoItIsNeverLost() =>
        Assert.Equal(ControlSections.Radio, ControlSections.For("Some new control"));

    [Fact]
    public void EveryLabelInTheTable_IsAControlThePanelReallyHas()
    {
        // Labels as the panel names them: Level(…, "label", …), Toggle("label", …), Mk2Toggle("label", …),
        // new ToggleControlViewModel("label", …), new SteppedControlViewModel("name", …), Setting("name", …).
        string code = string.Join("\n", Directory.GetFiles(Path.Combine(Root(), "IcomRigControl.UI", "ViewModels"), "RadioPanelViewModel*.cs")
            .Select(File.ReadAllText));
        var found = Regex.Matches(code,
                @"(?:Level\([A-Za-z]+Levels,\s*CivCommands\.\w+,\s*|Toggle\(|ToggleControlViewModel\(|SteppedControlViewModel\(|LevelControlViewModel\(_transceiver,\s*CivCommands\.\w+,\s*)""([^""]+)""")
            .Select(m => m.Groups[1].Value).ToHashSet();
        foreach (var label in ControlSections.ListedLabels)
            Assert.True(found.Contains(label), $"ControlSections lists \"{label}\" but the radio panel has no control by that name");
    }

    [Theory]
    [InlineData("CW", true)]
    [InlineData("CW-R", true)]
    [InlineData("USB", false)]
    public void CwSection_ShowsInCwModesOnly(string mode, bool shown) => Assert.Equal(shown, ControlSections.ShowsCw(mode));

    [Theory]
    [InlineData("FM", true)]
    [InlineData("DV", true)]
    [InlineData("LSB", false)]
    public void FmSection_ShowsInFmAndDvOnly(string mode, bool shown) => Assert.Equal(shown, ControlSections.ShowsFm(mode));

    [Theory]
    [InlineData(0, "center")]
    [InlineData(-12, "left 12")]
    [InlineData(30, "right 30")]
    [InlineData(0.4, "center")]
    public void CenteredKnobs_SayWhereTheyAre_NotABareNumber(double value, string text) =>
        Assert.Equal(text, ControlReadouts.CenteredPosition(value));

    [Theory]
    [InlineData(50, 100, "≈ 50 W")]
    [InlineData(100, 10, "≈ 10 W")]
    [InlineData(25, 10, "≈ 2.5 W")]
    public void RfPower_ReadsInWattsForTheRadio(double percent, int rated, string text) =>
        Assert.Equal(text, ControlReadouts.PowerWatts(percent, rated));

    [Fact]
    public void BreakInDelay_ReadsInSecondsAtTheKeySpeed()
    {
        // One dot = 1.2 / wpm s: 7.5 dots at 20 wpm = 0.45 s.
        Assert.Equal("≈ 0.45 s at 20 wpm", ControlReadouts.BreakInSeconds(7.5, 20));
        Assert.Equal("", ControlReadouts.BreakInSeconds(7.5, 0));
    }

    [Theory]
    [InlineData("USB", 1800, 0.5)]
    [InlineData("CW", 50, 0.04)]      // narrowest still visible
    [InlineData("AM", 6000, 0.6)]
    [InlineData("USB-D", 3600, 0.95)]
    public void FilterPicture_WidthFollowsTheRealFilterWidth(string mode, int hz, double fraction) =>
        Assert.Equal(fraction, ControlReadouts.PassbandFraction(mode, hz)!.Value, 3);

    [Theory]
    [InlineData("FM", 2400)]
    [InlineData("USB", null)]
    public void FilterPicture_KeepsItsNominalShape_WhenThereIsNoWidth(string mode, int? hz) =>
        Assert.Null(ControlReadouts.PassbandFraction(mode, hz));

    [Fact]
    public void ConsoleView_HasEverySection_AndTheFilterPictureSitsWithThePbtKnobs()
    {
        string xaml = Read("IcomRigControl.UI", "Views", "ConsolePanelView.axaml");
        foreach (var s in new[] { "ReceiverSection", "FilterSection", "NoiseSection", "TransmitSection", "CwSection", "FmSection", "RadioSection" })
            Assert.Contains($"{{Binding {s}.IsShown}}", xaml);

        // Jim's complaint: the filter picture was under "More controls", which hides the knobs. It must be in
        // the knobs-and-switches area (Row 4), in the same section as the PBT knobs, and only once.
        int row4 = xaml.IndexOf("Row 4: knobs and switches", StringComparison.Ordinal);
        int row5 = xaml.IndexOf("Row 5: more controls", StringComparison.Ordinal);
        int picture = xaml.IndexOf("<views:PassbandControl", StringComparison.Ordinal);
        Assert.True(row4 > 0 && row4 < picture && picture < row5, "the filter picture belongs in the knobs-and-switches sections");
        Assert.Equal(picture, xaml.LastIndexOf("<views:PassbandControl", StringComparison.Ordinal));
        int filterSection = xaml.IndexOf("{Binding FilterSection.IsShown}", StringComparison.Ordinal);
        int nextSection = xaml.IndexOf("{Binding NoiseSection.IsShown}", StringComparison.Ordinal);
        Assert.True(filterSection < picture && picture < nextSection);
        Assert.Contains("CenterPbtCommand", xaml);
    }
}
