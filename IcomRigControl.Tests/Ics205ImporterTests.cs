using System.Collections.Generic;
using System.IO;
using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class Ics205ImporterTests
{
    private static Ics205ImportResult ImportCsv(string csv, int start = 1) =>
        Ics205Importer.ImportCsv(new StringReader(csv), start);

    // ── A realistic ICS-205 CSV ───────────────────────────────────────────────

    private const string SampleCsv =
        "Channel,Function,Channel Name,Assignment,RX Frequency,RX Tone,TX Frequency,TX Tone,Mode,Remarks\n" +
        "1,Command,CMD 1,IC,146.5200,,146.5200,,A,Simplex\n" +
        "2,Tactical,TAC 2,Ops,147.1500,,147.7500,156.7,A,Repeater\n" +
        "3,Data,APRS,All,144.3900,,144.3900,,A,HF/VHF APRS\n";

    [Fact]
    public void Csv_ImportsEveryRow()
    {
        var r = ImportCsv(SampleCsv);
        Assert.Equal(3, r.Channels.Count);
        Assert.True(r.Any);
    }

    [Fact]
    public void Csv_MapsRxFrequencyMhzToHz()
    {
        var r = ImportCsv(SampleCsv);
        Assert.Equal(146_520_000, r.Channels[0].FrequencyHz);
        Assert.Equal(144_390_000, r.Channels[2].FrequencyHz);
    }

    [Fact]
    public void Csv_RepeaterRow_SetsSplitAndTone()
    {
        var r = ImportCsv(SampleCsv);
        var tac = r.Channels[1];
        Assert.Equal(147_150_000, tac.FrequencyHz);
        Assert.Equal(147_750_000, tac.TxFrequencyHz);
        Assert.True(tac.HasSplit);
        Assert.Equal(156.7, tac.TxToneHz);
        Assert.True(tac.HasTone);
    }

    [Fact]
    public void Csv_SimplexRow_HasNoSplitOrTone()
    {
        var r = ImportCsv(SampleCsv);
        var cmd = r.Channels[0];
        Assert.False(cmd.HasSplit);
        Assert.False(cmd.HasTone);
        Assert.Null(cmd.TxToneHz);
    }

    [Fact]
    public void Csv_UsesExplicitChannelNumbersAndName()
    {
        var r = ImportCsv(SampleCsv);
        Assert.Equal(1, r.Channels[0].ChannelNumber);
        Assert.Equal(2, r.Channels[1].ChannelNumber);
        Assert.Equal("CMD 1", r.Channels[0].Name);
    }

    [Fact]
    public void Csv_ModeA_MapsToFm()
    {
        var r = ImportCsv(SampleCsv);
        Assert.All(r.Channels, c => Assert.Equal("FM", c.Mode));
    }

    // ── Channel numbering ──────────────────────────────────────────────────────

    [Fact]
    public void Csv_AutoAssignsChannelsWhenNoChannelColumn()
    {
        string csv =
            "Channel Name,RX Frequency,Mode\n" +
            "A,146.52,A\n" +
            "B,147.00,A\n";
        var r = ImportCsv(csv, start: 10);
        Assert.Equal(10, r.Channels[0].ChannelNumber);
        Assert.Equal(11, r.Channels[1].ChannelNumber);
    }

    [Fact]
    public void Csv_SkipsRowsBeyond99()
    {
        var lines = new List<string> { "Channel Name,RX Frequency,Mode" };
        for (int i = 0; i < 101; i++) lines.Add($"CH{i},146.52,A");
        var r = ImportCsv(string.Join("\n", lines), start: 1);
        Assert.Equal(99, r.Channels.Count);
        Assert.Contains(r.Warnings, w => w.Contains("1-99"));
    }

    [Fact]
    public void Csv_DuplicateChannelNumber_Warns()
    {
        string csv =
            "Channel,Channel Name,RX Frequency,Mode\n" +
            "5,A,146.52,A\n" +
            "5,B,147.00,A\n";
        var r = ImportCsv(csv);
        Assert.Contains(r.Warnings, w => w.Contains("used more than once"));
    }

    // ── Header variants / delimiters / quoting ─────────────────────────────────

    [Fact]
    public void Csv_RecognizesAlternateHeaderSpellings()
    {
        string csv =
            "Ch#,Name,Rx Freq,Tx Freq,Mode\n" +
            "7,Simplex,146.520,,FM\n";
        var r = ImportCsv(csv);
        Assert.Single(r.Channels);
        Assert.Equal(7, r.Channels[0].ChannelNumber);
        Assert.Equal(146_520_000, r.Channels[0].FrequencyHz);
        Assert.Equal("Simplex", r.Channels[0].Name);
    }

    [Fact]
    public void Csv_TabDelimited_Works()
    {
        string tsv =
            "Channel Name\tRX Frequency\tMode\n" +
            "Repeater\t147.150\tA\n";
        var r = ImportCsv(tsv);
        Assert.Single(r.Channels);
        Assert.Equal(147_150_000, r.Channels[0].FrequencyHz);
    }

    [Fact]
    public void Csv_QuotedFieldWithComma_IsOneField()
    {
        string csv =
            "Channel Name,RX Frequency,Mode,Remarks\n" +
            "\"Net, Primary\",146.52,A,\"Use PL, then call\"\n";
        var r = ImportCsv(csv);
        Assert.Single(r.Channels);
        Assert.Equal("Net, Primary", r.Channels[0].Name);
    }

    [Fact]
    public void Csv_UnrecognizedHeader_FailsWithWarning()
    {
        string csv = "foo,bar,baz\n1,2,3\n";
        var r = ImportCsv(csv);
        Assert.Empty(r.Channels);
        Assert.Contains(r.Warnings, w => w.Contains("recognizable"));
    }

    [Fact]
    public void Csv_Empty_FailsGracefully()
    {
        var r = ImportCsv("");
        Assert.Empty(r.Channels);
        Assert.NotEmpty(r.Warnings);
    }

    [Fact]
    public void Csv_RowMissingRxFrequency_IsSkippedWithWarning()
    {
        string csv =
            "Channel Name,RX Frequency,Mode\n" +
            "Good,146.52,A\n" +
            "Bad,,A\n";
        var r = ImportCsv(csv);
        Assert.Single(r.Channels);
        Assert.Contains(r.Warnings, w => w.Contains("no RX frequency"));
    }

    // ── Frequency parsing ──────────────────────────────────────────────────────

    [Theory]
    [InlineData("146.5200", 146_520_000)]
    [InlineData("146.52 N", 146_520_000)]
    [InlineData("14.074", 14_074_000)]
    [InlineData("146520000", 146_520_000)]
    [InlineData("446.000", 446_000_000)]
    public void FrequencyParse_HandlesMhzHzAndSuffix(string raw, long expectedHz)
    {
        Assert.Equal(expectedHz, Ics205Importer.TryParseFrequencyHz(raw));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("N/A")]
    public void FrequencyParse_ReturnsNullForNonNumeric(string raw)
    {
        Assert.Null(Ics205Importer.TryParseFrequencyHz(raw));
    }

    // ── Tone parsing ───────────────────────────────────────────────────────────

    [Fact]
    public void ToneParse_Ctcss_ReturnsHz()
    {
        var w = new List<string>();
        Assert.Equal(156.7, Ics205Importer.ParseTone("156.7", 1, "TX", w));
        Assert.Equal(100.0, Ics205Importer.ParseTone("100.0 Hz", 1, "RX", w));
        Assert.Empty(w);
    }

    [Theory]
    [InlineData("D023")]
    [InlineData("023 DPL")]
    [InlineData("NAC 293")]
    public void ToneParse_DcsOrNac_WarnsAndReturnsNull(string raw)
    {
        var w = new List<string>();
        Assert.Null(Ics205Importer.ParseTone(raw, 3, "RX", w));
        Assert.Contains(w, m => m.Contains("DCS/NAC"));
    }

    // ── Mode mapping ───────────────────────────────────────────────────────────

    [Theory]
    [InlineData("A", "FM")]
    [InlineData("USB", "USB")]
    [InlineData("cw", "CW")]
    [InlineData("NFM", "FM")]
    public void ModeMap_KnownValues(string raw, string expected)
    {
        var w = new List<string>();
        Assert.Equal(expected, Ics205Importer.MapMode(raw, 1, w));
    }

    [Fact]
    public void ModeMap_Digital_MapsToDvWithWarning()
    {
        var w = new List<string>();
        Assert.Equal("DV", Ics205Importer.MapMode("D", 1, w));
        Assert.Contains(w, m => m.Contains("D-STAR"));
    }

    [Fact]
    public void ModeMap_Unknown_DefaultsFmWithWarning()
    {
        var w = new List<string>();
        Assert.Equal("FM", Ics205Importer.MapMode("P25", 1, w));
        Assert.Contains(w, m => m.Contains("unrecognized"));
    }

    [Fact]
    public void ModeMap_Empty_DefaultsFm()
    {
        var w = new List<string>();
        Assert.Equal("FM", Ics205Importer.MapMode("", 1, w));
        Assert.Empty(w);
    }

    // ── Normalize ──────────────────────────────────────────────────────────────

    [Theory]
    [InlineData("RX Frequency", "rxfrequency")]
    [InlineData("Rx_Freq", "rxfreq")]
    [InlineData("Channel Name/Talkgroup", "channelnametalkgroup")]
    [InlineData("  Ch #  ", "ch")]
    public void Normalize_StripsCaseAndPunctuation(string raw, string expected)
    {
        Assert.Equal(expected, Ics205Importer.Normalize(raw));
    }

    // ── PDF field-name row grouping (shared mapping path) ──────────────────────

    [Theory]
    [InlineData("RX Frequency 3", "RX Frequency", 3)]
    [InlineData("Mode_12", "Mode", 12)]
    [InlineData("tx_freq-5", "tx_freq", 5)]
    public void SplitTrailingIndex_ExtractsRowIndex(string field, string col, int idx)
    {
        var (column, rowIndex) = Ics205PdfReader.SplitTrailingIndex(field);
        Assert.Equal(col, column);
        Assert.Equal(idx, rowIndex);
    }

    [Theory]
    [InlineData("Channel Name")]
    [InlineData("12345")]
    public void SplitTrailingIndex_NoTrailingIndex_ReturnsNull(string field)
    {
        var (_, rowIndex) = Ics205PdfReader.SplitTrailingIndex(field);
        Assert.Null(rowIndex);
    }

    [Fact]
    public void MapRows_FromDictionaries_ProducesChannels()
    {
        // Simulates what the PDF reader produces: normalized-key row dicts.
        var rows = new List<IReadOnlyDictionary<string, string>>
        {
            new Dictionary<string, string>
            {
                ["channelname"] = "TAC 1",
                ["rxfrequency"] = "147.15",
                ["txfrequency"] = "147.75",
                ["txtone"] = "107.2",
                ["mode"] = "A",
            },
        };
        var r = Ics205Importer.MapRows(rows, startChannel: 1);
        Assert.Single(r.Channels);
        var ch = r.Channels[0];
        Assert.Equal("TAC 1", ch.Name);
        Assert.Equal(147_150_000, ch.FrequencyHz);
        Assert.Equal(147_750_000, ch.TxFrequencyHz);
        Assert.Equal(107.2, ch.TxToneHz);
        Assert.Equal("FM", ch.Mode);
    }
}
