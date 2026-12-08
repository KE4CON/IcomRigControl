using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class MacroScriptTests
{
    [Fact]
    public void Parse_SimpleProgram_ProducesNormalizedActions()
    {
        var r = MacroScript.Parse("FREQ 14.074\nmode usb\nPTT on\nWAIT 2\nPTT Off");
        Assert.True(r.Ok);
        var nodes = r.Program!.Nodes.Cast<ActionNode>().ToList();
        Assert.Equal(5, nodes.Count);
        Assert.Equal(MacroVerb.Freq, nodes[0].Verb);
        Assert.Equal("14074000", nodes[0].Argument);          // MHz → Hz, canonical
        Assert.Equal(MacroVerb.Mode, nodes[1].Verb);
        Assert.Equal("USB", nodes[1].Argument);                // upper-cased
        Assert.Equal("ON", nodes[2].Argument);
        Assert.Equal("2000", nodes[3].Argument);               // seconds → ms
        Assert.Equal("OFF", nodes[4].Argument);
    }

    [Fact]
    public void Parse_IgnoresBlankLinesAndComments()
    {
        var r = MacroScript.Parse("# a comment\n\nMODE CW   // trailing comment\n   \n// whole line\nPTT ON");
        Assert.True(r.Ok);
        Assert.Equal(2, r.Program!.Nodes.Count);
    }

    [Fact]
    public void Parse_RepeatBlock_NestsAndCounts()
    {
        var r = MacroScript.Parse("REPEAT 3\n  MODE CW\n  REPEAT 2\n    CW TEST\n  END\nEND");
        Assert.True(r.Ok);
        var outer = Assert.IsType<RepeatNode>(r.Program!.Nodes.Single());
        Assert.Equal(3, outer.Count);
        Assert.False(outer.Forever);
        Assert.Equal(2, outer.Children.Count);                 // MODE + inner REPEAT
        var inner = Assert.IsType<RepeatNode>(outer.Children[1]);
        Assert.Equal(2, inner.Count);
        Assert.Equal(MacroVerb.Cw, Assert.IsType<ActionNode>(inner.Children.Single()).Verb);
    }

    [Fact]
    public void Parse_RepeatForever_IsRecognized()
    {
        var r = MacroScript.Parse("REPEAT FOREVER\nLOG tick\nWAIT 1\nEND");
        Assert.True(r.Ok);
        var rep = Assert.IsType<RepeatNode>(r.Program!.Nodes.Single());
        Assert.True(rep.Forever);
    }

    [Theory]
    [InlineData("FROB 1", "Unknown command")]
    [InlineData("FREQ banana", "FREQ needs")]
    [InlineData("MODE XYZ", "MODE must be")]
    [InlineData("PTT maybe", "PTT must be ON or OFF")]
    [InlineData("WAIT soon", "WAIT needs")]
    [InlineData("FILTER 9", "FILTER must be")]
    [InlineData("REPEAT 0\nEND", "REPEAT needs")]
    [InlineData("MODE CW\nEND", "END without")]
    [InlineData("REPEAT 2\nMODE CW", "REPEAT without")]
    public void Parse_BadInput_ReportsError(string script, string expectedFragment)
    {
        var r = MacroScript.Parse(script);
        Assert.False(r.Ok);
        Assert.Contains(r.Errors, e => e.Message.Contains(expectedFragment));
    }

    [Fact]
    public void Parse_CwTooLong_IsRejected()
    {
        string longCw = new string('A', MacroScript.MaxCwLength + 1);
        Assert.False(MacroScript.Parse("CW " + longCw).Ok);
        Assert.True(MacroScript.Parse("CW " + new string('A', MacroScript.MaxCwLength)).Ok);
    }

    [Theory]
    [InlineData("2", 2000)]
    [InlineData("2s", 2000)]
    [InlineData("500ms", 500)]
    [InlineData("2.5s", 2500)]
    [InlineData("1500 ms", 1500)]
    public void TryParseWaitMs_ParsesUnits(string arg, int expectedMs)
    {
        Assert.True(MacroScript.TryParseWaitMs(arg, out int ms));
        Assert.Equal(expectedMs, ms);
    }

    [Fact]
    public void TryParseWaitMs_RejectsOverOneHour()
        => Assert.False(MacroScript.TryParseWaitMs("3601", out _));

    [Theory]
    [InlineData("14.074", 14074000)]
    [InlineData("14074000", 14074000)]
    [InlineData("14.074.000", 14074000)]
    public void TryParseFrequencyHz_IsUnambiguous(string arg, long expected)
    {
        Assert.True(MacroScript.TryParseFrequencyHz(arg, out long hz));
        Assert.Equal(expected, hz);
    }

    [Fact]
    public void Macro_RoundTripsThroughAppSettingsJson()
    {
        var settings = new AppSettings();
        settings.Macros.Add(new Macro("CQ 20m", "FREQ 14.074\nMODE USB", "F1"));
        string json = System.Text.Json.JsonSerializer.Serialize(settings);
        var back = System.Text.Json.JsonSerializer.Deserialize<AppSettings>(json)!;
        var m = Assert.Single(back.Macros);
        Assert.Equal("CQ 20m", m.Name);
        Assert.Equal("F1", m.FunctionKey);
        Assert.Contains("MODE USB", m.Script);
    }
}
