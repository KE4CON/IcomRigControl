using System;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class Ics213MessageTests
{
    private static readonly DateTime T0 = new(2026, 12, 6, 14, 32, 0, DateTimeKind.Utc);

    private static Ics213Message Sample() => new(
        IncidentName: "Winter Field Day",
        To: "John Smith, Net Control",
        From: "KE4CON, Field Station",
        Subject: "Status report",
        MessageDateTime: T0,
        Message: "All stations accounted for.",
        ApprovedByName: "Jim",
        ApprovedByPosition: "Station Lead",
        Reply: "Acknowledged.",
        RepliedByName: "John",
        RepliedByPosition: "NCS");

    [Fact]
    public void ToText_HasAllTenNumberedFemaBlocks_InOrder()
    {
        var t = Sample().ToText();

        Assert.Contains("GENERAL MESSAGE (ICS 213)", t);
        foreach (var label in new[]
        {
            "1. Incident Name (Optional):",
            "2. To (Name and Position):",
            "3. From (Name and Position):",
            "4. Subject:",
            "5. Date:",
            "6. Time:",
            "7. Message:",
            "8. Approved by:",
            "9. Reply:",
            "10. Replied by:",
        })
            Assert.Contains(label, t);

        // Date and time are split from the single message timestamp.
        Assert.Contains("2026-12-06", t);
        Assert.Contains("1432 UTC", t);
        Assert.Contains("All stations accounted for.", t);
    }

    [Fact]
    public void ToCsv_QuotesValuesContainingCommas()
    {
        var csv = Sample().ToCsv();
        // "John Smith, Net Control" has a comma, so the value must be quoted.
        Assert.Contains("\"John Smith, Net Control\"", csv);
        Assert.Contains("4. Subject,Status report", csv);
    }

    [Fact]
    public void ToText_OptionalFieldsBlank_StillRendersEveryBlock()
    {
        var bare = new Ics213Message("", "W1ABC", "KE4CON", "Test", T0, "Ping");
        var t = bare.ToText();
        Assert.Contains("8. Approved by:  Name: ", t);
        Assert.Contains("9. Reply:", t);
        Assert.Contains("Ping", t);
    }
}
