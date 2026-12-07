using System;
using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class NetControlTests
{
    private static readonly DateTime T0 = new(2026, 12, 6, 1, 0, 0, DateTimeKind.Utc);

    private static NetCheckIn Ci(
        string call, int minutes, CheckInPriority pri = CheckInPriority.Routine,
        bool traffic = false, bool ack = false, string name = "", string loc = "", string comment = "") =>
        new(call, T0.AddMinutes(minutes), name, loc, pri, traffic, comment, ack);

    private static NetSessionInfo Info() =>
        new("Tuesday Night ARES Net", "ke4con", 3_923_000, T0);

    [Fact]
    public void NormalizeCall_UppercasesAndTrims()
    {
        Assert.Equal("W1ABC", NetLog.NormalizeCall("  w1abc "));
        Assert.Equal("", NetLog.NormalizeCall(null));
        Assert.Equal("", NetLog.NormalizeCall("   "));
    }

    [Fact]
    public void IsDuplicate_MatchesCaseInsensitively_IgnoresBlank()
    {
        var roster = new[] { Ci("W1ABC", 0), Ci("K9XYZ", 1) };
        Assert.True(NetLog.IsDuplicate(roster, "w1abc"));
        Assert.True(NetLog.IsDuplicate(roster, " K9XYZ "));
        Assert.False(NetLog.IsDuplicate(roster, "N0CALL"));
        Assert.False(NetLog.IsDuplicate(roster, "   "));
    }

    [Fact]
    public void Summarize_CountsEveryCategory()
    {
        var roster = new[]
        {
            Ci("A", 0, CheckInPriority.Routine),
            Ci("B", 1, CheckInPriority.Priority, traffic: true),
            Ci("C", 2, CheckInPriority.Emergency, ack: true),
            Ci("D", 3, CheckInPriority.Welfare, traffic: true),
            Ci("E", 4, CheckInPriority.Routine, ack: true),
        };

        var s = NetLog.Summarize(roster);

        Assert.Equal(5, s.Total);
        Assert.Equal(2, s.Routine);
        Assert.Equal(1, s.Welfare);
        Assert.Equal(1, s.Priority);
        Assert.Equal(1, s.Emergency);
        Assert.Equal(2, s.WithTraffic);
        Assert.Equal(2, s.Acknowledged);
        Assert.Equal(3, s.Unacknowledged);
    }

    [Fact]
    public void SummaryLine_OmitsZeroCategories_AlwaysShowsTotal()
    {
        var quiet = NetLog.SummaryLine(NetLog.Summarize(new[] { Ci("A", 0) }));
        Assert.Equal("1 checked in · 1 not yet called", quiet);

        var busy = NetLog.SummaryLine(NetLog.Summarize(new[]
        {
            Ci("A", 0, CheckInPriority.Emergency),
            Ci("B", 1, CheckInPriority.Priority, ack: true),
        }));
        Assert.Contains("2 checked in", busy);
        Assert.Contains("1 EMERGENCY", busy);
        Assert.Contains("1 Priority", busy);
        Assert.Contains("1 not yet called", busy);
    }

    [Fact]
    public void CheckInSubject_FlagsPriorityAndTraffic_IncludesWhoAndComment()
    {
        var s = NetLog.CheckInSubject(Ci(
            "W1ABC", 0, CheckInPriority.Priority, traffic: true,
            name: "John", loc: "Springfield", comment: "two messages for Red Cross"));

        Assert.StartsWith("Check-in", s);
        Assert.Contains("PRIORITY", s);
        Assert.Contains("traffic", s);
        Assert.Contains("John, Springfield", s);
        Assert.Contains("two messages for Red Cross", s);
    }

    [Fact]
    public void CheckInSubject_RoutineBare_IsJustCheckIn()
    {
        Assert.Equal("Check-in", NetLog.CheckInSubject(Ci("W1ABC", 0)));
    }

    [Fact]
    public void ToIcs309Entries_MapsCallToFrom_NcoToTo_SortedOldestFirst()
    {
        var roster = new[]
        {
            Ci("w1abc", 10),
            Ci("k9xyz", 0),
        };

        var rows = NetLog.ToIcs309Entries(roster, "ke4con");

        Assert.Equal(2, rows.Count);
        Assert.Equal("K9XYZ", rows[0].From);   // oldest first
        Assert.Equal("W1ABC", rows[1].From);
        Assert.All(rows, r => Assert.Equal("KE4CON", r.To));
        Assert.All(rows, r => Assert.StartsWith("Check-in", r.Subject));
    }

    [Fact]
    public void ToIcs309Entries_BlankNcoFallsBackToNetControl()
    {
        var rows = NetLog.ToIcs309Entries(new[] { Ci("W1ABC", 0) }, "");
        Assert.Equal("NET CONTROL", rows[0].To);
    }

    [Fact]
    public void ToIcs309Entries_FeedTheIcs309Exporter_ProducesAFiledLog()
    {
        var rows = NetLog.ToIcs309Entries(new[] { Ci("W1ABC", 0, name: "John") }, "KE4CON");
        var header = new Ics309Header("Field Day Net", "KE4CON", "KE4CON", null, null, T0);

        string text = Ics309Exporter.ToText(header, rows);

        Assert.Contains("COMMUNICATIONS LOG (ICS 309)", text);
        Assert.Contains("W1ABC", text);
        Assert.Contains("KE4CON", text);
        Assert.Contains("Check-in", text);
    }

    [Fact]
    public void ToText_HasHeaderTallyAndEveryCall()
    {
        var roster = new[]
        {
            Ci("W1ABC", 0, name: "John", loc: "Springfield"),
            Ci("K9XYZ", 5, CheckInPriority.Emergency, traffic: true, comment: "needs ambulance"),
        };

        string text = NetLog.ToText(Info(), roster);

        Assert.Contains("NET CONTROL LOG", text);
        Assert.Contains("Tuesday Night ARES Net", text);
        Assert.Contains("KE4CON", text);
        Assert.Contains("3.923.000 MHz", text);
        Assert.Contains("2 checked in", text);
        Assert.Contains("1 EMERGENCY", text);
        Assert.Contains("W1ABC", text);
        Assert.Contains("K9XYZ", text);
        Assert.Contains("needs ambulance", text);
        Assert.Contains("Total stations: 2", text);
    }

    [Fact]
    public void ToCsv_QuotesCommasAndHasOneLinePerCheckIn()
    {
        var roster = new[]
        {
            Ci("W1ABC", 0, name: "John", loc: "Springfield, IL", comment: "say \"hi\""),
            Ci("K9XYZ", 5, CheckInPriority.Priority, traffic: true),
        };

        string csv = NetLog.ToCsv(Info(), roster);

        Assert.Contains("\"Springfield, IL\"", csv);  // comma forces quoting
        Assert.Contains("\"say \"\"hi\"\"\"", csv);    // embedded quotes doubled
        Assert.Contains("W1ABC", csv);
        Assert.Contains("K9XYZ", csv);
        Assert.Contains("Priority", csv);
        // header block + blank + column header + 2 rows
        var lines = csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Contains(lines, l => l.StartsWith("Time (UTC),Call,Priority"));
    }

    [Fact]
    public void FormatFrequency_GroupsAndHandlesUnset()
    {
        Assert.Equal("14.300.000 MHz", NetLog.FormatFrequency(14_300_000));
        Assert.Equal("(not set)", NetLog.FormatFrequency(0));
    }

    [Fact]
    public void PriorityLabel_CoversEveryValue()
    {
        Assert.Equal("Routine", NetLog.PriorityLabel(CheckInPriority.Routine));
        Assert.Equal("Welfare", NetLog.PriorityLabel(CheckInPriority.Welfare));
        Assert.Equal("Priority", NetLog.PriorityLabel(CheckInPriority.Priority));
        Assert.Equal("EMERGENCY", NetLog.PriorityLabel(CheckInPriority.Emergency));
    }
}
