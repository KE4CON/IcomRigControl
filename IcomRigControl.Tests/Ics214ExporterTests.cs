using System;
using System.Collections.Generic;
using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class Ics214ExporterTests
{
    private static QsoRecord Qso(string call, double freqMHz, string band, string mode, DateTime utc,
        string rstSent = "59", string rstRcvd = "59", string? notes = null) =>
        new(call, freqMHz, band, mode, utc, rstSent, rstRcvd, Notes: notes);

    private static readonly DateTime T0 = new(2026, 12, 6, 14, 32, 0, DateTimeKind.Utc);

    [Fact]
    public void BuildEntries_EachQso_BecomesAContactedActivity_SortedOldestFirst()
    {
        var late = Qso("w1abc", 14.074, "20M", "USB", T0.AddMinutes(10), notes: "net");
        var early = Qso("k9xyz", 7.040, "40M", "CW", T0);

        var rows = Ics214Exporter.BuildEntries(new[] { late, early });

        Assert.Equal(2, rows.Count);
        Assert.StartsWith("Contacted K9XYZ —", rows[0].Activity);
        Assert.StartsWith("Contacted W1ABC —", rows[1].Activity);
        Assert.Contains("net", rows[1].Activity);
    }

    [Fact]
    public void BuildEntries_FiltersToOperationalPeriod_Inclusive()
    {
        var rows = Ics214Exporter.BuildEntries(new[]
        {
            Qso("A", 14, "20M", "CW", T0.AddMinutes(-1)),
            Qso("B", 14, "20M", "CW", T0),
            Qso("C", 14, "20M", "CW", T0.AddHours(1)),
            Qso("D", 14, "20M", "CW", T0.AddHours(1).AddMinutes(1)),
        }, from: T0, to: T0.AddHours(1));

        Assert.Equal(new[] { "B", "C" }.Length, rows.Count);
        Assert.All(rows, r => Assert.Matches("Contacted [BC]", r.Activity));
    }

    [Fact]
    public void BuildEntries_BareContact_WhenNoSubjectDetail()
    {
        var rows = Ics214Exporter.BuildEntries(new[] { Qso("W1ABC", 0, "", "", T0, rstSent: "", rstRcvd: "") });
        Assert.Equal("Contacted W1ABC", rows[0].Activity);
    }

    [Fact]
    public void ToCsv_UsesOfficialColumnLabels_AndHeaderBlock()
    {
        var header = new Ics214Header("Winter Field Day", "KE4CON", "Net Control", "ARES Sangamon",
            T0, T0.AddHours(12), T0.AddHours(13));
        var rows = Ics214Exporter.BuildEntries(new[] { Qso("W1ABC", 14.074, "20M", "USB", T0) });

        var lines = Ics214Exporter.ToCsv(header, rows).Split("\r\n", StringSplitOptions.None);

        Assert.Equal("ACTIVITY LOG (ICS 214)", lines[0]);
        Assert.Contains("Incident Name,Winter Field Day", lines);
        Assert.Contains("ICS Position,Net Control", lines);
        Assert.Contains("Home Agency (and Unit),ARES Sangamon", lines);
        Assert.Contains("Date/Time (UTC),Notable Activities", lines);
    }

    [Fact]
    public void ToText_HasNumberedFemaLabels_AndPreparedByFooter()
    {
        var header = new Ics214Header("Net", "KE4CON", "NCS", "ARES", null, null, T0);
        var rows = Ics214Exporter.BuildEntries(new[] { Qso("W1ABC", 14.074, "20M", "USB", T0) });

        var text = Ics214Exporter.ToText(header, rows);

        Assert.Contains("ACTIVITY LOG (ICS 214)", text);
        Assert.Contains("1. Incident Name:", text);
        Assert.Contains("5. Home Agency (and Unit):", text);
        Assert.Contains("7. Activity Log:", text);
        Assert.Contains("Notable Activities", text);
        Assert.Contains("8. Prepared by: KE4CON", text);
        Assert.Contains("(all logged contacts)", text);
    }
}
