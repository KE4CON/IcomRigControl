using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using Xunit;

namespace IcomRigControl.Tests;

/// The state sync (Jim, 2026-12-24): changes made on the radio must show in the program.
/// Frequency/mode/split/other VFO every tick, the knobs and switches a slice at a time,
/// and a value the program just set is never snapped back by an old reply.
[Collection("SerialIo")]
public class StateSyncTests
{
    private static byte[] Frame(byte to, byte from, params byte[] body)
    {
        var f = new List<byte> { 0xFE, 0xFE, to, from };
        f.AddRange(body);
        f.Add(0xFD);
        return f.ToArray();
    }

    private static async Task<(FakeCivTransport, Transceiver)> Connected(RadioModel model = RadioModel.IC7300)
    {
        var t = new FakeCivTransport();
        var tx = new Transceiver(t, model);
        await tx.ConnectAsync();
        return (t, tx);
    }

    [Fact]
    public void ReadSplit_IsCommand0F_WithNoData()
    {
        var b = new CivFrameBuilder(0x94);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x0F, 0xFD }, b.ReadSplit());
    }

    [Fact]
    public async Task EveryTick_ReadsFrequencyModeSplitAndOtherVfo()
    {
        var (t, tx) = await Connected();
        await tx.SyncOnceAsync();
        var w = t.WrittenFrames;
        Assert.Contains(w, f => f.SequenceEqual(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x03, 0xFD }));
        Assert.Contains(w, f => f.SequenceEqual(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x04, 0xFD }));
        Assert.Contains(w, f => f.SequenceEqual(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x0F, 0xFD }));
        Assert.Contains(w, f => f.SequenceEqual(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x25, 0x01, 0xFD }));
    }

    [Fact]
    public async Task Slices_CoverEveryKnobAndSwitch_InAFewTicks()
    {
        var (t, tx) = await Connected();
        for (int i = 0; i < 8; i++) await tx.SyncOnceAsync();
        var w = t.WrittenFrames;
        // Every panel level (14 xx) and function (16 xx) was asked for, and the attenuator.
        foreach (var sub in new byte[] { CivCommands.AfGain, CivCommands.PbtInner, CivCommands.PbtOuter,
                                         CivCommands.NotchPosition, CivCommands.RfPower })
            Assert.Contains(w, f => f.SequenceEqual(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x14, sub, 0xFD }));
        foreach (var sub in new byte[] { CivCommands.FuncNoiseBlanker, CivCommands.FuncPreamp, CivCommands.FuncAgc })
            Assert.Contains(w, f => f.SequenceEqual(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x16, sub, 0xFD }));
        Assert.Contains(w, f => f.SequenceEqual(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x11, 0xFD }));
    }

    [Fact]
    public async Task SplitReply_FromTheRadio_TurnsSplitOnAndOff()
    {
        var (t, tx) = await Connected();
        var seen = new List<bool>();
        tx.SplitChanged += (_, on) => seen.Add(on);
        t.SimulateIncoming(Frame(0xE0, 0x94, 0x0F, 0x01));
        Assert.True(tx.SplitOn);
        t.SimulateIncoming(Frame(0xE0, 0x94, 0x0F, 0x01)); // same again: no new event
        t.SimulateIncoming(Frame(0xE0, 0x94, 0x0F, 0x00));
        Assert.False(tx.SplitOn);
        Assert.Equal(new[] { true, false }, seen);
    }

    [Fact]
    public async Task Ic705_SplitRead_ReportsDuplexDirection()
    {
        var (t, tx) = await Connected(RadioModel.IC705);
        t.SimulateIncoming(Frame(0xE0, 0xA4, 0x0F, 0x12));
        Assert.Equal(DuplexReading.Plus, tx.Duplex);
        Assert.False(tx.SplitOn);
        t.SimulateIncoming(Frame(0xE0, 0xA4, 0x0F, 0x11));
        Assert.Equal(DuplexReading.Minus, tx.Duplex);
        t.SimulateIncoming(Frame(0xE0, 0xA4, 0x0F, 0x00));
        Assert.Equal(DuplexReading.Simplex, tx.Duplex);
    }

    [Fact]
    public async Task LevelReply_RightAfterTheProgramSetIt_IsIgnored_ThenTakenLater()
    {
        var (t, tx) = await Connected();
        tx.ReadbackHoldOff = TimeSpan.FromMilliseconds(300);
        await tx.SetLevelAsync(CivCommands.AfGain, 200);
        // An old reply (from before the change) crosses the set: the knob must not jump back.
        t.SimulateIncoming(Frame(0xE0, 0x94, 0x14, CivCommands.AfGain, 0x00, 0x50));
        Assert.Equal(200, tx.Levels[CivCommands.AfGain]);
        // The sync does not ask for it while held.
        await tx.SyncOnceAsync();
        await Task.Delay(400);
        // Later, a change made on the radio is taken.
        t.SimulateIncoming(Frame(0xE0, 0x94, 0x14, CivCommands.AfGain, 0x00, 0x50));
        Assert.Equal(50, tx.Levels[CivCommands.AfGain]);
    }

    [Fact]
    public async Task FrequencyReadReply_DuringHold_IsIgnored_ButRadioTransceiveIsTaken()
    {
        var (t, tx) = await Connected();
        tx.ReadbackHoldOff = TimeSpan.FromSeconds(10);
        await tx.SetFrequencyAsync(14_200_000);
        // Old 03 reply: ignored.
        t.SimulateIncoming(Frame(0xE0, 0x94, 0x03, 0x00, 0x00, 0x07, 0x14, 0x00));
        Assert.Equal(14_200_000, tx.FrequencyHz);
        // The radio's own report (00, CI-V Transceive) of a dial turn is always taken.
        t.SimulateIncoming(Frame(0x00, 0x94, 0x00, 0x00, 0x00, 0x25, 0x14, 0x00));
        Assert.Equal(14_250_000, tx.FrequencyHz);
    }

    [Fact]
    public async Task HeldItems_AreNotAskedFor()
    {
        var (t, tx) = await Connected();
        tx.ReadbackHoldOff = TimeSpan.FromSeconds(10);
        tx.SyncSliceSize = 100; // the whole list in one tick
        await tx.SetFrequencyAsync(7_074_000);
        await tx.SetLevelAsync(CivCommands.RfGain, 100);
        int before = t.WrittenFrames.Count;
        await tx.SyncOnceAsync();
        var w = t.WrittenFrames.Skip(before).ToList();
        Assert.DoesNotContain(w, f => f.SequenceEqual(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x03, 0xFD }));
        Assert.DoesNotContain(w, f => f.SequenceEqual(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x14, CivCommands.RfGain, 0xFD }));
        Assert.Contains(w, f => f.SequenceEqual(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x14, CivCommands.AfGain, 0xFD }));
    }

    [Fact]
    public async Task ModeReply_CarriesFilterNumber()
    {
        var (t, tx) = await Connected();
        int got = 0;
        tx.FilterNumberChanged += (_, n) => got = n;
        t.SimulateIncoming(Frame(0xE0, 0x94, 0x04, 0x01, 0x02)); // USB, FIL2
        Assert.Equal(2, tx.FilterNumber);
        Assert.Equal(2, got);
        t.SimulateIncoming(Frame(0x00, 0x94, 0x01, 0x03, 0x03)); // transceive: CW, FIL3
        Assert.Equal(3, tx.FilterNumber);
        Assert.Equal("CW", tx.Mode);
    }

    [Fact]
    public async Task SelectedVfo_IsKnownOnlyFromTheProgramsOwnChoice()
    {
        var (_, tx) = await Connected();
        Assert.Equal(SelectedVfo.Unknown, tx.SelectedVfo);
        await tx.SelectVfoBAsync();
        Assert.Equal(SelectedVfo.B, tx.SelectedVfo);
        await tx.SelectVfoAAsync();
        Assert.Equal(SelectedVfo.A, tx.SelectedVfo);
    }

    [Fact]
    public async Task Loop_Runs_AndStopsOnDisconnect()
    {
        var (t, tx) = await Connected();
        tx.StartStateSync(TimeSpan.FromMilliseconds(50));
        Assert.True(tx.IsStateSyncRunning);
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (DateTime.UtcNow < deadline &&
               !t.WrittenFrames.Any(f => f.SequenceEqual(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x0F, 0xFD })))
            await Task.Delay(20);
        Assert.Contains(t.WrittenFrames, f => f.SequenceEqual(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x0F, 0xFD }));
        await tx.DisconnectAsync();
        Assert.False(tx.IsStateSyncRunning);
    }

    [Fact]
    public async Task Loop_StandsAside_ForTheTuneWindowsFastPoll()
    {
        var (t, tx) = await Connected();
        using (tx.BeginTunePolling(TimeSpan.FromMilliseconds(100)))
        {
            int before = t.WrittenFrames.Count;
            tx.StartStateSync(TimeSpan.FromMilliseconds(30));
            await Task.Delay(300);
            Assert.DoesNotContain(t.WrittenFrames.Skip(before), f => f.SequenceEqual(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x0F, 0xFD }));
            tx.StopStateSync();
        }
        tx.StopPolling();
    }
}
