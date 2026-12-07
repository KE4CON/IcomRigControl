using System.Threading.Tasks;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using Xunit;

namespace IcomRigControl.Tests;

/// Tests for the IC-705 power-source readout: the request frame (command 1A 0B) and the
/// Transceiver's parsing of the radio's reply into PowerSource + the PowerSourceChanged
/// event. The 1A 0B command and its 00=external / 01=battery values are grounded on the
/// IC-705 CI-V Reference (Cmd 1A, Sub 0B), not assumed.
[Collection("SerialIo")]
public class BatteryTelemetryTests
{
    [Fact]
    public void ReadPowerSource_BuildsCommand1A0BWithNoData()
    {
        // FE FE A4 E0 1A 0B FD  (ask the IC-705 which power source it's on)
        var frame = new CivFrameBuilder(CivCommands.Addr705).ReadPowerSource();
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0xA4, 0xE0, 0x1A, 0x0B, 0xFD }, frame);
    }

    [Fact]
    public async Task PowerSourceReply_Battery_SetsStateAndRaisesEvent()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC705);
        await tx.ConnectAsync();

        PowerSource? raised = null;
        tx.PowerSourceChanged += (_, e) => raised = e;

        // Radio (A4) -> controller (E0): 1A 0B 01 = running on the battery pack.
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0xA4, 0x1A, 0x0B, 0x01, 0xFD });
        await Task.Delay(50);

        Assert.Equal(PowerSource.Battery, tx.PowerSource);
        Assert.Equal(PowerSource.Battery, raised);
    }

    [Fact]
    public async Task PowerSourceReply_External_SetsExternal()
    {
        var transport = new FakeCivTransport();
        var tx = new Transceiver(transport, RadioModel.IC705);
        await tx.ConnectAsync();

        // 1A 0B 00 = running on an external power supply.
        transport.SimulateIncoming(new byte[] { 0xFE, 0xFE, 0xE0, 0xA4, 0x1A, 0x0B, 0x00, 0xFD });
        await Task.Delay(50);

        Assert.Equal(PowerSource.External, tx.PowerSource);
    }

    [Fact]
    public void PowerSource_StartsUnknown()
    {
        var tx = new Transceiver(new FakeCivTransport(), RadioModel.IC705);
        Assert.Equal(PowerSource.Unknown, tx.PowerSource);
    }
}
