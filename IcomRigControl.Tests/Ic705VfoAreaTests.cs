using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// The IC-705 frequency area (Jim approved the drawing, 2026-12-24): the other VFO's mode (26 01),
/// the tones of the VFO in use (1B 00 / 1B 01), and the other VFO's repeater settings remembered
/// from when it was in use, because the radio can only report frequency (25) and mode (26) for
/// the unselected VFO.
[Collection("SerialIo")]
public class Ic705VfoAreaTests
{
    private const byte A4 = 0xA4;

    private static byte[] Frame(byte from, params byte[] body)
    {
        var f = new List<byte> { 0xFE, 0xFE, 0xE0, from };
        f.AddRange(body);
        f.Add(0xFD);
        return f.ToArray();
    }

    private static async Task<(FakeCivTransport, Transceiver)> Connected(RadioModel model)
    {
        var t = new FakeCivTransport();
        var tx = new Transceiver(t, model);
        await tx.ConnectAsync();
        return (t, tx);
    }

    [Fact]
    public void Builder_ReadsTheOtherVfosMode_AndBothTones()
    {
        var b = new CivFrameBuilder(A4);
        Assert.Equal(new byte[] { 0xFE, 0xFE, A4, 0xE0, 0x26, 0x01, 0xFD }, b.ReadUnselectedModeWithData());
        Assert.Equal(new byte[] { 0xFE, 0xFE, A4, 0xE0, 0x1B, 0x00, 0xFD }, b.ReadRepeaterToneFrequency());
        Assert.Equal(new byte[] { 0xFE, 0xFE, A4, 0xE0, 0x1B, 0x01, 0xFD }, b.ReadToneSquelchFrequency());
    }

    [Fact]
    public async Task OtherVfoModeReply_IsKept_AndReported()
    {
        var (t, tx) = await Connected(RadioModel.IC705);
        var seen = new List<string>();
        tx.UnselectedVfoModeChanged += (_, m) => seen.Add(m);
        t.SimulateIncoming(Frame(A4, 0x26, 0x01, 0x05, 0x00, 0x01)); // FM, data off, FIL1
        Assert.Equal("FM", tx.UnselectedVfoMode);
        t.SimulateIncoming(Frame(A4, 0x26, 0x01, 0x05, 0x00, 0x01)); // same again: no new event
        Assert.Equal(new[] { "FM" }, seen);
    }

    [Fact]
    public async Task ToneReplies_SetBothTones()
    {
        var (t, tx) = await Connected(RadioModel.IC705);
        t.SimulateIncoming(Frame(A4, 0x1B, 0x00, 0x00, 0x10, 0x35)); // 103.5 Hz
        t.SimulateIncoming(Frame(A4, 0x1B, 0x01, 0x00, 0x08, 0x85)); // 88.5 Hz
        Assert.Equal(103.5, tx.RepeaterToneHz);
        Assert.Equal(88.5, tx.ToneSquelchHz);
    }

    [Fact]
    public async Task FmSettings_CountOnlyOnceAllAreReadForThisFrequency()
    {
        var (t, tx) = await Connected(RadioModel.IC705);
        Assert.False(tx.FmSettingsCurrent);
        void ReadAll()
        {
            t.SimulateIncoming(Frame(A4, 0x0F, 0x11));                   // DUP-
            t.SimulateIncoming(Frame(A4, 0x0C, 0x00, 0x60, 0x00));       // offset 0.600 MHz
            t.SimulateIncoming(Frame(A4, 0x16, 0x42, 0x01));             // tone on
            t.SimulateIncoming(Frame(A4, 0x16, 0x43, 0x00));             // tone squelch off
            t.SimulateIncoming(Frame(A4, 0x1B, 0x00, 0x00, 0x10, 0x35));
        }
        t.SimulateIncoming(Frame(A4, 0x03, 0x00, 0x00, 0x79, 0x46, 0x01)); // 146.790 MHz
        ReadAll();
        Assert.False(tx.FmSettingsCurrent);                                 // 1B 01 not read yet
        t.SimulateIncoming(Frame(A4, 0x1B, 0x01, 0x00, 0x10, 0x35));
        Assert.True(tx.FmSettingsCurrent);
        Assert.Equal(DuplexReading.Minus, tx.Duplex);
        Assert.Equal(600_000, tx.DuplexOffsetHz);

        // The VFO in use moves (a swap, or tuning): the old values no longer count.
        t.SimulateIncoming(Frame(A4, 0x03, 0x00, 0x00, 0x00, 0x46, 0x04)); // 446.000 MHz
        Assert.False(tx.FmSettingsCurrent);
    }

    [Fact]
    public async Task SimplexReply10_TurnsDupMinusBackToSimplex()
    {
        var (t, tx) = await Connected(RadioModel.IC705);
        t.SimulateIncoming(Frame(A4, 0x0F, 0x11));
        Assert.Equal(DuplexReading.Minus, tx.Duplex);
        t.SimulateIncoming(Frame(A4, 0x0F, 0x10));
        Assert.Equal(DuplexReading.Simplex, tx.Duplex);
        Assert.False(tx.SplitOn);
    }

    [Fact]
    public async Task Swap_ForgetsTheFmSettings()
    {
        var (t, tx) = await Connected(RadioModel.IC705);
        foreach (var f in new[] { Frame(A4, 0x0F, 0x10), Frame(A4, 0x0C, 0x00, 0x00, 0x00),
                                  Frame(A4, 0x16, 0x42, 0x00), Frame(A4, 0x16, 0x43, 0x00),
                                  Frame(A4, 0x1B, 0x00, 0x00, 0x08, 0x85), Frame(A4, 0x1B, 0x01, 0x00, 0x08, 0x85) })
            t.SimulateIncoming(f);
        Assert.True(tx.FmSettingsCurrent);
        await tx.SwapVfosAsync();
        Assert.False(tx.FmSettingsCurrent);
    }

    [Fact]
    public async Task Ic705Sync_ReadsTheOtherVfosModeAndTones_TheHfRadiosDoNot()
    {
        var (t, tx) = await Connected(RadioModel.IC705);
        for (int i = 0; i < 12; i++) await tx.SyncOnceAsync();
        var w = t.WrittenFrames;
        Assert.Contains(w, f => f.SequenceEqual(new byte[] { 0xFE, 0xFE, A4, 0xE0, 0x26, 0x01, 0xFD }));
        Assert.Contains(w, f => f.SequenceEqual(new byte[] { 0xFE, 0xFE, A4, 0xE0, 0x1B, 0x00, 0xFD }));
        Assert.Contains(w, f => f.SequenceEqual(new byte[] { 0xFE, 0xFE, A4, 0xE0, 0x1B, 0x01, 0xFD }));

        var (t2, tx2) = await Connected(RadioModel.IC7300);
        for (int i = 0; i < 12; i++) await tx2.SyncOnceAsync();
        Assert.DoesNotContain(t2.WrittenFrames, f => f.Length > 5 && f[4] == 0x26 && f[5] == 0x01);
        await tx2.ReadFmSettingsAsync();
        Assert.DoesNotContain(t2.WrittenFrames, f => f.Length > 5 && f[4] == 0x1B);
    }

    private static byte[] Freq(long hz) => BcdCodec.EncodeFrequency(hz);

    private static void Tick(FakeCivTransport t, long mainHz, long otherHz)
    {
        t.SimulateIncoming(Frame(A4, new byte[] { 0x03 }.Concat(Freq(mainHz)).ToArray()));
        t.SimulateIncoming(Frame(A4, new byte[] { 0x25, 0x01 }.Concat(Freq(otherHz)).ToArray()));
    }

    [Fact]
    public async Task AbPressedOnTheRadio_MakesTheLetterUnknown_ButTheProgramsOwnSwapDoesNot()
    {
        var (t, tx) = await Connected(RadioModel.IC705);
        await tx.SelectVfoAAsync();
        Tick(t, 146_790_000, 446_000_000);
        Tick(t, 146_790_000, 446_000_000);
        Assert.Equal(SelectedVfo.A, tx.SelectedVfo);

        // The program's own A⇄B: the frequencies exchange, the letter is still A (07 B0 swaps contents).
        await tx.SwapVfosAsync();
        Tick(t, 446_000_000, 146_790_000);
        Assert.Equal(SelectedVfo.A, tx.SelectedVfo);

        // A/B pressed on the radio: the frequencies exchange with no command from the program.
        Tick(t, 146_790_000, 446_000_000);
        Assert.Equal(SelectedVfo.Unknown, tx.SelectedVfo);
    }

    [Fact]
    public void Recall_GivesBackOnlyWhatWasSeen_OnThatExactFrequency()
    {
        var r = new VfoRecall();
        var s = new VfoFmSettings(DuplexReading.Plus, 5_000_000, true, 100.0, false, 100.0);
        Assert.Null(r.Recall(446_000_000));
        r.Remember(446_000_000, s);
        Assert.Equal(s, r.Recall(446_000_000));
        Assert.Null(r.Recall(446_000_010));
        for (int i = 1; i <= VfoRecall.Capacity; i++) r.Remember(i * 1000, s);
        Assert.Null(r.Recall(446_000_000));               // the oldest is forgotten first
        Assert.Equal(VfoRecall.Capacity, r.Count);
    }

    [Fact]
    public void RepeaterLine_SaysTransmitFrequencyOffsetAndTones()
    {
        var s = new VfoFmSettings(DuplexReading.Minus, 600_000, true, 103.5, false, 103.5);
        Assert.Equal("Repeater: transmit 146.190.000 (offset −0.600 MHz) · tone 103.5 Hz · tone squelch off",
                     VfoReadout.RepeaterLine(146_790_000, s));
        Assert.Equal("DUP−", VfoReadout.DuplexChip(s.Duplex));
        Assert.Equal("TONE", VfoReadout.ToneChip(true, false));
        Assert.Equal("TSQL", VfoReadout.ToneChip(true, true));
        Assert.Equal("", VfoReadout.RepeaterLine(146_520_000,
            new VfoFmSettings(DuplexReading.Simplex, 0, false, null, false, null)));
    }

    [Fact]
    public void RememberedLine_IsMarked_AndEmptyWhenNeverSeen()
    {
        Assert.Equal("", VfoReadout.RememberedLine(null));
        var s = new VfoFmSettings(DuplexReading.Plus, 5_000_000, true, 100.0, true, 100.0);
        Assert.Equal("Remembered from when it was in use: DUP+ 5.000 MHz · tone 100.0 Hz · tone squelch 100.0 Hz",
                     VfoReadout.RememberedLine(s));
    }

    [Theory]
    [InlineData(SelectedVfo.A, false, "VFO A · RECEIVE + TRANSMIT", "VFO B · OTHER VFO")]
    [InlineData(SelectedVfo.B, true, "VFO B · RECEIVE", "VFO A · TRANSMIT (SPLIT)")]
    [InlineData(SelectedVfo.Unknown, false, "VFO IN USE · RECEIVE + TRANSMIT", "OTHER VFO")]
    [InlineData(SelectedVfo.Unknown, true, "VFO IN USE · RECEIVE", "TRANSMIT (SPLIT)")]
    public void Captions_ShowALetterOnlyWhenTheProgramChoseIt(SelectedVfo vfo, bool split, string main, string other)
    {
        var (m, o) = VfoReadout.Captions(vfo, split);
        Assert.Equal(main, m);
        Assert.Equal(other, o);
    }

    [Fact]
    public void ConsoleHead_BindsTheNewCaptionsChipsAndLines()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "IcomRigControl.slnx"))) dir = dir.Parent;
        string xaml = File.ReadAllText(Path.Combine(dir!.FullName, "IcomRigControl.UI", "Views", "ConsolePanelView.axaml"));
        foreach (var b in new[] { "MainVfoCaption", "OtherVfoCaption", "MainDuplexChip", "MainToneChip", "MainRepeaterLine",
                                  "OtherVfoBandLabel", "OtherVfoModeLabel", "OtherVfoRememberedLine", "ShowIc705VfoDetails" })
            Assert.Contains("{Binding " + b, xaml);
    }

    // Jim, 2026-12-29: "could you make the waterfall just a tad bit taller". The scope row keeps at
    // least 230 px and the knob sections scroll inside 270 px instead of pushing it down to 170.
    [Fact]
    public void ConsoleWaterfall_KeepsItsTallerShare()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "IcomRigControl.slnx"))) dir = dir.Parent;
        string xaml = File.ReadAllText(Path.Combine(dir!.FullName, "IcomRigControl.UI", "Views", "ConsolePanelView.axaml"));
        Assert.Contains("<RowDefinition Height=\"*\" MinHeight=\"230\"/>", xaml);
        Assert.Contains("<ScrollViewer x:Name=\"KnobSectionsScroll\" Grid.Row=\"4\" Margin=\"0,8,0,0\" MaxHeight=\"270\"", xaml);
        Assert.Contains("<ScrollViewer x:Name=\"MoreControlsScroll\" Grid.Row=\"5\" MaxHeight=\"240\"", xaml);
        string code = File.ReadAllText(Path.Combine(dir.FullName, "IcomRigControl.UI", "Views", "ConsolePanelView.axaml.cs"));
        Assert.Contains("ConsoleLayoutHeights.For(", code);
        // Jim, 2026-12-29: the section boxes in a row must end at the same line, not staggered.
        Assert.Matches(@"Selector=""Border.section"">\s*(<Setter[^>]*/>\s*)*<Setter Property=""VerticalAlignment"" Value=""Stretch""/>", xaml);
    }
}
