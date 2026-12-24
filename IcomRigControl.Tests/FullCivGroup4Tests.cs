using System;
using System.Linq;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using Xunit;

namespace IcomRigControl.Tests;

/// Group 4 of "control every radio feature Icom documents": the radio's own memory keyer
/// M1-M8 (1A 02). IC-705 CI-V reference p.20, IC-7300MK2 reference p.19, IC-7300 manual p.19-10.
public class FullCivGroup4CodecTests
{
    private static byte[] F(byte addr, params byte[] body) =>
        new byte[] { 0xFE, 0xFE, addr, 0xE0 }.Concat(body).Append((byte)0xFD).ToArray();

    [Fact]
    public void Read_Is1A02PlusChannel()
    {
        Assert.Equal(F(0x94, 0x1A, 0x02, 0x03), new CivFrameBuilder(0x94).ReadKeyerMemory(3));
    }

    [Fact]
    public void Write_SendsChannelThenAscii()
    {
        // "CQ TEST" -> 43 51 20 54 45 53 54
        Assert.Equal(F(0xA4, 0x1A, 0x02, 0x01, 0x43, 0x51, 0x20, 0x54, 0x45, 0x53, 0x54),
            new CivFrameBuilder(0xA4).WriteKeyerMemory(1, "cq test"));
    }

    [Fact]
    public void Write_EmptyTextIsOneSpace_WhichClears()
    {
        Assert.Equal(F(0xB6, 0x1A, 0x02, 0x08, 0x20), new CivFrameBuilder(0xB6).WriteKeyerMemory(8, ""));
    }

    [Fact]
    public void Clean_KeepsOnlyTheReferenceCharacters_AndCapsAt70()
    {
        Assert.Equal("5NN ^BT * /?,.@", CivFrameBuilder.CleanKeyerMemoryText("5nn ^bt * /?,.@#!"));
        Assert.Equal(70, CivFrameBuilder.CleanKeyerMemoryText(new string('E', 90)).Length);
    }
}

[Collection("SerialIo")]
public class FullCivGroup4TransceiverTests
{
    [Fact]
    public async Task Reply_FillsTheChannel_AndRaisesTheEvent()
    {
        var t = new FakeCivTransport();
        var r = new Transceiver(t, RadioModel.IC7300);
        await r.ConnectAsync();
        (int, string)? got = null;
        r.KeyerMemoryChanged += (_, e) => got = e;
        // radio -> controller: 1A 02 02 "TU 73" + trailing spaces
        t.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0x94, 0x1A, 0x02, 0x02, 0x54, 0x55, 0x20, 0x37, 0x33, 0x20, 0x20, 0xFD });
        for (int i = 0; i < 100 && got is null; i++) await Task.Delay(20);
        Assert.Equal((2, "TU 73"), got);
        Assert.Equal("TU 73", r.KeyerMemories[2]);
    }

    [Fact]
    public async Task Write_StoresThenReadsBack()
    {
        var t = new FakeCivTransport();
        var r = new Transceiver(t, RadioModel.IC705);
        await r.ConnectAsync();
        int before = t.WrittenFrames.Count;
        await r.WriteKeyerMemoryAsync(4, "K");
        var sent = t.WrittenFrames.Skip(before).ToList();
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x1A, 0x02, 0x04, 0x4B, 0xFD }, sent[0]);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x1A, 0x02, 0x04, 0xFD }, sent[1]);
    }

    [Fact]
    public async Task OutOfRangeChannel_SendsNothing()
    {
        var t = new FakeCivTransport();
        var r = new Transceiver(t, RadioModel.IC7300MK2);
        await r.ConnectAsync();
        int before = t.WrittenFrames.Count;
        await r.WriteKeyerMemoryAsync(9, "X");
        await r.ReadKeyerMemoryAsync(0);
        Assert.Equal(before, t.WrittenFrames.Count);
    }
}
