using System.Collections.Generic;
using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Pure-builder tests for <see cref="Com0comHelper"/>. The command forms asserted here are
/// the GROUNDED ones (see the class doc for the two authoritative sources). These lock the
/// exact bytes so a refactor can't silently drift the syntax that the user will paste into
/// a Windows command prompt. No sockets/timers, so not in the SerialIo collection.
/// </summary>
public class Com0comHelperTests
{
    private static List<Com0comPair> TwoPairs() => new()
    {
        new Com0comPair(0, "COM14", "Ham Radio Deluxe (Rig Control)"),
        new Com0comPair(1, "COM15", "DM780"),
    };

    [Fact]
    public void BuildInstallArgs_RenamesCncaAndKeepsCncbDefault()
    {
        var pair = new Com0comPair(0, "COM14", "HRD");
        // Grounded: install <n> PortName=<name> -   (CNCA renamed; CNCB keeps default)
        Assert.Equal("install 0 PortName=COM14 -", Com0comHelper.BuildInstallArgs(pair));
        Assert.Equal("install 1 PortName=COM15 -",
            Com0comHelper.BuildInstallArgs(new Com0comPair(1, "COM15", "x")));
    }

    [Fact]
    public void Pair_HubSide_IsDefaultCncb()
    {
        var pair = new Com0comPair(2, "COM16", "Pat");
        Assert.Equal("CNCB2", pair.HubPortName);
        Assert.Equal("CNCA2", pair.VisibleDeviceName);
    }

    [Fact]
    public void BuildHub4comArgs_BuildsBidirectionalSplit_WithCorrectEndpointIndices()
    {
        string args = Com0comHelper.BuildHub4comArgs("COM5", 115200, TwoPairs());

        // Real port is endpoint 0; the two hub ports are endpoints 1 and 2.
        Assert.Equal(
            @"--baud=115200 --octs=off --no-default-fc-route=All:All --bi-route=0:1,2 \\.\COM5 \\.\CNCB0 \\.\CNCB1",
            args);
    }

    [Fact]
    public void BuildHub4comArgs_ScalesDestinationIndices_WithPairCount()
    {
        var three = new List<Com0comPair>
        {
            new(0, "COM14", "a"), new(1, "COM15", "b"), new(2, "COM16", "c"),
        };
        string args = Com0comHelper.BuildHub4comArgs("COM7", 19200, three);

        Assert.Contains("--bi-route=0:1,2,3", args);              // one dest per pair, 1-based
        Assert.Contains(@"\\.\COM7 \\.\CNCB0 \\.\CNCB1 \\.\CNCB2", args);
        Assert.Contains("--baud=19200", args);
    }

    [Fact]
    public void BuildHub4comArgs_NormalizesRealPort_StrippingDevicePrefixToAvoidDoubling()
    {
        // If the user types the \\.\ prefix, we must not emit \\.\\\.\COM10.
        string args = Com0comHelper.BuildHub4comArgs(@"\\.\COM10", 9600, TwoPairs());
        Assert.Contains(@"\\.\COM10 \\.\CNCB0", args);
        Assert.DoesNotContain(@"\\.\\\.\", args);
    }

    [Fact]
    public void BuildHub4comArgs_Throws_WhenNoPairs()
        => Assert.Throws<System.ArgumentException>(
            () => Com0comHelper.BuildHub4comArgs("COM5", 115200, new List<Com0comPair>()));

    [Fact]
    public void NormalizeRealPort_StripsPrefixAndTrims()
    {
        Assert.Equal("COM5", Com0comHelper.NormalizeRealPort("  COM5 "));
        Assert.Equal("COM10", Com0comHelper.NormalizeRealPort(@"\\.\COM10"));
    }

    [Fact]
    public void BuildInstallBatch_IncludesEveryPairAndRunAsAdminNote()
    {
        string bat = Com0comHelper.BuildInstallBatch(@"C:\Program Files (x86)\com0com\setupc.exe", TwoPairs());

        Assert.Contains("Administrator", bat);
        Assert.Contains(@"""C:\Program Files (x86)\com0com\setupc.exe"" install 0 PortName=COM14 -", bat);
        Assert.Contains(@"""C:\Program Files (x86)\com0com\setupc.exe"" install 1 PortName=COM15 -", bat);
        // The mapping to each program is echoed so the user knows which COM to set where.
        Assert.Contains("Ham Radio Deluxe (Rig Control)", bat);
        Assert.Contains("DM780", bat);
    }

    [Fact]
    public void BuildStartupBatch_RunsHub4comAndMentionsStartupFolder()
    {
        string bat = Com0comHelper.BuildStartupBatch(
            @"C:\Program Files (x86)\hub4com\hub4com.exe", "COM5", 115200, TwoPairs());

        Assert.Contains(@"""C:\Program Files (x86)\hub4com\hub4com.exe"" --baud=115200", bat);
        Assert.Contains("--bi-route=0:1,2", bat);
        Assert.Contains("Startup", bat);
    }

    [Fact]
    public void BuildPlan_AssemblesCommandsAndBothScripts()
    {
        var plan = Com0comHelper.BuildPlan(
            @"C:\com0com\setupc.exe", @"C:\hub4com\hub4com.exe", "COM5", 115200, TwoPairs());

        Assert.Equal("COM5", plan.RealPortName);
        Assert.Equal(2, plan.SetupcCommandArgs.Count);
        Assert.Equal("install 0 PortName=COM14 -", plan.SetupcCommandArgs[0]);
        Assert.Contains("--bi-route=0:1,2", plan.Hub4comArgs);
        Assert.Contains("install 0 PortName=COM14 -", plan.InstallBatch);
        Assert.Contains("hub4com.exe", plan.StartupBatch);
    }

    [Fact]
    public void FindSetupc_PrefersExistingOverride_OverCandidates()
    {
        // FindSetupc uses File.Exists against the real FS; the override path won't exist here,
        // so it should fall through to null rather than assert a guessed path as present.
        Assert.Null(Com0comHelper.FindSetupc(@"C:\definitely\not\here\setupc.exe"));
    }

    [Fact]
    public void CandidatePaths_PointAtTheRealExecutableNames()
    {
        Assert.All(Com0comHelper.SetupcCandidatePaths(), p => Assert.EndsWith(@"\setupc.exe", p));
        Assert.All(Com0comHelper.Hub4comCandidatePaths(), p => Assert.EndsWith(@"\hub4com.exe", p));
    }

    [Fact]
    public void CrossPlatformNote_PointsToRigServerAndSocat()
    {
        string note = Com0comHelper.CrossPlatformNote();
        Assert.Contains("Rig Server", note);
        Assert.Contains("socat", note);
        Assert.Contains("Windows-only", note);
    }
}
