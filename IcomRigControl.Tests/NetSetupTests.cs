using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// Part 4 of net logging: saved nets that tune the radio (tune only, never key).
public class NetSetupTests
{
    private static NetSetup Repeater() => new("Tuesday ARES", 146_940_000, "FM", NetControlCall: "KE4CON",
        Duplex: DuplexMode.Minus, OffsetHz: 600_000, ToneMode: NetToneMode.ToneSquelch, ToneHz: 100.0,
        Schedule: "Tuesdays 2000");

    private static NetSetup HfNet() => new("Sunday HF net", 3_940_000, "LSB", FilterNumber: 2, NetControlCall: "KE4CON");

    /// The command (and sub-command where there is one) of each frame sent, e.g. "0F 11".
    private static List<string> Commands(FakeCivTransport t) => t.WrittenFrames
        .Select(f => BitConverter.ToString(f, 4, Math.Min(2, f.Length - 5)).Replace("-", " "))
        .ToList();

    private static bool Keys(FakeCivTransport t) => t.WrittenFrames.Any(f => f.Length > 6 && f[4] == 0x1C && f[5] == 0x00);

    [Fact]
    public async Task Tune_Ic705Repeater_SetsFrequencyModeDuplexOffsetAndToneSquelch_AndNeverKeys()
    {
        var t = new FakeCivTransport();
        var tx = new Transceiver(t, RadioModel.IC705);
        await tx.ConnectAsync();
        var (ok, msg) = await NetTuner.TuneAsync(tx, Repeater());

        Assert.True(ok, msg);
        Assert.Contains("Nothing was transmitted", msg);
        var cmds = Commands(t);
        Assert.Contains(t.WrittenFrames, f => f[4] == CivCommands.SetFrequency);
        Assert.Contains("0F 11", cmds);                                   // DUP−
        Assert.Contains(t.WrittenFrames, f => f.SequenceEqual(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x0D, 0x00, 0x60, 0x00, 0xFD }));
        Assert.Contains("1B 01", cmds);                                   // TSQL tone frequency
        Assert.DoesNotContain("1B 00", cmds);
        Assert.Contains(t.WrittenFrames, f => f.SequenceEqual(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x16, 0x42, 0x00, 0xFD }));
        Assert.Contains(t.WrittenFrames, f => f.SequenceEqual(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x16, 0x43, 0x01, 0xFD }));
        Assert.False(Keys(t));
        // Frequency first, so the duplex and tone land on the net's channel.
        Assert.Equal(CivCommands.SetFrequency, t.WrittenFrames[0][4]);
    }

    [Fact]
    public async Task Tune_EncodeTone_SendsRepeaterToneAndTurnsTsqlOff()
    {
        var t = new FakeCivTransport();
        var tx = new Transceiver(t, RadioModel.IC705);
        await tx.ConnectAsync();
        await NetTuner.TuneAsync(tx, Repeater() with { ToneMode = NetToneMode.Tone, Duplex = DuplexMode.Plus, ToneHz = 88.5 });
        var cmds = Commands(t);
        Assert.Contains("0F 12", cmds);
        Assert.Contains("1B 00", cmds);
        Assert.Contains(t.WrittenFrames, f => f.SequenceEqual(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x16, 0x42, 0x01, 0xFD }));
        Assert.Contains(t.WrittenFrames, f => f.SequenceEqual(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x16, 0x43, 0x00, 0xFD }));
    }

    [Fact]
    public async Task Tune_Ic705SimplexFm_ClearsLeftoverDuplexAndTones()
    {
        var t = new FakeCivTransport();
        var tx = new Transceiver(t, RadioModel.IC705);
        await tx.ConnectAsync();
        await NetTuner.TuneAsync(tx, new NetSetup("Simplex net", 146_520_000, "FM"));
        var cmds = Commands(t);
        Assert.Contains("0F 10", cmds);           // simplex, so an earlier DUP− can't move the transmit frequency
        Assert.DoesNotContain(cmds, c => c.StartsWith("0D"));
        Assert.Contains(t.WrittenFrames, f => f.SequenceEqual(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x16, 0x42, 0x00, 0xFD }));
        Assert.Contains(t.WrittenFrames, f => f.SequenceEqual(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x16, 0x43, 0x00, 0xFD }));
    }

    [Theory]
    [InlineData(RadioModel.IC7300)]
    [InlineData(RadioModel.IC7300MK2)]
    public async Task Tune_7300Family_SendsNoDuplexOrTone_AndSaysSo(RadioModel model)
    {
        var t = new FakeCivTransport();
        var tx = new Transceiver(t, model);
        await tx.ConnectAsync();
        var (ok, msg) = await NetTuner.TuneAsync(tx, Repeater() with { FrequencyHz = 29_620_000 });
        Assert.True(ok);
        Assert.Contains("no repeater settings", msg);
        var cmds = Commands(t);
        Assert.DoesNotContain(cmds, c => c.StartsWith("0F") || c.StartsWith("0D") || c.StartsWith("1B") || c == "16 42" || c == "16 43");
        Assert.False(Keys(t));
    }

    [Fact]
    public async Task Tune_HfNet_SetsFilter_AndSendsNoRepeaterCommands()
    {
        var t = new FakeCivTransport();
        var tx = new Transceiver(t, RadioModel.IC705);
        await tx.ConnectAsync();
        var (ok, _) = await NetTuner.TuneAsync(tx, HfNet());
        Assert.True(ok);
        var cmds = Commands(t);
        Assert.DoesNotContain(cmds, c => c.StartsWith("0F") || c.StartsWith("0D") || c.StartsWith("1B"));
        Assert.Contains(t.WrittenFrames, f => f[4] == CivCommands.SetMode && f.Length > 7 && f[6] == 0x02); // FIL2
    }

    [Fact]
    public async Task Tune_FmModeOffOnRepeaterSetup_WarnsInsteadOfSending()
    {
        var t = new FakeCivTransport();
        var tx = new Transceiver(t, RadioModel.IC705);
        await tx.ConnectAsync();
        var (ok, msg) = await NetTuner.TuneAsync(tx, Repeater() with { Mode = "USB" });
        Assert.True(ok);
        Assert.Contains("isn't FM", msg);
        Assert.DoesNotContain(Commands(t), c => c.StartsWith("0F") || c.StartsWith("1B"));
    }

    [Fact]
    public async Task Tune_RefusesPlainly_WhenTheRadioIsNotConnected()
    {
        var tx = new Transceiver(new FakeCivTransport(), RadioModel.IC705);
        var (ok, msg) = await NetTuner.TuneAsync(tx, Repeater());
        Assert.False(ok);
        Assert.Contains("isn't connected", msg);
    }

    [Fact]
    public void Validate_CatchesErrors_AndOnlyWarnsAboutRepeaterSettingsOnThe7300()
    {
        var (errs, warns) = NetSetups.Validate(Repeater(), RadioModel.IC705);
        Assert.Empty(errs);
        Assert.Empty(warns);

        (errs, _) = NetSetups.Validate(Repeater() with { Name = " " }, RadioModel.IC705);
        Assert.Contains(errs, e => e.Contains("name"));
        (errs, _) = NetSetups.Validate(Repeater() with { ToneHz = 101.0 }, RadioModel.IC705);
        Assert.Contains(errs, e => e.Contains("CTCSS"));
        (errs, _) = NetSetups.Validate(Repeater() with { OffsetHz = 10_000_000 }, RadioModel.IC705);
        Assert.Contains(errs, e => e.Contains("offset"));
        (errs, _) = NetSetups.Validate(HfNet() with { Mode = "DV" }, RadioModel.IC7300);
        Assert.Contains(errs, e => e.Contains("no mode"));
        (errs, _) = NetSetups.Validate(Repeater(), RadioModel.IC7300); // 146.94 MHz: the 7300 has no 2 m
        Assert.Contains(errs, e => e.Contains("outside"));

        (errs, warns) = NetSetups.Validate(Repeater() with { FrequencyHz = 29_620_000 }, RadioModel.IC7300MK2);
        Assert.Empty(errs);
        Assert.Contains(warns, w => w.Contains("no repeater settings"));
        (_, warns) = NetSetups.Validate(Repeater() with { Mode = "USB" }, RadioModel.IC705);
        Assert.Contains(warns, w => w.Contains("only sent in FM"));
    }

    [Fact]
    public void Describe_And_OffFrequency()
    {
        Assert.Equal("146.940.000 MHz · FM · DUP− 0.6 MHz · TSQL 100.0 Hz · Tuesdays 2000", NetSetups.Describe(Repeater()));
        Assert.Equal("3.940.000 MHz · LSB · FIL2", NetSetups.Describe(HfNet()));
        Assert.False(NetSetups.IsOffFrequency(3_940_500, 3_940_000));
        Assert.True(NetSetups.IsOffFrequency(3_941_500, 3_940_000));
        Assert.False(NetSetups.IsOffFrequency(0, 3_940_000)); // unknown radio frequency never warns
        Assert.Equal(50, NetSetups.StandardTones.Length);
        Assert.Equal("sunday hf net (2)", NetSetups.MakeUniqueName(new[] { HfNet() }, "sunday hf net"));
    }

    [Fact]
    public void Setups_SaveAndLoad_AndADamagedFileFallsBackToTheBackup()
    {
        string dir = Path.Combine(Path.GetTempPath(), "netsetups-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new NetSessionStore(dir);
            Assert.Empty(store.LoadSetups().Setups);
            Assert.Null(store.SaveSetups(new[] { HfNet() }));
            Assert.Null(store.SaveSetups(new[] { HfNet(), Repeater() }));
            var (loaded, err) = store.ForSlot(3).LoadSetups(); // every window shares one list
            Assert.Null(err);
            Assert.Equal(new[] { HfNet(), Repeater() }, loaded);

            File.WriteAllText(store.SetupsFile, "{ not json");
            (loaded, err) = store.LoadSetups();
            Assert.NotNull(err);
            Assert.Equal(new[] { HfNet() }, loaded); // the copy before the last save
            Assert.Contains(Directory.GetFiles(dir), f => Path.GetFileName(f).StartsWith("net-setups.json.damaged"));
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch (IOException) { }
        }
    }
}
