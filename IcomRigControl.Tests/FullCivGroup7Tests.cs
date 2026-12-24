using System;
using System.Linq;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// Group 7 of "control every radio feature Icom documents": voice announce (13 00/01/02, all three
/// radios: IC-705 CI-V Reference p.3, MK2 reference table, IC-7300 full manual p.19-3), the radio's
/// own internet-time fetch (1A 07 / 1A 08, IC-705 ref p.15 and MK2 ref) and the MK2's CI-V Output
/// for ANT (1C 04), plus the front and microphone key settings typed from MK2 ref p.21-22 and
/// IC-705 ref p.20.
public class FullCivGroup7CodecTests
{
    private static byte[] F(byte addr, params byte[] body) =>
        new byte[] { 0xFE, 0xFE, addr, 0xE0 }.Concat(body).Append((byte)0xFD).ToArray();

    [Fact]
    public void Announce_AreTheReferenceFrames()
    {
        var b = new CivFrameBuilder(0x94);
        Assert.Equal(F(0x94, 0x13, 0x00), b.Announce(CivCommands.AnnounceAll));
        Assert.Equal(F(0x94, 0x13, 0x01), b.Announce(CivCommands.AnnounceFreqS));
        Assert.Equal(F(0x94, 0x13, 0x02), b.Announce(CivCommands.AnnounceMode));
        Assert.Throws<ArgumentOutOfRangeException>(() => b.Announce(0x03));
    }

    [Fact]
    public void Ntp_And_CivOutputForAnt_Frames()
    {
        var b = new CivFrameBuilder(0xB6);
        Assert.Equal(F(0xB6, 0x1A, 0x07, 0x01), b.SetNtpAccess(true));
        Assert.Equal(F(0xB6, 0x1A, 0x07, 0x00), b.SetNtpAccess(false));
        Assert.Equal(F(0xB6, 0x1A, 0x08), b.ReadNtpResult());
        Assert.Equal(F(0xB6, 0x1C, 0x04, 0x01), b.SetCivOutputForAnt(true));
        Assert.Equal(F(0xB6, 0x1C, 0x04), b.ReadCivOutputForAnt());
    }

    [Fact]
    public void KeyCustomizeItems_AreTypedFromTheReference()
    {
        var mk2 = RadioMenuCatalog.Load(RadioModel.IC7300MK2).Items.ToDictionary(i => i.Item);
        Assert.Equal("enum", mk2["0061"].Type);
        Assert.Equal("TUNER", mk2["0061"].Options![19]);
        Assert.Equal("M-CH UP", mk2["0059"].Options![0]);
        Assert.Equal("PRESET", mk2["0057"].Options![3]);
        Assert.Equal("DECODE screen (hold: Select screen)", mk2["0264"].Options![2]);
        // Codes of 10 or more go out as BCD (code 19 TUNER ⇒ 0x19).
        Assert.Equal(new byte[] { 0x19 }, RadioMenuCatalog.Encode(mk2["0061"], 19));

        var i705 = RadioMenuCatalog.Load(RadioModel.IC705).Items.ToDictionary(i => i.Item);
        foreach (var code in new[] { "0074", "0075", "0076", "0077" })
        {
            Assert.Equal("enum", i705[code].Type);
            Assert.False(i705[code].Deferred);
        }
        Assert.Equal("A/B", i705["0074"].Options![29]);
        Assert.Equal("RX>CS", i705["0074"].Options![25]);
    }
}

[Collection("SerialIo")]
public class FullCivGroup7TransceiverTests
{
    private static byte[] Reply(byte addr, params byte[] body) =>
        new byte[] { 0xFE, 0xFE, 0xE0, addr }.Concat(body).Append((byte)0xFD).ToArray();

    private static async Task WaitFor(Func<bool> done)
    {
        for (int i = 0; i < 200 && !done(); i++) await Task.Delay(20);
    }

    [Fact]
    public async Task Announce_IsSentOnEveryRadio()
    {
        foreach (var (model, addr) in new[] { (RadioModel.IC7300, (byte)0x94), (RadioModel.IC7300MK2, (byte)0xB6), (RadioModel.IC705, (byte)0xA4) })
        {
            var t = new FakeCivTransport();
            var r = new Transceiver(t, model);
            await r.ConnectAsync();
            await r.AnnounceAsync(CivCommands.AnnounceFreqS);
            Assert.Equal(new byte[] { 0xFE, 0xFE, addr, 0xE0, 0x13, 0x01, 0xFD }, t.WrittenFrames[^1]);
        }
    }

    [Fact]
    public async Task OriginalIc7300_SendsNoNtpAndNoCivOutput()
    {
        var t = new FakeCivTransport();
        var r = new Transceiver(t, RadioModel.IC7300);
        await r.ConnectAsync();
        Assert.False(r.HasRadioNtp);
        Assert.False(r.HasCivOutputForAnt);
        Assert.False(await r.SetRadioNtpAccessAsync(true));
        await r.ReadRadioNtpResultAsync();
        await r.SetCivOutputForAntAsync(true);
        await r.ReadCivOutputForAntAsync();
        Assert.Empty(t.WrittenFrames);
    }

    [Fact]
    public async Task Ic705_HasNtp_ButNoCivOutputForAnt()
    {
        var t = new FakeCivTransport();
        var r = new Transceiver(t, RadioModel.IC705);
        await r.ConnectAsync();
        Assert.True(r.HasRadioNtp);
        Assert.False(r.HasCivOutputForAnt);
        Assert.True(await r.SetRadioNtpAccessAsync(true));
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x1A, 0x07, 0x01, 0xFD }, t.WrittenFrames[^1]);
    }

    [Fact]
    public async Task Mk2_Replies_UpdateState()
    {
        var t = new FakeCivTransport();
        var r = new Transceiver(t, RadioModel.IC7300MK2);
        await r.ConnectAsync();
        RadioNtpResult? seen = null;
        bool? civOut = null;
        r.RadioNtpResultChanged += (_, v) => seen = v;
        r.CivOutputForAntChanged += (_, v) => civOut = v;

        t.SimulateIncoming(Reply(0xB6, 0x1A, 0x08, 0x02));
        t.SimulateIncoming(Reply(0xB6, 0x1C, 0x04, 0x01));
        await WaitFor(() => seen != null && civOut != null);
        Assert.Equal(RadioNtpResult.Failed, seen);
        Assert.Equal(RadioNtpResult.Failed, r.LastRadioNtpResult);
        Assert.True(civOut);
        Assert.True(r.CivOutputForAntOn);

        t.SimulateIncoming(Reply(0xB6, 0x1A, 0x08, 0x01));
        await WaitFor(() => seen == RadioNtpResult.Succeeded);
        Assert.Equal(RadioNtpResult.Succeeded, r.LastRadioNtpResult);
    }

    [Fact]
    public async Task Mk2_SetCivOutputForAnt_SendsAndUpdates()
    {
        var t = new FakeCivTransport();
        var r = new Transceiver(t, RadioModel.IC7300MK2);
        await r.ConnectAsync();
        await r.SetCivOutputForAntAsync(false);
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xB6, 0xE0, 0x1C, 0x04, 0x00, 0xFD }, t.WrittenFrames[^1]);
        Assert.False(r.CivOutputForAntOn);
    }
}
