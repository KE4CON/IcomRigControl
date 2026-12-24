using System;
using System.IO;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// Part 6 of net logging: the net script read on screen (words only, never transmitted).
public class NetScriptTests
{
    private static NetScriptValues Values(string net = "Tuesday ARES", string ncs = "ke4con", long hz = 3_923_000,
        string mode = "lsb", int count = 7) =>
        new(net, ncs, hz, mode, count,
            UtcNow: new DateTime(2026, 12, 25, 1, 2, 0, DateTimeKind.Utc),
            LocalNow: new DateTime(2026, 12, 24, 20, 2, 0, DateTimeKind.Local));

    [Fact]
    public void Split_ABlankLineOrALineOfDashesStartsANewStep_AndEmptyStepsAreDropped()
    {
        var steps = NetScript.Split("  Welcome to the net.\r\nThis is a directed net.\r\n\r\n\r\nAny emergency traffic?\n---\nCheck-ins, please.\n\n   \n");
        Assert.Equal(new[] { "Welcome to the net.\nThis is a directed net.", "Any emergency traffic?", "Check-ins, please." }, steps);
        Assert.Empty(NetScript.Split(null));
        Assert.Empty(NetScript.Split(" \n\n --- \n"));
    }

    [Fact]
    public void Fill_ReplacesEveryFillIn_InAnyCase()
    {
        string text = NetScript.Fill("{NCS} for the {net} on {FREQ} {Mode}. {DATE}, {LOCAL}, {UTC}. {COUNT} check-ins.", Values());
        Assert.Equal("KE4CON for the Tuesday ARES on 3.923.000 MHz LSB. Thursday, December 24, 2026, 8:02 PM, 0102 UTC. 7 check-ins.", text);
    }

    [Fact]
    public void Fill_UnknownValuesBecomeReminders_AndUnknownBracesAreLeftAlone()
    {
        string text = NetScript.Fill("{NET} {NCS} {FREQ} {MODE} {WEATHER} {not a token}", Values(net: " ", ncs: "", hz: 0, mode: ""));
        Assert.Equal("[net name] [net control call] [frequency] [mode] {WEATHER} {not a token}", text);
    }

    [Fact]
    public void StepsFor_UsesTheSavedNetsScript_ElseThePreambleThenTheClosing()
    {
        Assert.Equal(new[] { "Saved one.", "Saved two." }, NetScript.StepsFor("Saved one.\n\nSaved two.", "Preamble.", "Closing."));
        Assert.Equal(new[] { "Open A.", "Open B.", "Close." }, NetScript.StepsFor("  ", "Open A.\n\nOpen B.", "Close."));
        Assert.Empty(NetScript.StepsFor("", "", null));
    }

    [Fact]
    public void Sample_HasSeveralSteps_AndUsesOnlyKnownFillIns()
    {
        var steps = NetScript.Split(NetScript.Sample);
        Assert.True(steps.Count >= 5);
        foreach (var step in steps)
            Assert.DoesNotContain("{", NetScript.Fill(step, Values()));
    }

    [Fact]
    public void SavedNetScript_SurvivesSaveAndLoad_AndAnOlderFileWithoutAScriptStillLoads()
    {
        string dir = Path.Combine(Path.GetTempPath(), "netscript-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new NetSessionStore(dir);
            var net = new NetSetup("Tuesday ARES", 3_923_000, "LSB", Script: "Step one {NET}.\n\nStep two.");
            Assert.Null(store.SaveSetups(new[] { net }));
            var (loaded, err) = store.LoadSetups();
            Assert.Null(err);
            Assert.Equal(net, Assert.Single(loaded));

            // A file saved before scripts existed (part 4) has no "Script" at all.
            File.WriteAllText(store.SetupsFile, "[{\"Name\":\"Old net\",\"FrequencyHz\":7200000,\"Mode\":\"LSB\"}]");
            (loaded, err) = store.LoadSetups();
            Assert.Null(err);
            Assert.Equal("", Assert.Single(loaded).Script);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch (IOException) { }
        }
    }
}
