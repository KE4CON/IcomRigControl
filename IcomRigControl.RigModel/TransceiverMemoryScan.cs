using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;

namespace IcomRigControl.RigModel;

/// <summary>
/// Group 3 of "control every radio feature Icom documents": memory channels and scan from the
/// main window. Memory select / write / copy to VFO / clear (08, 09, 0A, 0B), IC-705 memory
/// groups (08 A0), the IC-7300 family's scan edge channels P1 / P2 (08 01 00/01), every scan type
/// (0E 01 / 02 / 03 / 12 / 13 / 22 / 23, and 24 on the IC-705), select channels (0E B0 / B1 / B2)
/// and scan resume (0E D0 / D3). IC-705 CI-V reference p.3; IC-7300MK2 reference p.4-5; IC-7300
/// full manual command table. None of these key the radio.
/// </summary>
public partial class Transceiver
{
    /// The IC-705 keeps memories in groups (08 A0) and numbers channels 00-99.
    public bool HasMemoryGroups => Model == RadioModel.IC705;

    /// The IC-7300 and IC-7300MK2 have the scan edge channels P1 and P2 (08 01 00 / 01 01).
    public bool HasScanEdgeChannels => Model != RadioModel.IC705;

    /// The lowest memory channel number: 00 on the IC-705, 01 on the IC-7300 family.
    public int FirstMemoryChannel => Model == RadioModel.IC705 ? 0 : 1;

    /// The scan types this radio lists, in the order the radio's references give them.
    public IReadOnlyList<byte> ScanTypes
    {
        get
        {
            var types = new List<byte>
            {
                CivCommands.ScanStart, CivCommands.ScanProgrammed, CivCommands.ScanFineProgrammed,
                CivCommands.ScanDeltaF, CivCommands.ScanFineDeltaF,
                CivCommands.ScanMemory, CivCommands.ScanSelectMemory,
            };
            if (Model == RadioModel.IC705) types.Add(CivCommands.ScanModeSelect);
            return types;
        }
    }

    /// The scan-resume setting last sent (the radio has no read for it), or null if not yet sent.
    public bool? ScanResumeOn { get; private set; }

    /// Start one scan type. A type this radio does not list is not sent.
    public Task StartScanTypeAsync(byte scanSub, CancellationToken ct = default) =>
        ScanTypes.Contains(scanSub) ? _transport.WriteAsync(_builder.StartScan(scanSub), ct) : Task.CompletedTask;

    /// Set the ∂F scan span (0E A1-A7) without starting a scan.
    public Task SetDeltaFSpanAsync(int spanIndex, CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.SetDeltaFScanSpan(spanIndex), ct);

    /// Scan resume on (close & delay) or off.
    public async Task SetScanResumeAsync(bool on, CancellationToken ct = default)
    {
        await _transport.WriteAsync(_builder.SetScanResume(on), ct);
        ScanResumeOn = on;
    }

    /// Go to a memory channel (switches the radio to Memory mode). Out-of-range numbers are not sent.
    public Task SelectMemoryAsync(int channel, CancellationToken ct = default) =>
        channel < FirstMemoryChannel || channel > 99
            ? Task.CompletedTask
            : _transport.WriteAsync(_builder.SelectMemoryChannel(channel), ct);

    /// Select an IC-705 memory group, 0-99 (100 = the call channels). IC-705 only.
    public Task SelectMemoryGroupAsync(int group, CancellationToken ct = default) =>
        !HasMemoryGroups || group < 0 || group > 100
            ? Task.CompletedTask
            : _transport.WriteAsync(_builder.SelectMemoryGroup(group), ct);

    /// Go to a scan edge channel, P1 or P2. IC-7300 and IC-7300MK2 only.
    public Task SelectScanEdgeAsync(int p, CancellationToken ct = default) =>
        !HasScanEdgeChannels || p is not (1 or 2)
            ? Task.CompletedTask
            : _transport.WriteAsync(_builder.SelectScanEdgeChannel(p), ct);

    /// Store what the radio shows into the selected memory channel. Overwrites that channel.
    public Task WriteMemoryAsync(CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.WriteMemory(), ct);

    /// Copy the selected memory channel to the VFO.
    public Task MemoryToVfoAsync(CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.MemoryToVfo(), ct);

    /// Clear the selected memory channel. The radio refuses P1 and P2.
    public Task ClearMemoryAsync(CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.ClearMemory(), ct);

    /// Make the selected memory channel a select channel: 0 = none, 1-3 = SEL1-SEL3.
    public Task SetSelectChannelAsync(int sel, CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.SetSelectChannel(sel), ct);

    /// Which select channels a select memory scan covers: 0 = ALL, 1-3 = SEL1-SEL3.
    public Task SetSelectScanGroupAsync(int group, CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.SetSelectScanGroup(group), ct);
}
