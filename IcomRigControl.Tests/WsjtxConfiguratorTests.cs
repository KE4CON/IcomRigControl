using System;
using System.Collections.Generic;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class WsjtxConfiguratorTests
{
    private const string Rig = WsjtxConfigurator.HamlibNetRigName;

    [Fact]
    public void ReplacesExistingRigAndPort_InConfigurationSection_LeavingEverythingElse()
    {
        string ini = string.Join("\n",
            "[Configuration]",
            "Rig=None",
            "CATNetworkPort=",
            "MyCall=KE4CON",
            "",
            "[Common]",
            "Rig=should-not-touch");

        string? result = WsjtxConfigurator.ApplyRigSettings(ini, Rig, "127.0.0.1:4532");

        Assert.NotNull(result);
        Assert.Contains($"Rig={Rig}", result);
        Assert.Contains("CATNetworkPort=127.0.0.1:4532", result);
        // The [Common] section's Rig line is outside [Configuration] and must be untouched.
        Assert.Contains("Rig=should-not-touch", result);
        Assert.Contains("MyCall=KE4CON", result);
        Assert.DoesNotContain("Rig=None", result);
    }

    [Fact]
    public void InsertsKeys_WhenMissingFromConfigurationSection()
    {
        string ini = string.Join("\n",
            "[Configuration]",
            "MyCall=KE4CON",
            "",
            "[LotW]",
            "Use=false");

        string? result = WsjtxConfigurator.ApplyRigSettings(ini, Rig, "127.0.0.1:4532");

        Assert.NotNull(result);
        var lines = result!.Replace("\r\n", "\n").Split('\n');
        int cfg = Array.IndexOf(lines, "[Configuration]");
        int rig = Array.IndexOf(lines, $"Rig={Rig}");
        int port = Array.IndexOf(lines, "CATNetworkPort=127.0.0.1:4532");
        int lotw = Array.IndexOf(lines, "[LotW]");
        // Both inserted inside the Configuration section (after its header, before [LotW]).
        Assert.True(rig > cfg && rig < lotw);
        Assert.True(port > cfg && port < lotw);
        Assert.Contains("MyCall=KE4CON", result);
    }

    [Fact]
    public void InsertsKeys_WhenConfigurationIsTheLastSectionWithNoContent()
    {
        string ini = "[Configuration]\n";
        string? result = WsjtxConfigurator.ApplyRigSettings(ini, Rig, "127.0.0.1:4532");
        Assert.NotNull(result);
        Assert.Contains($"Rig={Rig}", result);
        Assert.Contains("CATNetworkPort=127.0.0.1:4532", result);
    }

    [Fact]
    public void ReturnsNull_WhenNoConfigurationSection()
    {
        string ini = "[Common]\nMyCall=KE4CON\n";
        Assert.Null(WsjtxConfigurator.ApplyRigSettings(ini, Rig, "127.0.0.1:4532"));
    }

    [Fact]
    public void PreservesCrlfLineEndings()
    {
        string ini = "[Configuration]\r\nRig=None\r\nCATNetworkPort=\r\n";
        string? result = WsjtxConfigurator.ApplyRigSettings(ini, Rig, "127.0.0.1:4532");
        Assert.NotNull(result);
        Assert.Contains("\r\n", result);
        Assert.DoesNotContain("\n\n", result!.Replace("\r\n", "")); // no stray bare newlines introduced
        Assert.EndsWith("\r\n", result);
    }

    [Fact]
    public void IsIdempotent_RunningTwiceChangesNothingTheSecondTime()
    {
        string ini = "[Configuration]\nRig=None\nCATNetworkPort=\n";
        string once = WsjtxConfigurator.ApplyRigSettings(ini, Rig, "127.0.0.1:4532")!;
        string twice = WsjtxConfigurator.ApplyRigSettings(once, Rig, "127.0.0.1:4532")!;
        Assert.Equal(once, twice);
    }

    [Fact]
    public void DoesNotTouchPttMethodOrSplitModeVariantBlobs()
    {
        // These are @Variant(...) binary blobs in a real file; we must leave them alone.
        string ini = string.Join("\n",
            "[Configuration]",
            "Rig=None",
            @"PTTMethod=@Variant(\0\0\0\x7f...)",
            @"SplitMode=@Variant(\0\0\0\x7f...)",
            "");
        string? result = WsjtxConfigurator.ApplyRigSettings(ini, Rig, "127.0.0.1:4532");
        Assert.NotNull(result);
        Assert.Contains(@"PTTMethod=@Variant(\0\0\0\x7f...)", result);
        Assert.Contains(@"SplitMode=@Variant(\0\0\0\x7f...)", result);
    }
}

public class CompanionLauncherTests
{
    [Fact]
    public void FindExecutable_PrefersExistingUserOverride()
    {
        var candidates = new List<string> { @"C:\probe\wsjtx.exe" };
        string? r = CompanionLauncher.FindExecutable(@"C:\mine\wsjtx.exe", candidates,
            p => p == @"C:\mine\wsjtx.exe" || p == @"C:\probe\wsjtx.exe");
        Assert.Equal(@"C:\mine\wsjtx.exe", r);
    }

    [Fact]
    public void FindExecutable_FallsBackToFirstExistingCandidate_WhenNoOverride()
    {
        var candidates = new List<string> { @"C:\a\wsjtx.exe", @"C:\b\wsjtx.exe" };
        string? r = CompanionLauncher.FindExecutable(null, candidates, p => p == @"C:\b\wsjtx.exe");
        Assert.Equal(@"C:\b\wsjtx.exe", r);
    }

    [Fact]
    public void FindExecutable_IgnoresNonexistentOverride_AndUsesCandidate()
    {
        var candidates = new List<string> { @"C:\a\wsjtx.exe" };
        string? r = CompanionLauncher.FindExecutable(@"C:\gone\wsjtx.exe", candidates,
            p => p == @"C:\a\wsjtx.exe");
        Assert.Equal(@"C:\a\wsjtx.exe", r);
    }

    [Fact]
    public void FindExecutable_ReturnsNull_WhenNothingExists()
    {
        var candidates = new List<string> { @"C:\a\wsjtx.exe", @"C:\b\wsjtx.exe" };
        Assert.Null(CompanionLauncher.FindExecutable(null, candidates, _ => false));
    }

    [Theory]
    [InlineData(CompanionApp.Wsjtx, "WSJT-X")]
    [InlineData(CompanionApp.N1mm, "N1MM Logger+")]
    [InlineData(CompanionApp.Hrd, "Ham Radio Deluxe")]
    [InlineData(CompanionApp.AprsCommand, "APRS-Command")]
    [InlineData(CompanionApp.ActivationPlanner, "ActivationPlanner")]
    [InlineData(CompanionApp.Fldigi, "fldigi")]
    [InlineData(CompanionApp.Pat, "Pat (Winlink)")]
    [InlineData(CompanionApp.GridTracker, "GridTracker")]
    [InlineData(CompanionApp.JtAlert, "JTAlert")]
    [InlineData(CompanionApp.Js8Call, "JS8Call")]
    public void DisplayName_IsHumanReadable(CompanionApp app, string expected)
        => Assert.Equal(expected, CompanionLauncher.DisplayName(app));

    [Theory]
    [InlineData(CompanionApp.AprsCommand)]
    [InlineData(CompanionApp.ActivationPlanner)]
    [InlineData(CompanionApp.Fldigi)]
    [InlineData(CompanionApp.Pat)]
    [InlineData(CompanionApp.GridTracker)]
    [InlineData(CompanionApp.JtAlert)]
    [InlineData(CompanionApp.Js8Call)]
    public void EveryApp_HasDisplayProcessAndCandidates(CompanionApp app)
    {
        Assert.False(string.IsNullOrWhiteSpace(CompanionLauncher.DisplayName(app)));
        Assert.False(string.IsNullOrWhiteSpace(CompanionLauncher.ProcessName(app)));
        Assert.NotEmpty(CompanionLauncher.CandidatePaths(app));
    }

    [Fact]
    public void CandidatePaths_GroundedExecutableNames_ForOwnApps()
    {
        // The user's own apps' executables are grounded in their real projects.
        Assert.Contains(CompanionLauncher.CandidatePaths(CompanionApp.AprsCommand),
            p => p.EndsWith(@"\Aprs.Desktop.exe", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(CompanionLauncher.CandidatePaths(CompanionApp.ActivationPlanner),
            p => p.EndsWith(@"\ActivationPlanner.UI.exe", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void CandidatePaths_GroundedExecutableNames_ForWsjtxCompanions()
    {
        // GridTracker's current build is GridTracker2.exe; JTAlert is JTAlert.exe (HamApps).
        Assert.Contains(CompanionLauncher.CandidatePaths(CompanionApp.GridTracker),
            p => p.EndsWith(@"\GridTracker2.exe", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(CompanionLauncher.CandidatePaths(CompanionApp.JtAlert),
            p => p.EndsWith(@"\JTAlert.exe", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void CandidatePaths_GroundedExecutableName_ForJs8Call()
    {
        // JS8Call's executable is JS8Call.exe (grounded from the JS8Call build guide).
        Assert.Contains(CompanionLauncher.CandidatePaths(CompanionApp.Js8Call),
            p => p.EndsWith(@"\JS8Call.exe", StringComparison.OrdinalIgnoreCase));
    }
}
