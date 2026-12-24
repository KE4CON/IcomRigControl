using System;
using System.Linq;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using Xunit;

namespace IcomRigControl.Tests;

/// Group 6 of "control every radio feature Icom documents": the IC-705-only settings. Bytes from
/// the IC-705 CI-V Reference (v1, 2020-07-21): 16 5B / 16 5D (pp.4-5), 1A 0A and 1B 07 (p.15),
/// 22 02-05 (p.16), and the CSQL code format (p.23: one byte, two BCD digits).
public class FullCivGroup6CodecTests
{
    private static byte[] F(params byte[] body) =>
        new byte[] { 0xFE, 0xFE, 0xA4, 0xE0 }.Concat(body).Append((byte)0xFD).ToArray();

    [Fact]
    public void CsqlCode_IsOneBcdByte()
    {
        var b = new CivFrameBuilder(0xA4);
        Assert.Equal(F(0x1B, 0x07, 0x47), b.SetCsqlCode(47));
        Assert.Equal(F(0x1B, 0x07, 0x00), b.SetCsqlCode(0));
        Assert.Equal(F(0x1B, 0x07, 0x99), b.SetCsqlCode(99));
        Assert.Equal(F(0x1B, 0x07), b.ReadCsqlCode());
        Assert.Throws<ArgumentOutOfRangeException>(() => b.SetCsqlCode(100));
    }

    [Fact]
    public void Settings_AreTheReferenceFrames()
    {
        var b = new CivFrameBuilder(0xA4);
        Assert.Equal(F(0x1A, 0x0A, 0x02), b.SetIc705Setting(Ic705Setting.SharePictures, 2));
        Assert.Equal(F(0x22, 0x02, 0x01), b.SetIc705Setting(Ic705Setting.DvDataTx, 1));
        Assert.Equal(F(0x22, 0x03, 0x00), b.SetIc705Setting(Ic705Setting.DvFastData, 0));
        Assert.Equal(F(0x22, 0x04, 0x01), b.SetIc705Setting(Ic705Setting.DvGpsDataSpeed, 1));
        Assert.Equal(F(0x22, 0x05, 0x10), b.SetIc705Setting(Ic705Setting.DvTxDelay, 10)); // 10 s is BCD 10
        Assert.Equal(F(0x22, 0x05), b.ReadIc705Setting(Ic705Setting.DvTxDelay));
    }

    [Fact]
    public void FunctionFrames_ForDsqlAndToneType()
    {
        var b = new CivFrameBuilder(0xA4);
        Assert.Equal(F(0x16, 0x5B, 0x02), b.SetFunction(CivCommands.FuncDigitalSquelch, CivCommands.DigitalSquelchCsql));
        Assert.Equal(F(0x16, 0x5D, 0x09), b.SetFunction(CivCommands.FuncToneSquelchType, 0x09));
    }

    [Fact]
    public void Values_MatchTheReference()
    {
        Assert.Equal(new[] { "OFF", "ON", "ON (Repeat)" }, Ic705Settings.Values(Ic705Setting.SharePictures).Select(v => v.Label));
        var delay = Ic705Settings.Values(Ic705Setting.DvTxDelay);
        Assert.Equal(11, delay.Count);
        Assert.Equal(((byte)10, "10 s"), delay[^1]);
    }
}

[Collection("SerialIo")]
public class FullCivGroup6TransceiverTests
{
    private static byte[] Reply(params byte[] body) =>
        new byte[] { 0xFE, 0xFE, 0xE0, 0xA4 }.Concat(body).Append((byte)0xFD).ToArray();

    private static async Task WaitFor(Func<bool> done)
    {
        for (int i = 0; i < 200 && !done(); i++) await Task.Delay(20);
    }

    [Fact]
    public async Task NothingIsSent_ToThe7300Family()
    {
        foreach (var model in new[] { RadioModel.IC7300, RadioModel.IC7300MK2 })
        {
            var t = new FakeCivTransport();
            var r = new Transceiver(t, model);
            await r.ConnectAsync();
            Assert.False(r.HasIc705Extras);
            Assert.False(await r.SetCsqlCodeAsync(12));
            await r.SetIc705SettingAsync(Ic705Setting.SharePictures, 1);
            await r.ReadIc705SettingAsync(Ic705Setting.DvDataTx);
            await r.ReadCsqlCodeAsync();
            Assert.Empty(t.WrittenFrames);
        }
    }

    [Fact]
    public async Task Ic705_SendsAndRefusesOutOfRange()
    {
        var t = new FakeCivTransport();
        var r = new Transceiver(t, RadioModel.IC705);
        await r.ConnectAsync();
        Assert.False(await r.SetCsqlCodeAsync(100));
        Assert.Empty(t.WrittenFrames);
        Assert.True(await r.SetCsqlCodeAsync(5));
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x1B, 0x07, 0x05, 0xFD }, t.WrittenFrames[^1]);
        Assert.Equal(5, r.CsqlCode);
    }

    [Fact]
    public async Task Replies_UpdateState()
    {
        var t = new FakeCivTransport();
        var r = new Transceiver(t, RadioModel.IC705);
        await r.ConnectAsync();
        t.SimulateIncoming(Reply(0x1B, 0x07, 0x23));
        t.SimulateIncoming(Reply(0x1A, 0x0A, 0x02));
        t.SimulateIncoming(Reply(0x22, 0x05, 0x07));
        t.SimulateIncoming(Reply(0x22, 0x04, 0x01));
        await WaitFor(() => r.CsqlCode == 23 && r.Ic705SettingValues.Count == 3);
        Assert.Equal(23, r.CsqlCode);
        Assert.Equal(2, r.Ic705SettingValues[Ic705Setting.SharePictures]);
        Assert.Equal(7, r.Ic705SettingValues[Ic705Setting.DvTxDelay]);
        Assert.Equal(1, r.Ic705SettingValues[Ic705Setting.DvGpsDataSpeed]);
    }

    [Fact]
    public async Task DtcsCodeReply_IsNotMistakenForCsql()
    {
        // 1B 02 (DTCS) must still go to its own handler, not the CSQL code.
        var t = new FakeCivTransport();
        var r = new Transceiver(t, RadioModel.IC705);
        await r.ConnectAsync();
        t.SimulateIncoming(Reply(0x1B, 0x02, 0x00, 0x00, 0x23));
        t.SimulateIncoming(Reply(0x1B, 0x07, 0x11));
        await WaitFor(() => r.CsqlCode is not null);
        Assert.Equal(11, r.CsqlCode);
    }
}
