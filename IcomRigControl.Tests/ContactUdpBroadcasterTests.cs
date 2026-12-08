using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Pure tests for the contactinfo packet builder. The frequency-unit tests are
/// the important ones: they lock in the N1MM spec's "units of 10 Hz" rule
/// (grounded against n1mmwp.hamdocs.com, including the spec's own 352519 example),
/// so a future change can't silently revert the frequency to plain Hz.
/// </summary>
public class ContactPacketBuilderTests
{
    private static QsoRecord Qso(double mhz = 14.074, string call = "W1AW", string mode = "USB") =>
        new(Callsign: call, FrequencyMHz: mhz, Band: "20M", Mode: mode,
            DateTimeUtc: new DateTime(2020, 1, 17, 16, 43, 38, DateTimeKind.Utc),
            RstSent: "599", RstReceived: "599");

    [Fact]
    public void Build_RootIsContactinfo_WithOurAppName()
    {
        string xml = ContactPacketBuilder.Build(Qso(), "KE4CON");
        Assert.Contains("<contactinfo>", xml);
        Assert.Contains("</contactinfo>", xml);
        Assert.Contains("<app>IcomRigControl</app>", xml);
    }

    [Fact]
    public void Build_FrequencyIsInTensOfHz_NotHz()
    {
        // 14.074 MHz = 14,074,000 Hz; N1MM's 10-Hz unit => 1,407,400.
        string xml = ContactPacketBuilder.Build(Qso(14.074), "KE4CON");
        Assert.Contains("<rxfreq>1407400</rxfreq>", xml);
        Assert.Contains("<txfreq>1407400</txfreq>", xml);
        Assert.DoesNotContain("14074000", xml); // must NOT be plain Hz
    }

    [Fact]
    public void Build_MatchesN1mmSpecExampleValue()
    {
        // The N1MM spec's own example shows rxfreq 352519 for a 3.52519 MHz contact.
        string xml = ContactPacketBuilder.Build(Qso(3.52519), "W2XYZ");
        Assert.Contains("<rxfreq>352519</rxfreq>", xml);
    }

    [Fact]
    public void Build_BandIsMegahertzText()
    {
        string xml = ContactPacketBuilder.Build(Qso(3.5), "KE4CON");
        Assert.Contains("<band>3.5</band>", xml);
    }

    [Fact]
    public void Build_TimestampIsUtcInSpecFormat()
    {
        string xml = ContactPacketBuilder.Build(Qso(), "KE4CON");
        Assert.Contains("<timestamp>2020-01-17 16:43:38</timestamp>", xml);
    }

    [Fact]
    public void Build_UppercasesCallAndMyCall()
    {
        string xml = ContactPacketBuilder.Build(Qso(call: "w1aw"), "ke4con");
        Assert.Contains("<call>W1AW</call>", xml);
        Assert.Contains("<mycall>KE4CON</mycall>", xml);
    }

    [Fact]
    public void Build_EscapesSpecialCharactersInFreeTextFields()
    {
        var qso = Qso() with { Notes = "RST 599 & up", Name = "Bob <the op>" };
        string xml = ContactPacketBuilder.Build(qso, "KE4CON");
        Assert.Contains("RST 599 &amp; up", xml);
        Assert.Contains("Bob &lt;the op&gt;", xml);
        // The ampersand must not appear raw (would be invalid XML).
        Assert.DoesNotContain("599 & up", xml);
    }

    [Fact]
    public void Build_IncludesGridAndStationName()
    {
        string xml = ContactPacketBuilder.Build(Qso(), "KE4CON", "EN61", "SHACK-PC");
        Assert.Contains("<gridsquare>EN61</gridsquare>", xml);
        Assert.Contains("<StationName>SHACK-PC</StationName>", xml);
    }
}

/// <summary>
/// The QsoLogged event + the UDP broadcaster. The echo-loop guard
/// (received/mirrored contacts must NOT re-fire the event) is the one that
/// prevents a feedback storm between two programs mirroring each other.
/// </summary>
[Collection("SerialIo")]
public class ContactUdpBroadcasterTests
{
    private static async Task<(Transceiver tx, QsoLogger log)> MakeLoggerAsync()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC7300);
        await tx.ConnectAsync();
        await tx.SetFrequencyAsync(14_074_000);
        await tx.SetModeAsync("USB");
        return (tx, new QsoLogger(tx));
    }

    [Fact]
    public async Task QsoLogged_FiresForLiveLogQso()
    {
        var (_, log) = await MakeLoggerAsync();
        QsoRecord? fired = null;
        log.QsoLogged += (_, q) => fired = q;

        log.LogQso("W1AW", "59", "59");

        Assert.NotNull(fired);
        Assert.Equal("W1AW", fired!.Callsign);
    }

    [Fact]
    public async Task QsoLogged_DoesNotFireForReceivedQso()
    {
        // A contact mirrored in from another program must not re-broadcast, or two
        // programs mirroring each other would loop forever.
        var (_, log) = await MakeLoggerAsync();
        int count = 0;
        log.QsoLogged += (_, _) => count++;

        log.LogReceivedQso(new QsoRecord("DX1ABC", 14.074, "20M", "USB", DateTime.UtcNow, "599", "599"));

        Assert.Equal(0, count);
    }

    [Fact]
    public async Task LoggingAQso_WhileRunning_SendsContactinfoToDestination()
    {
        var (_, log) = await MakeLoggerAsync();

        int freePort = GetFreeUdpPort();
        using var receiver = new UdpClient(freePort);
        var receiveTask = receiver.ReceiveAsync();

        var broadcaster = new ContactUdpBroadcaster(log, "KE4CON", "EN61", "SHACK-PC");
        broadcaster.AddDestination("127.0.0.1", freePort);
        broadcaster.Start();

        log.LogQso("W1AW", "599", "599");

        var completed = await Task.WhenAny(receiveTask, Task.Delay(3000));
        broadcaster.Stop();

        Assert.Same(receiveTask, completed);
        var result = await receiveTask;
        string xml = Encoding.UTF8.GetString(result.Buffer);
        Assert.Contains("<contactinfo>", xml);
        Assert.Contains("<call>W1AW</call>", xml);
        Assert.Contains("<mycall>KE4CON</mycall>", xml);
        Assert.Contains("<rxfreq>1407400</rxfreq>", xml);
    }

    [Fact]
    public async Task ReceivedQso_WhileRunning_DoesNotBroadcast()
    {
        var (_, log) = await MakeLoggerAsync();

        int freePort = GetFreeUdpPort();
        using var receiver = new UdpClient(freePort);
        var receiveTask = receiver.ReceiveAsync();

        var broadcaster = new ContactUdpBroadcaster(log, "KE4CON", "EN61", "SHACK-PC");
        broadcaster.AddDestination("127.0.0.1", freePort);
        broadcaster.Start();

        log.LogReceivedQso(new QsoRecord("DX1ABC", 14.074, "20M", "USB", DateTime.UtcNow, "599", "599"));

        var completed = await Task.WhenAny(receiveTask, Task.Delay(800));
        broadcaster.Stop();

        // Nothing should have been sent, so the receive must still be pending.
        Assert.NotSame(receiveTask, completed);
    }

    private static int GetFreeUdpPort()
    {
        using var socket = new UdpClient(0);
        return ((IPEndPoint)socket.Client.LocalEndPoint!).Port;
    }
}
