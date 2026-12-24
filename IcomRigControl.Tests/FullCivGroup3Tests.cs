using System;
using System.Linq;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using Xunit;

namespace IcomRigControl.Tests;

/// Group 3 of "control every radio feature Icom documents": memory channels and scan. Bytes from
/// the IC-705 CI-V reference p.3, the IC-7300MK2 reference p.4-5 and the IC-7300 full manual's
/// command table.
public class FullCivGroup3CodecTests
{
    private static byte[] F(byte addr, params byte[] body) =>
        new byte[] { 0xFE, 0xFE, addr, 0xE0 }.Concat(body).Append((byte)0xFD).ToArray();

    private readonly CivFrameBuilder _b = new(0x94);

    [Fact]
    public void MemoryCommands_HaveNoData()
    {
        Assert.Equal(F(0x94, 0x09), _b.WriteMemory());
        Assert.Equal(F(0x94, 0x0A), _b.MemoryToVfo());
        Assert.Equal(F(0x94, 0x0B), _b.ClearMemory());
    }

    [Fact]
    public void ScanEdgeChannels_AreP1AndP2() // 08 0100 = P1, 08 0101 = P2
    {
        Assert.Equal(F(0x94, 0x08, 0x01, 0x00), _b.SelectScanEdgeChannel(1));
        Assert.Equal(F(0x94, 0x08, 0x01, 0x01), _b.SelectScanEdgeChannel(2));
    }

    [Theory]
    [InlineData(12, new byte[] { 0x00, 0x12 })]
    [InlineData(0, new byte[] { 0x00, 0x00 })]
    [InlineData(100, new byte[] { 0x01, 0x00 })] // the call channel group
    public void MemoryGroup_Is08A0PlusTwoByteBcd(int group, byte[] data)
    {
        var b = new CivFrameBuilder(0xA4);
        Assert.Equal(F(0xA4, new byte[] { 0x08, 0xA0 }.Concat(data).ToArray()), b.SelectMemoryGroup(group));
    }

    [Fact]
    public void ScanFrames_MatchTheReferences()
    {
        Assert.Equal(F(0x94, 0x0E, 0x22), _b.StartScan(CivCommands.ScanMemory));
        Assert.Equal(F(0x94, 0x0E, 0xB0), _b.SetSelectChannel(0));
        Assert.Equal(F(0x94, 0x0E, 0xB1, 0x02), _b.SetSelectChannel(2));
        Assert.Equal(F(0x94, 0x0E, 0xB2, 0x00), _b.SetSelectScanGroup(0));
        Assert.Equal(F(0x94, 0x0E, 0xB2, 0x03), _b.SetSelectScanGroup(3));
        Assert.Equal(F(0x94, 0x0E, 0xD3), _b.SetScanResume(true));
        Assert.Equal(F(0x94, 0x0E, 0xD0), _b.SetScanResume(false));
    }
}

[Collection("SerialIo")]
public class FullCivGroup3TransceiverTests
{
    [Fact]
    public void ModeSelectScan_IsIc705Only()
    {
        var t = new FakeCivTransport();
        Assert.Contains(CivCommands.ScanModeSelect, new Transceiver(t, RadioModel.IC705).ScanTypes);
        Assert.DoesNotContain(CivCommands.ScanModeSelect, new Transceiver(t, RadioModel.IC7300).ScanTypes);
        Assert.DoesNotContain(CivCommands.ScanModeSelect, new Transceiver(t, RadioModel.IC7300MK2).ScanTypes);
    }

    [Fact]
    public async Task ModelOnlyCommands_SendNothingElsewhere()
    {
        var t7300 = new FakeCivTransport();
        var r7300 = new Transceiver(t7300, RadioModel.IC7300);
        await r7300.ConnectAsync();
        await r7300.StartScanTypeAsync(CivCommands.ScanModeSelect);
        await r7300.SelectMemoryGroupAsync(5);
        await r7300.SelectMemoryAsync(0);   // the 7300 family starts at channel 01
        Assert.Empty(t7300.WrittenFrames);

        var t705 = new FakeCivTransport();
        var r705 = new Transceiver(t705, RadioModel.IC705);
        await r705.ConnectAsync();
        await r705.SelectScanEdgeAsync(1);  // the 705 has no P1 / P2
        Assert.Empty(t705.WrittenFrames);
        await r705.SelectMemoryAsync(0);    // the 705 has channel 00
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x08, 0x00, 0x00, 0xFD }, t705.WrittenFrames.Last());
    }

    [Fact]
    public async Task ScanResume_RemembersWhatWasSent()
    {
        var t = new FakeCivTransport();
        var r = new Transceiver(t, RadioModel.IC7300MK2);
        await r.ConnectAsync();
        Assert.Null(r.ScanResumeOn);
        await r.SetScanResumeAsync(false);
        Assert.False(r.ScanResumeOn);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xB6, 0xE0, 0x0E, 0xD0, 0xFD }, t.WrittenFrames.Last());
    }
}
