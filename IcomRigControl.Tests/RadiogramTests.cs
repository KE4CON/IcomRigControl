using System;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class RadiogramTests
{
    private static Radiogram Msg(
        int number = 207,
        RadiogramPrecedence pri = RadiogramPrecedence.Routine,
        string station = "w1aw",
        string place = "Newington CT",
        string date = "DEC 6",
        string toBlock = "Jane Doe\n123 Main St\nSpringfield IL 62701\n217 555 0100",
        string text = "HAPPY BIRTHDAY AND BEST WISHES FOR MANY MORE TO COME",
        string signature = "Bob W9XYZ",
        string hx = "",
        string time = "",
        bool test = false,
        bool arl = false) =>
        new(number, pri, station, place, date, toBlock, text, signature, hx, time, test, arl);

    [Fact]
    public void PrecedenceCode_UsesLetters_AndSpellsOutEmergency()
    {
        Assert.Equal("R", NtsRadiogram.PrecedenceCode(RadiogramPrecedence.Routine));
        Assert.Equal("W", NtsRadiogram.PrecedenceCode(RadiogramPrecedence.Welfare));
        Assert.Equal("P", NtsRadiogram.PrecedenceCode(RadiogramPrecedence.Priority));
        Assert.Equal("EMERGENCY", NtsRadiogram.PrecedenceCode(RadiogramPrecedence.Emergency));
    }

    [Fact]
    public void CountCheck_CountsWhitespaceGroups()
    {
        Assert.Equal(0, NtsRadiogram.CountCheck(""));
        Assert.Equal(0, NtsRadiogram.CountCheck("   "));
        Assert.Equal(1, NtsRadiogram.CountCheck("HELLO"));
        // "HAPPY BIRTHDAY AND BEST WISHES FOR MANY MORE TO COME" = 10 words
        Assert.Equal(10, NtsRadiogram.CountCheck("HAPPY BIRTHDAY AND BEST WISHES FOR MANY MORE TO COME"));
        // extra spacing / newlines don't inflate the count
        Assert.Equal(3, NtsRadiogram.CountCheck("  ONE   TWO \n THREE "));
    }

    [Fact]
    public void CheckString_PrefixesArlWhenNumberedMessageUsed()
    {
        var plain = Msg(text: "ONE TWO THREE FOUR FIVE");
        Assert.Equal("5", NtsRadiogram.CheckString(plain));

        var arl = Msg(text: "ARL FIFTY", arl: true);
        Assert.Equal("ARL 2", NtsRadiogram.CheckString(arl));
    }

    [Fact]
    public void Preamble_HasFieldsInArrlOrder()
    {
        var r = Msg(number: 207, pri: RadiogramPrecedence.Routine, hx: "hxg",
            station: "w1aw", place: "Newington CT", date: "DEC 6",
            text: "ONE TWO THREE FOUR FIVE");

        string p = NtsRadiogram.Preamble(r);

        // NR 207 R HXG W1AW 5 NEWINGTON CT DEC 6
        Assert.Equal("NR 207 R HXG W1AW 5 NEWINGTON CT DEC 6", p);
    }

    [Fact]
    public void Preamble_OmitsOptionalBlanks_AndKeepsTimeFiled()
    {
        var r = Msg(hx: "", time: "1830Z", text: "ONE TWO THREE");
        string p = NtsRadiogram.Preamble(r);
        Assert.Equal("NR 207 R W1AW 3 NEWINGTON CT 1830Z DEC 6", p);
    }

    [Fact]
    public void Preamble_InsertsTestPrefixBeforePrecedence_ForExerciseTraffic()
    {
        var r = Msg(pri: RadiogramPrecedence.Routine, test: true, text: "ONE TWO");
        string p = NtsRadiogram.Preamble(r);
        Assert.StartsWith("NR 207 TEST R W1AW", p);
    }

    [Fact]
    public void Preamble_EmergencyIsSpelledOut()
    {
        var r = Msg(pri: RadiogramPrecedence.Emergency, text: "ONE");
        Assert.Contains(" EMERGENCY ", NtsRadiogram.Preamble(r));
    }

    [Fact]
    public void ToText_ShowsPreambleToTextAndSignature_WithComputedCheck()
    {
        var r = Msg();
        string t = NtsRadiogram.ToText(r);

        Assert.Contains("RADIOGRAM", t);
        Assert.Contains("NR 207 R W1AW 10 NEWINGTON CT DEC 6", t);
        Assert.Contains("Jane Doe", t);
        Assert.Contains("TEXT (check 10)", t);
        Assert.Contains("HAPPY BIRTHDAY", t);
        Assert.Contains("Bob W9XYZ", t);
    }

    [Fact]
    public void ToTransmit_SeparatesPartsWithBt_EndsWithAr()
    {
        var r = Msg(text: "ONE TWO THREE");
        string t = NtsRadiogram.ToTransmit(r).Replace("\r\n", "\n");

        Assert.StartsWith("NR 207 R W1AW 3 NEWINGTON CT DEC 6\n", t);
        Assert.Equal(3, CountOccurrences(t, "\nBT\n"));  // preamble|address, address|text, text|signature
        Assert.EndsWith("AR\n", t);
    }

    private static int CountOccurrences(string haystack, string needle)
    {
        int count = 0, i = 0;
        while ((i = haystack.IndexOf(needle, i, StringComparison.Ordinal)) >= 0) { count++; i += needle.Length; }
        return count;
    }

    [Fact]
    public void Describe_SummarizesNumberPrecedenceAddresseeCheckStatus()
    {
        var r = Msg(number: 5, pri: RadiogramPrecedence.Priority, text: "ONE TWO", arl: false) with { Status = "Sent" };
        string d = NtsRadiogram.Describe(r);
        Assert.Contains("NR 5 P", d);
        Assert.Contains("to Jane Doe", d);
        Assert.Contains("check 2", d);
        Assert.Contains("Sent", d);
    }
}
