using System;
using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class AdifReaderTests
{
    private static QsoRecord FullQso() => new(
        Callsign: "W1AW",
        FrequencyMHz: 14.074,
        Band: "20M",
        Mode: "USB",
        DateTimeUtc: new DateTime(2026, 7, 14, 18, 30, 0, DateTimeKind.Utc),
        RstSent: "59",
        RstReceived: "57",
        Name: "Hiram",
        GridSquare: "FN31",
        Notes: "Great signal",
        ContestExchangeSent: "3A GA",
        ContestExchangeReceived: "2A CT",
        SerialNumberSent: 42,
        SerialNumberReceived: 7,
        State: "CT"
    );

    private static string Document(params QsoRecord[] qsos)
    {
        var sb = new System.Text.StringBuilder();
        sb.Append(AdifWriter.GenerateHeader());
        foreach (var q in qsos)
        {
            sb.AppendLine();
            sb.AppendLine(AdifWriter.FormatQso(q));
        }
        return sb.ToString();
    }

    [Fact]
    public void Parse_RoundTripsEveryFieldAdifWriterEmits()
    {
        var original = FullQso();

        var parsed = AdifReader.Parse(Document(original));

        var q = Assert.Single(parsed);
        Assert.Equal("W1AW", q.Callsign);
        Assert.Equal(14.074, q.FrequencyMHz, 6);
        Assert.Equal("20M", q.Band);
        Assert.Equal("USB", q.Mode);
        Assert.Equal(original.DateTimeUtc, q.DateTimeUtc);           // seconds are 0, so TIME_ON (HHmm) survives exactly
        Assert.Equal(DateTimeKind.Utc, q.DateTimeUtc.Kind);
        Assert.Equal("59", q.RstSent);
        Assert.Equal("57", q.RstReceived);
        Assert.Equal("Hiram", q.Name);
        Assert.Equal("FN31", q.GridSquare);
        Assert.Equal("Great signal", q.Notes);
        Assert.Equal("3A GA", q.ContestExchangeSent);
        Assert.Equal("2A CT", q.ContestExchangeReceived);
        Assert.Equal(42, q.SerialNumberSent);
        Assert.Equal(7, q.SerialNumberReceived);
        Assert.Equal("CT", q.State);
    }

    [Fact]
    public void Parse_ReadsMultipleRecords()
    {
        var a = FullQso();
        var b = FullQso() with { Callsign = "K4XYZ", Band = "40M" };

        var parsed = AdifReader.Parse(Document(a, b));

        Assert.Equal(2, parsed.Count);
        Assert.Equal("W1AW", parsed[0].Callsign);
        Assert.Equal("K4XYZ", parsed[1].Callsign);
        Assert.Equal("40M", parsed[1].Band);
    }

    [Fact]
    public void Parse_IgnoresHeaderFields()
    {
        // The header carries ADIF_VER/PROGRAMID fields before <EOH>; none of them
        // should turn into a QSO record.
        var parsed = AdifReader.Parse(Document(FullQso()));
        Assert.Single(parsed);
    }

    [Fact]
    public void Parse_SkipsRecordWithoutCallsign()
    {
        string doc = AdifWriter.GenerateHeader() +
                     "\n<BAND:3>20M<MODE:3>USB<EOR>\n";
        var parsed = AdifReader.Parse(doc);
        Assert.Empty(parsed);
    }

    [Fact]
    public void Parse_HonorsUtf8ByteLengthForNonAsciiValues()
    {
        // "José" is 5 bytes in UTF-8 (the é is two bytes) but 4 chars. AdifWriter
        // declares the byte count, so a byte-accurate reader must still align.
        var original = FullQso() with { Name = "José" };

        var parsed = AdifReader.Parse(Document(original));

        var q = Assert.Single(parsed);
        Assert.Equal("José", q.Name);
        Assert.Equal("W1AW", q.Callsign); // the field AFTER the non-ASCII one still parses
    }

    [Fact]
    public void Parse_HandlesTimeOnWithSeconds()
    {
        // Some programs emit TIME_ON as HHmmss. We don't, but a reader should cope.
        string doc = AdifWriter.GenerateHeader() +
                     "\n<CALL:4>W1AW<QSO_DATE:8>20260714<TIME_ON:6>183045<EOR>\n";
        var q = Assert.Single(AdifReader.Parse(doc));
        Assert.Equal(new DateTime(2026, 7, 14, 18, 30, 45, DateTimeKind.Utc), q.DateTimeUtc);
    }

    [Fact]
    public void Parse_NullOrEmpty_ReturnsEmptyList()
    {
        Assert.Empty(AdifReader.Parse(""));
        Assert.Empty(AdifReader.Parse(null!));
    }

    [Fact]
    public void Parse_MalformedInput_DoesNotThrow()
    {
        // Unterminated tag, stray text, a bogus length — none should throw.
        Assert.Empty(AdifReader.Parse("<CALL:4"));
        Assert.Empty(AdifReader.Parse("random text with no tags"));
        var parsed = AdifReader.Parse("<CALL:zz>junk<EOR><CALL:4>W1AW<EOR>");
        Assert.Single(parsed); // the first record's bogus-length CALL is ignored (no call) -> skipped; the second is valid
        Assert.Equal("W1AW", parsed[0].Callsign);
    }
}
