using System;
using System.Collections.Generic;
using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class CabrilloWriterTests
{
    private static QsoRecord Qso(
        string theirCall, double freqMHz, string band, string mode, DateTime utc,
        string rstSent = "599", string rstRcvd = "599",
        string? exchSent = null, string? exchRcvd = null,
        int? serialSent = null, int? serialRcvd = null) =>
        new(theirCall, freqMHz, band, mode, utc, rstSent, rstRcvd,
            ContestExchangeSent: exchSent, ContestExchangeReceived: exchRcvd,
            SerialNumberSent: serialSent, SerialNumberReceived: serialRcvd);

    private static string[] Lines(string cabrillo) =>
        cabrillo.Split("\r\n", StringSplitOptions.None);

    private static string[] QsoLineTokens(string cabrillo) =>
        Lines(cabrillo).First(l => l.StartsWith("QSO:"))
                       .Split(' ', StringSplitOptions.RemoveEmptyEntries);

    [Fact]
    public void FileHasRequiredFirstAndLastLines()
    {
        var info = new CabrilloStationInfo("KE4CON", "ARRL-10");
        var text = CabrilloWriter.Generate(info, new List<QsoRecord>
        {
            Qso("K9XYZ", 28.074, "10M", "CW", new DateTime(2026, 1, 1, 13, 45, 0, DateTimeKind.Utc), exchSent: "IL", exchRcvd: "OH")
        });

        var lines = Lines(text);
        Assert.Equal("START-OF-LOG: 3.0", lines[0]);
        Assert.Equal("END-OF-LOG:", lines[^1]);
        Assert.Contains("CALLSIGN: KE4CON", lines);
        Assert.Contains("CONTEST: ARRL-10", lines);
    }

    [Fact]
    public void QsoLine_HasExactFieldOrder()
    {
        var info = new CabrilloStationInfo("KE4CON", "ARRL-10");
        var text = CabrilloWriter.Generate(info, new List<QsoRecord>
        {
            Qso("K9XYZ", 14.074, "20M", "CW", new DateTime(2026, 1, 1, 13, 45, 0, DateTimeKind.Utc),
                "599", "599", exchSent: "IL", exchRcvd: "OH")
        });

        var t = QsoLineTokens(text);
        // QSO: freq mode date time sent-call sent-rst sent-exch rcvd-call rcvd-rst rcvd-exch t
        Assert.Equal(new[] { "QSO:", "14074", "CW", "2026-01-01", "1345", "KE4CON", "599", "IL", "K9XYZ", "599", "OH", "0" }, t);
    }

    [Theory]
    [InlineData(7.040, "7040")]
    [InlineData(14.074, "14074")]
    [InlineData(28.4, "28400")]
    [InlineData(50.125, "50")]
    [InlineData(144.2, "144")]
    [InlineData(432.1, "432")]
    public void Frequency_IsKHzOnHf_AndBandDesignatorOnVhfPlus(double mhz, string expected)
    {
        var info = new CabrilloStationInfo("KE4CON", "TEST");
        var text = CabrilloWriter.Generate(info, new List<QsoRecord>
        {
            Qso("K9XYZ", mhz, "x", "CW", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), exchSent: "1", exchRcvd: "2")
        });
        Assert.Equal(expected, QsoLineTokens(text)[1]);
    }

    [Theory]
    [InlineData("USB", "PH")]
    [InlineData("LSB", "PH")]
    [InlineData("CW", "CW")]
    [InlineData("CW-R", "CW")]
    [InlineData("RTTY", "RY")]
    [InlineData("FM", "FM")]
    [InlineData("FT8", "DG")]
    [InlineData("PSK31", "DG")]
    [InlineData("MT63", "DG")]
    public void ModeCode_MapsToValidCabrilloCodes(string mode, string expected)
    {
        Assert.Equal(expected, CabrilloWriter.ModeCode(mode));
    }

    [Fact]
    public void SerialNumber_FillsExchange_WhenNoExchangeText()
    {
        var info = new CabrilloStationInfo("KE4CON", "CQ-WPX-CW");
        var text = CabrilloWriter.Generate(info, new List<QsoRecord>
        {
            Qso("K9XYZ", 14.040, "20M", "CW", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                serialSent: 7, serialRcvd: 123)
        });
        var t = QsoLineTokens(text);
        Assert.Equal("007", t[7]);  // sent exchange = zero-padded serial
        Assert.Equal("123", t[10]); // received exchange
    }

    [Fact]
    public void ClaimedScore_PresentWhenGiven_AbsentWhenNull()
    {
        var qsos = new List<QsoRecord>
        {
            Qso("K9XYZ", 14.074, "20M", "CW", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), exchSent: "IL", exchRcvd: "OH")
        };

        var withScore = CabrilloWriter.Generate(new CabrilloStationInfo("KE4CON", "ARRL-10", ClaimedScore: 4242), qsos);
        Assert.Contains("CLAIMED-SCORE: 4242", Lines(withScore));

        var noScore = CabrilloWriter.Generate(new CabrilloStationInfo("KE4CON", "ARRL-10", ClaimedScore: null), qsos);
        Assert.DoesNotContain(Lines(noScore), l => l.StartsWith("CLAIMED-SCORE:"));
    }

    [Fact]
    public void QsoLines_AreChronological_RegardlessOfInputOrder()
    {
        var early = Qso("EARLY", 14.074, "20M", "CW", new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc), exchSent: "IL", exchRcvd: "A");
        var late = Qso("LATE", 14.074, "20M", "CW", new DateTime(2026, 1, 1, 11, 0, 0, DateTimeKind.Utc), exchSent: "IL", exchRcvd: "B");

        var text = CabrilloWriter.Generate(new CabrilloStationInfo("KE4CON", "ARRL-10"), new List<QsoRecord> { late, early });

        var qsoLines = Lines(text).Where(l => l.StartsWith("QSO:")).ToList();
        Assert.Contains("EARLY", qsoLines[0]);
        Assert.Contains("LATE", qsoLines[1]);
    }

    [Fact]
    public void UnconfirmedContestId_AddsConfirmSoapbox()
    {
        var info = new CabrilloStationInfo("KE4CON", "ARRL-FIELD-DAY", ContestIdUnconfirmed: true);
        var text = CabrilloWriter.Generate(info, new List<QsoRecord>
        {
            Qso("K9XYZ", 14.074, "20M", "CW", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), exchSent: "3A", exchRcvd: "IL")
        });
        var soapbox = Lines(text).First(l => l.StartsWith("SOAPBOX:"));
        Assert.Contains("CONFIRM", soapbox, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("ARRL 10-Meter", "ARRL-10-METER")]
    [InlineData("CQ WW DX", "CQ-WW-DX")]
    [InlineData("  Field  Day!! ", "FIELD-DAY")]
    [InlineData("Illinois QSO Party", "ILLINOIS-QSO-PARTY")]
    public void SanitizeContestId_ProducesValidIds(string name, string expected)
    {
        Assert.Equal(expected, CabrilloWriter.SanitizeContestId(name));
    }

    [Fact]
    public void SanitizeContestId_CapsAt32Characters()
    {
        var id = CabrilloWriter.SanitizeContestId(new string('A', 50) + " contest");
        Assert.True(id.Length <= 32);
    }

    [Fact]
    public void Catalog_SeedsGroundedCabrilloName_ForTenMeter()
    {
        var tenM = ContestCatalog.BuiltInRules.First(r => r.Name == "ARRL 10-Meter");
        Assert.Equal("ARRL-10", tenM.CabrilloName);
        Assert.Equal("ARRL-10", tenM.ToDefinition().CabrilloName);
    }

    [Fact]
    public void ContestRule_RoundTripsCabrilloName_ThroughJson()
    {
        var rule = new ContestRule { Name = "X", CabrilloName = "CQ-WW-CW" };
        var json = System.Text.Json.JsonSerializer.Serialize(rule);
        var back = System.Text.Json.JsonSerializer.Deserialize<ContestRule>(json)!;
        Assert.Equal("CQ-WW-CW", back.CabrilloName);
    }
}
