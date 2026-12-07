using System;
using System.Collections.Generic;
using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class Ics309ExporterTests
{
    private static QsoRecord Qso(
        string theirCall, double freqMHz, string band, string mode, DateTime utc,
        string rstSent = "59", string rstRcvd = "59", string? name = null, string? notes = null) =>
        new(theirCall, freqMHz, band, mode, utc, rstSent, rstRcvd, Name: name, Notes: notes);

    private static readonly DateTime T0 = new(2026, 12, 6, 14, 32, 0, DateTimeKind.Utc);

    [Fact]
    public void BuildEntries_MapsStationToFrom_WorkedCallToTo_UppercasedAndSorted()
    {
        var late = Qso("w1abc", 14.074, "20M", "USB", T0.AddMinutes(10));
        var early = Qso("k9xyz", 7.040, "40M", "CW", T0);

        var rows = Ics309Exporter.BuildEntries(new[] { late, early }, "ke4con");

        Assert.Equal(2, rows.Count);
        Assert.Equal("K9XYZ", rows[0].To);     // oldest first
        Assert.Equal("W1ABC", rows[1].To);
        Assert.All(rows, r => Assert.Equal("KE4CON", r.From));
    }

    [Fact]
    public void BuildEntries_FiltersToOperationalPeriod_Inclusive()
    {
        var before = Qso("A", 14.0, "20M", "CW", T0.AddMinutes(-1));
        var atStart = Qso("B", 14.0, "20M", "CW", T0);
        var middle = Qso("C", 14.0, "20M", "CW", T0.AddMinutes(30));
        var atEnd = Qso("D", 14.0, "20M", "CW", T0.AddHours(1));
        var after = Qso("E", 14.0, "20M", "CW", T0.AddHours(1).AddMinutes(1));

        var rows = Ics309Exporter.BuildEntries(
            new[] { before, atStart, middle, atEnd, after }, "KE4CON",
            from: T0, to: T0.AddHours(1));

        Assert.Equal(new[] { "B", "C", "D" }, rows.Select(r => r.To).ToArray());
    }

    [Fact]
    public void Subject_IncludesModeBandFrequency_ReportsNameAndNotes()
    {
        var s = Ics309Exporter.Subject(
            Qso("W1ABC", 14.074, "20M", "USB", T0, "59", "57", name: "John", notes: "net check-in"));

        Assert.Contains("USB", s);
        Assert.Contains("on 20M", s);
        Assert.Contains("14.074 MHz", s);
        Assert.Contains("RST 59/57", s);
        Assert.Contains("John", s);
        Assert.Contains("net check-in", s);
    }

    [Fact]
    public void Subject_OmitsEmptyPieces()
    {
        var s = Ics309Exporter.Subject(Qso("W1ABC", 0, "", "", T0, rstSent: "", rstRcvd: ""));
        Assert.Equal("", s);  // nothing to say
    }

    [Fact]
    public void ToCsv_HasHeaderBlock_ColumnRow_AndQuotesSubjectWithComma()
    {
        var header = new Ics309Header("Winter Field Day", "KE4CON", "KE4CON",
            T0, T0.AddHours(24), T0.AddHours(25));
        var rows = Ics309Exporter.BuildEntries(
            new[] { Qso("W1ABC", 14.074, "20M", "USB", T0, "59", "57", notes: "pass traffic, QRM") },
            "KE4CON");

        var csv = Ics309Exporter.ToCsv(header, rows);
        var lines = csv.Split("\r\n", StringSplitOptions.None);

        Assert.Equal("COMMUNICATIONS LOG (ICS 309)", lines[0]);
        Assert.Contains("Incident Name,Winter Field Day", lines);
        Assert.Contains("Date/Time (UTC),From,To,Subject", lines);

        var dataRow = lines.First(l => l.StartsWith("2026-12-06 1432,KE4CON,W1ABC,"));
        // The subject contains a comma, so it must be wrapped in quotes.
        Assert.Contains("\"", dataRow);
        Assert.Contains("pass traffic, QRM", dataRow);
    }

    [Fact]
    public void ToText_HasColumnHeaders_AndAPreparedByFooter()
    {
        var header = new Ics309Header("Net", "KE4CON", "KE4CON", null, null, T0);
        var rows = Ics309Exporter.BuildEntries(
            new[] { Qso("W1ABC", 14.074, "20M", "USB", T0) }, "KE4CON");

        var text = Ics309Exporter.ToText(header, rows);

        Assert.Contains("COMMUNICATIONS LOG (ICS 309)", text);
        Assert.Contains("Date/Time (UTC)", text);
        Assert.Contains("From", text);
        Assert.Contains("Subject", text);
        Assert.Contains("W1ABC", text);
        Assert.Contains("Prepared by: KE4CON", text);
        // No operational period given -> the all-contacts marker.
        Assert.Contains("(all logged contacts)", text);
    }

    [Fact]
    public void BuildEntries_EmptyLog_YieldsNoRows()
    {
        var rows = Ics309Exporter.BuildEntries(Array.Empty<QsoRecord>(), "KE4CON");
        Assert.Empty(rows);
    }
}
