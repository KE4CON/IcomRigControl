using System;
using System.IO;
using System.Linq;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Tests for the ICS 217A "Communications Resource Availability Worksheet" — the bidirectional
/// bridge to go-kit banks. Columns and the N/W + A/D/M conventions are grounded on the FEMA v3
/// form; the key behavior the user asked for is the per-radio import filter: a resource a radio
/// can't operate (DMR / P25 / StarCom / trunked / out-of-band / D-STAR on a non-705) must NOT be
/// loaded into that radio.
/// </summary>
public class Ics217ATests
{
    private static Ics217AResource Res(string name, long? rxHz, string mode,
        string remarks = "", string config = "Simplex", string rxTone = "", string users = "") =>
        new(config, name, users, rxHz, "", rxTone, null, "", "", mode, remarks);

    private static Ics217AHeader Header() =>
        new("Spring Flood 2026", "2026-12-07 0000 to 1200 UTC", "KE4CON", new DateTime(2026, 12, 7, 13, 0, 0, DateTimeKind.Utc));

    // ── Export (bank → 217A) ──────────────────────────────────────────────────

    [Fact]
    public void FromBank_MapsChannels_WithAnalogAndDigitalModeLetters()
    {
        var bank = new GoKitBank("County ARES");
        bank.Channels.Add(new GoKitChannel("2m Calling", 146_520_000, "FM", 100.0, "simplex"));
        bank.Channels.Add(new GoKitChannel("Local DV", 145_670_000, "DV", null, "D-STAR repeater"));

        var rows = Ics217A.FromBank(bank);

        Assert.Equal(2, rows.Count);
        Assert.Equal("A", rows[0].Mode);               // FM → analog
        Assert.Equal(146_520_000, rows[0].RxFrequencyHz);
        Assert.Equal("100.0", rows[0].RxToneNac);
        Assert.Equal("D", rows[1].Mode);               // DV → digital
        Assert.Contains("D-STAR", rows[1].ChannelConfiguration); // honest about which "D"
    }

    [Fact]
    public void ToCsv_UsesVerbatimFemaColumnHeaders()
    {
        string csv = Ics217A.ToCsv(Header(), new[] { Res("2m Call", 146_520_000, "A") });

        Assert.Contains("Channel Name/Trunked Radio System Talkgroup", csv); // no comma → unquoted
        Assert.Contains("RX Freq N or W", csv);
        Assert.Contains("\"Mode (A, D or M)\"", csv);                        // has a comma → quoted
        Assert.Contains("146.5200", csv);              // four-decimal MHz convention
        Assert.Contains("Spring Flood 2026", csv);     // header block
    }

    [Fact]
    public void ToText_IncludesTitleAndTheConventionNote()
    {
        string txt = Ics217A.ToText(Header(), new[] { Res("2m Call", 146_520_000, "A") });

        Assert.Contains("COMMUNICATIONS RESOURCE AVAILABILITY WORKSHEET (ICS 217A)", txt);
        Assert.Contains("N = narrowband", txt);
        Assert.Contains("A = analog", txt);
    }

    // ── Import (file → resources: keeps EVERYTHING) ───────────────────────────

    [Fact]
    public void ImportCsv_ReadsEveryResource_IncludingOnesNoRadioCanUse()
    {
        // A master worksheet row set, with the real column header row (plus a title line above it).
        string csv =
            "COMMUNICATIONS RESOURCE AVAILABILITY WORKSHEET (ICS 217A)\r\n" +
            "Channel Configuration,Channel Name/Trunked Radio System Talkgroup,Eligible Users,RX Freq N or W,RX Tone/NAC,TX Freq N or W,Tx Tone/NAC,\"Mode (A, D or M)\",Remarks\r\n" +
            "Simplex,2M CALL,ARES,146.5200 N,100.0,146.5200 N,,A,national simplex\r\n" +
            "Repeater,STARCOM TAC1,Public Safety,851.0125 N,,806.0125 N,,D,StarCom21 P25 talkgroup\r\n" +
            "Simplex,HF NTS,NTS,7.2425 W,,,,A,state net\r\n";

        var result = Ics217A.ImportCsv(new StringReader(csv));

        Assert.True(result.Any);
        Assert.Equal(3, result.Resources.Count);               // worksheet keeps ALL rows
        Assert.Equal(146_520_000, result.Resources[0].RxFrequencyHz);
        Assert.Equal("N", result.Resources[0].RxWidth);
        Assert.Equal(851_012_500, result.Resources[1].RxFrequencyHz);
        Assert.Equal("W", result.Resources[2].RxWidth);
    }

    [Fact]
    public void ImportCsv_NoRecognizableColumns_WarnsAndImportsNothing()
    {
        var result = Ics217A.ImportCsv(new StringReader("hello,world\r\n1,2\r\n"));
        Assert.False(result.Any);
        Assert.NotEmpty(result.Warnings);
    }

    // ── The per-radio filter (217A → bank) ────────────────────────────────────

    [Fact]
    public void ToBank_IC7300_SkipsVhfAndDigital_KeepsHf()
    {
        var rows = new[]
        {
            Res("HF NTS", 7_242_500, "USB", "state net"),
            Res("2M CALL", 146_520_000, "A", "simplex"),                       // out of 7300 range
            Res("STARCOM TAC1", 851_012_500, "D", "StarCom21 P25", "Repeater"), // unsupported + out of range
        };

        var result = Ics217A.ToBank("Flood", rows, RadioModel.IC7300);

        Assert.Single(result.Bank.Channels);
        Assert.Equal(7_242_500, result.Bank.Channels[0].FrequencyHz);
        Assert.Equal("USB", result.Bank.Channels[0].Mode);
        Assert.Equal(2, result.Skipped.Count);
        Assert.Contains(result.Skipped, s => s.Contains("2M CALL") && s.Contains("tuning range"));
        Assert.Contains(result.Skipped, s => s.Contains("STARCOM") || s.Contains("P25"));
    }

    [Fact]
    public void ToBank_IC705_KeepsVhfFm_ButStillSkipsTrunkedDigital()
    {
        var rows = new[]
        {
            Res("HF NTS", 7_242_500, "USB"),
            Res("2M CALL", 146_520_000, "A"),                                  // in 705 range, FM
            Res("STARCOM TAC1", 851_012_500, "D", "StarCom21 P25", "Repeater"), // unsupported mode
        };

        var result = Ics217A.ToBank("Flood", rows, RadioModel.IC705);

        Assert.Equal(2, result.Bank.Channels.Count);                           // HF + 2m
        Assert.Contains(result.Bank.Channels, c => c.FrequencyHz == 146_520_000 && c.Mode == "FM");
        Assert.Single(result.Skipped);
        Assert.Contains(result.Skipped, s => s.Contains("STARCOM") || s.Contains("P25"));
    }

    [Fact]
    public void ToBank_DStar_KeptOn705_SkippedOn7300()
    {
        var dstar = Res("DV REPEATER", 145_670_000, "D", "D-STAR DV", "DV (D-STAR)");

        var on705 = Ics217A.ToBank("b", new[] { dstar }, RadioModel.IC705);
        Assert.Single(on705.Bank.Channels);
        Assert.Equal("DV", on705.Bank.Channels[0].Mode);

        var on7300 = Ics217A.ToBank("b", new[] { dstar }, RadioModel.IC7300);
        Assert.Empty(on7300.Bank.Channels);
        Assert.Contains(on7300.Skipped, s => s.Contains("IC-705 only"));
    }

    [Fact]
    public void ToBank_ParsesCtcssTone_ButNotNac()
    {
        var rows = new[]
        {
            Res("10M FM", 29_600_000, "A", rxTone: "100.0"),       // 10m FM, in 7300 range
            Res("6M SIMPLEX", 51_000_000, "A", rxTone: "NAC 293"),  // NAC is not CTCSS; 6m so in range
        };

        var result = Ics217A.ToBank("b", rows, RadioModel.IC7300);

        Assert.Equal(2, result.Bank.Channels.Count);
        Assert.Equal(100.0, result.Bank.Channels[0].ToneHz);
        Assert.Null(result.Bank.Channels[1].ToneHz);
    }

    [Fact]
    public void ToBank_SkipsTrunkedTalkgroupWithNoFrequency()
    {
        var rows = new[] { Res("TG 1001", null, "D", "talkgroup only") };
        var result = Ics217A.ToBank("b", rows, RadioModel.IC705);

        Assert.Empty(result.Bank.Channels);
        Assert.Contains(result.Skipped, s => s.Contains("receive frequency") || s.Contains("talkgroup"));
    }

    // ── Round trip ────────────────────────────────────────────────────────────

    [Fact]
    public void RoundTrip_BankToCsvToResourcesToBank_Preserves705Channels()
    {
        var bank = new GoKitBank("Field Day");
        bank.Channels.Add(new GoKitChannel("2m Calling", 146_520_000, "FM", 100.0, "simplex"));
        bank.Channels.Add(new GoKitChannel("40m NTS", 7_243_000, "LSB", null, "state net"));
        bank.Channels.Add(new GoKitChannel("Local DV", 145_670_000, "DV", null, "D-STAR"));

        string csv = Ics217A.ToCsv(Header(), Ics217A.FromBank(bank));
        var reread = Ics217A.ImportCsv(new StringReader(csv));
        var back = Ics217A.ToBank("Field Day", reread.Resources, RadioModel.IC705);

        Assert.Empty(back.Skipped);
        Assert.Equal(3, back.Bank.Channels.Count);
        Assert.Equal(new long[] { 146_520_000, 7_243_000, 145_670_000 },
            back.Bank.Channels.Select(c => c.FrequencyHz).ToArray());
        Assert.Equal("FM", back.Bank.Channels[0].Mode);
        Assert.Equal(100.0, back.Bank.Channels[0].ToneHz);
        Assert.Equal("DV", back.Bank.Channels[2].Mode);
    }

    [Fact]
    public void SplitFreqWidth_ReadsTrailingNarrowWideLetter()
    {
        Assert.Equal((146_520_000L, "N"), Ics217A.SplitFreqWidth("146.5200 N"));
        Assert.Equal((146_520_000L, "W"), Ics217A.SplitFreqWidth("146.5200W"));
        Assert.Equal((7_242_500L, ""), Ics217A.SplitFreqWidth("7.2425"));
        Assert.Equal((null, ""), Ics217A.SplitFreqWidth(""));
    }
}
