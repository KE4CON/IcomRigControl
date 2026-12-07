using System.Collections.Generic;
using System.Net.Http;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Pure tests for the Winlink transport policy: preference order, Windows-only gating,
/// explicit fallback stepping, prerequisite readiness, and the VARA sound-card rule.
/// </summary>
public class WinlinkTransportsTests
{
    [Fact]
    public void Available_OnWindows_IsFullPreferenceOrder()
    {
        var a = WinlinkTransports.Available(isWindows: true);
        Assert.Equal(new[]
        {
            WinlinkTransport.Pactor, WinlinkTransport.VaraHf, WinlinkTransport.VaraFm, WinlinkTransport.Telnet
        }, a);
    }

    [Fact]
    public void Available_OffWindows_DropsVara()
    {
        var a = WinlinkTransports.Available(isWindows: false);
        Assert.Equal(new[] { WinlinkTransport.Pactor, WinlinkTransport.Telnet }, a);
        Assert.DoesNotContain(WinlinkTransport.VaraHf, a);
        Assert.DoesNotContain(WinlinkTransport.VaraFm, a);
    }

    [Fact]
    public void Next_OnWindows_StepsDownAndWraps()
    {
        Assert.Equal(WinlinkTransport.VaraHf, WinlinkTransports.Next(WinlinkTransport.Pactor, true));
        Assert.Equal(WinlinkTransport.VaraFm, WinlinkTransports.Next(WinlinkTransport.VaraHf, true));
        Assert.Equal(WinlinkTransport.Telnet, WinlinkTransports.Next(WinlinkTransport.VaraFm, true));
        Assert.Equal(WinlinkTransport.Pactor, WinlinkTransports.Next(WinlinkTransport.Telnet, true)); // wrap
    }

    [Fact]
    public void Next_OffWindows_SkipsVaraEntirely()
    {
        Assert.Equal(WinlinkTransport.Telnet, WinlinkTransports.Next(WinlinkTransport.Pactor, false));
        Assert.Equal(WinlinkTransport.Pactor, WinlinkTransports.Next(WinlinkTransport.Telnet, false)); // wrap
    }

    [Fact]
    public void Next_FromUnavailableCurrent_StartsAtTop()
    {
        // VARA selected, then the app moved to Linux: VARA isn't in the list, so start over at Pactor.
        Assert.Equal(WinlinkTransport.Pactor, WinlinkTransports.Next(WinlinkTransport.VaraHf, false));
    }

    [Fact]
    public void CheckReadiness_VaraOffWindows_NotReady()
    {
        var r = WinlinkTransports.CheckReadiness(WinlinkTransport.VaraHf, isWindows: false, new TransportPrerequisites(VaraRunning: true));
        Assert.False(r.Ready);
        Assert.Contains("Windows", r.Message);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void CheckReadiness_Pactor_FollowsScsPortPresence(bool portPresent, bool ready)
    {
        var r = WinlinkTransports.CheckReadiness(WinlinkTransport.Pactor, true, new TransportPrerequisites(ScsSerialPortPresent: portPresent));
        Assert.Equal(ready, r.Ready);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void CheckReadiness_Vara_FollowsVaraRunning(bool running, bool ready)
    {
        var r = WinlinkTransports.CheckReadiness(WinlinkTransport.VaraHf, true, new TransportPrerequisites(VaraRunning: running));
        Assert.Equal(ready, r.Ready);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void CheckReadiness_Telnet_FollowsInternet(bool net, bool ready)
    {
        var r = WinlinkTransports.CheckReadiness(WinlinkTransport.Telnet, true, new TransportPrerequisites(InternetReachable: net));
        Assert.Equal(ready, r.Ready);
    }

    [Theory]
    [InlineData(WinlinkTransport.VaraHf, true, true)]
    [InlineData(WinlinkTransport.VaraFm, true, true)]
    [InlineData(WinlinkTransport.VaraHf, false, false)]  // not connected → no release
    [InlineData(WinlinkTransport.Pactor, true, false)]   // Pactor never uses the sound card
    [InlineData(WinlinkTransport.Telnet, true, false)]   // Telnet never uses the sound card
    public void ShouldReleaseSoundCard_OnlyWhileVaraConnected(WinlinkTransport t, bool connected, bool expected)
    {
        Assert.Equal(expected, WinlinkTransports.ShouldReleaseSoundCard(t, connected));
    }
}

/// <summary>
/// The service-level sound-card arbitration: NotifyStatus / SelectedTransport raise
/// SoundCardInUseChanged only on real transitions. Pure (no process/socket), so no
/// SerialIo tag needed.
/// </summary>
public class WinlinkSoundCardArbitrationTests
{
    private static WinlinkService NewService(out List<bool> events)
    {
        var svc = new WinlinkService(new HttpClient(), "localhost:8080");
        var captured = new List<bool>();
        svc.SoundCardInUseChanged += b => captured.Add(b);
        events = captured;
        return svc;
    }

    [Fact]
    public void VaraConnectThenDisconnect_RaisesReleaseThenResume_Once()
    {
        var svc = NewService(out var events);
        svc.SelectedTransport = WinlinkTransport.VaraHf;

        svc.NotifyStatus(new PatStatus(true, false, "CMS", 1, 0, "h"));   // connected → release
        svc.NotifyStatus(new PatStatus(true, false, "CMS", 1, 0, "h"));   // still connected → no new event
        svc.NotifyStatus(new PatStatus(false, false, "", 1, 0, "h"));     // disconnected → resume

        Assert.Equal(new[] { true, false }, events);
        Assert.False(svc.SoundCardInUse);
    }

    [Fact]
    public void Pactor_NeverReleases_EvenWhenConnected()
    {
        var svc = NewService(out var events);
        svc.SelectedTransport = WinlinkTransport.Pactor;
        svc.NotifyStatus(new PatStatus(true, false, "CMS", 1, 0, "h"));
        Assert.Empty(events);
        Assert.False(svc.SoundCardInUse);
    }

    [Fact]
    public void SwitchingToVaraWhileConnected_ReleasesImmediately()
    {
        var svc = NewService(out var events);
        svc.SelectedTransport = WinlinkTransport.Pactor;
        svc.NotifyStatus(new PatStatus(true, false, "CMS", 1, 0, "h")); // connected on Pactor — no release
        Assert.Empty(events);

        svc.SelectedTransport = WinlinkTransport.VaraHf;               // now VARA, still connected → release now
        Assert.Equal(new[] { true }, events);
        Assert.True(svc.SoundCardInUse);
    }

    [Fact]
    public void NullStatus_IsTreatedAsDisconnected()
    {
        var svc = NewService(out var events);
        svc.SelectedTransport = WinlinkTransport.VaraFm;
        svc.NotifyStatus(new PatStatus(true, false, "CMS", 1, 0, "h")); // release
        svc.NotifyStatus(null);                                        // Pat vanished → resume
        Assert.Equal(new[] { true, false }, events);
    }
}
