using System;
using System.Linq;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using Xunit;

namespace IcomRigControl.Tests;

/// Group 2 of "control every radio feature Icom documents": the radio's own scope settings.
/// Every byte is read off the IC-705 CI-V reference (2020-07-21) p.15-16 and the IC-7300MK2
/// CI-V reference p.5 and p.25.
public class FullCivGroup2CodecTests
{
    private readonly CivFrameBuilder _b705 = new(0xA4);

    [Theory]
    // Two-byte settings: a fixed 00 (main scope), then the value.
    [InlineData(0x17, 0x01, new byte[] { 0x27, 0x17, 0x00, 0x01 })] // hold ON
    [InlineData(0x1A, 0x02, new byte[] { 0x27, 0x1A, 0x00, 0x02 })] // sweep SLOW
    [InlineData(0x1D, 0x01, new byte[] { 0x27, 0x1D, 0x00, 0x01 })] // VBW WIDE
    // One-byte settings.
    [InlineData(0x1B, 0x01, new byte[] { 0x27, 0x1B, 0x01 })]       // scope during TX ON
    [InlineData(0x1C, 0x02, new byte[] { 0x27, 0x1C, 0x02 })]       // carrier point (abs.)
    [InlineData(0x20, 0x01, new byte[] { 0x27, 0x20, 0x01 })]       // marker: carrier point
    public void SetScopeSetting_HasTheReferenceDataField(byte sub, byte value, byte[] body)
    {
        var expected = new byte[] { 0xFE, 0xFE, 0xA4, 0xE0 }.Concat(body).Append((byte)0xFD).ToArray();
        Assert.Equal(expected, _b705.SetScopeSetting(sub, value));
    }

    [Fact]
    public void ReadScopeSetting_SendsNoData() =>
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x27, 0x1A, 0xFD },
            _b705.ReadScopeSetting(CivCommands.ScopeSweepSpeedSub));

    [Fact]
    public void ScrollModes_AreTheMk2Codes() // MK2 ref p.25: 02=SCROLL-C, 03=SCROLL-F
    {
        var b = new CivFrameBuilder(0xB6);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xB6, 0xE0, 0x27, 0x14, 0x00, 0x02, 0xFD },
            b.SetScopeMode(ScopeDisplayMode.ScrollCenter));
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xB6, 0xE0, 0x27, 0x14, 0x00, 0x03, 0xFD },
            b.SetScopeMode(ScopeDisplayMode.ScrollFixed));
    }
}

[Collection("SerialIo")]
public class FullCivGroup2TransceiverTests
{
    private static async Task WaitFor(Func<bool> condition)
    {
        for (int i = 0; i < 200 && !condition(); i++) await Task.Delay(10);
    }

    [Fact]
    public void EachRadioOffersOnlyTheSettingsItsReferenceLists()
    {
        var t = new FakeCivTransport();
        var s7300 = new Transceiver(t, RadioModel.IC7300).ScopeSettingSubs;
        var s705 = new Transceiver(t, RadioModel.IC705).ScopeSettingSubs;
        var mk2 = new Transceiver(t, RadioModel.IC7300MK2).ScopeSettingSubs;

        Assert.DoesNotContain(CivCommands.ScopeDuringTxSub, s7300);   // not confirmed for the 7300
        Assert.DoesNotContain(CivCommands.ScopeMarkerPositionSub, s7300);
        Assert.Contains(CivCommands.ScopeDuringTxSub, s705);
        Assert.DoesNotContain(CivCommands.ScopeMarkerPositionSub, s705); // MK2 only
        Assert.Contains(CivCommands.ScopeMarkerPositionSub, mk2);
        foreach (var subs in new[] { s7300, s705, mk2 })
            foreach (var sub in new[] { CivCommands.ScopeHoldSub, CivCommands.ScopeSweepSpeedSub,
                                        CivCommands.ScopeCenterTypeSub, CivCommands.ScopeVbwSub })
                Assert.Contains(sub, subs);
    }

    [Fact]
    public async Task MissingSettings_SendNothing()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC705);
        await tx.ConnectAsync();
        await tx.SetScopeSettingAsync(CivCommands.ScopeMarkerPositionSub, 0x01);
        Assert.Empty(transport.WrittenFrames);
    }

    [Fact]
    public async Task ScrollMode_FallsBackOffTheMk2()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC705);
        await tx.ConnectAsync();
        await tx.SetScopeModeAsync(ScopeDisplayMode.ScrollFixed);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x27, 0x14, 0x00, 0x01, 0xFD }, transport.WrittenFrames.Last());
        Assert.Equal(ScopeDisplayMode.Fixed, tx.ScopeMode);
    }

    [Fact]
    public async Task SetAndReplies_UpdateState()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300MK2);
        await tx.ConnectAsync();
        int events = 0;
        tx.ScopeSettingChanged += (_, _) => events++;

        await tx.SetScopeSettingAsync(CivCommands.ScopeVbwSub, 0x01);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xB6, 0xE0, 0x27, 0x1D, 0x00, 0x01, 0xFD }, transport.WrittenFrames.Last());
        Assert.Equal((byte)0x01, tx.ScopeSettings[CivCommands.ScopeVbwSub]);

        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0xB6, 0x27, 0x1A, 0x00, 0x02, 0xFD });
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0xB6, 0x27, 0x1C, 0x01, 0xFD });
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0xB6, 0x27, 0x20, 0x01, 0xFD });
        await WaitFor(() => tx.ScopeSettings.ContainsKey(CivCommands.ScopeMarkerPositionSub));

        Assert.Equal((byte)0x02, tx.ScopeSettings[CivCommands.ScopeSweepSpeedSub]);
        Assert.Equal((byte)0x01, tx.ScopeSettings[CivCommands.ScopeCenterTypeSub]);
        Assert.Equal((byte)0x01, tx.ScopeSettings[CivCommands.ScopeMarkerPositionSub]);
        Assert.Equal(4, events);
    }
}
