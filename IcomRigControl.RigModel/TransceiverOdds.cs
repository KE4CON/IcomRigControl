using System;
using System.Threading;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;

namespace IcomRigControl.RigModel;

/// <summary>The radio's answer to "did your internet-time fetch work?" (1A 08).</summary>
public enum RadioNtpResult { Accessing, Succeeded, Failed }

/// <summary>
/// Group 7 of "control every radio feature Icom documents": the radio's voice announcements
/// (13, all three radios), its own internet-time fetch (1A 07 / 1A 08, IC-705 and IC-7300MK2) and
/// the MK2's CI-V Output for ANT (1C 04). None of these key the radio.
/// </summary>
public partial class Transceiver
{
    /// The IC-705 and IC-7300MK2 can fetch the time from the internet themselves.
    public bool HasRadioNtp => Model is RadioModel.IC705 or RadioModel.IC7300MK2;

    /// CI-V Output (for ANT) exists on the IC-7300MK2 only.
    public bool HasCivOutputForAnt => Model == RadioModel.IC7300MK2;

    public RadioNtpResult? LastRadioNtpResult { get; private set; }
    public bool? CivOutputForAntOn { get; private set; }

    public event EventHandler<RadioNtpResult>? RadioNtpResultChanged;
    public event EventHandler<bool>? CivOutputForAntChanged;

    /// Ask the radio to speak: <see cref="CivCommands.AnnounceAll"/>, AnnounceFreqS or AnnounceMode.
    public Task AnnounceAsync(byte what, CancellationToken ct = default) =>
        what > CivCommands.AnnounceMode ? Task.CompletedTask : _transport.WriteAsync(_builder.Announce(what), ct);

    /// Ask the radio to fetch the time from its internet time server now (1A 07 01), or stop (00).
    public async Task<bool> SetRadioNtpAccessAsync(bool start, CancellationToken ct = default)
    {
        if (!HasRadioNtp) return false;
        await _transport.WriteAsync(_builder.SetNtpAccess(start), ct);
        return true;
    }

    public Task ReadRadioNtpResultAsync(CancellationToken ct = default) =>
        HasRadioNtp ? _transport.WriteAsync(_builder.ReadNtpResult(), ct) : Task.CompletedTask;

    public async Task SetCivOutputForAntAsync(bool on, CancellationToken ct = default)
    {
        if (!HasCivOutputForAnt) return;
        await _transport.WriteAsync(_builder.SetCivOutputForAnt(on), ct);
        CivOutputForAntOn = on;
        CivOutputForAntChanged?.Invoke(this, on);
    }

    public Task ReadCivOutputForAntAsync(CancellationToken ct = default) =>
        HasCivOutputForAnt ? _transport.WriteAsync(_builder.ReadCivOutputForAnt(), ct) : Task.CompletedTask;

    /// Handle a reply for a group-7 setting. Returns true when it was one.
    private bool ApplyOddsFrame(CivFrame frame)
    {
        if (frame.Data.Length < 1) return false;
        if (frame.Command == CivCommands.MemorySetMenu && frame.SubCommand == CivCommands.NtpResultSub && HasRadioNtp)
        {
            var r = frame.Data[0] switch
            {
                CivCommands.NtpSucceeded => RadioNtpResult.Succeeded,
                CivCommands.NtpFailed => RadioNtpResult.Failed,
                _ => RadioNtpResult.Accessing,
            };
            LastRadioNtpResult = r;
            RadioNtpResultChanged?.Invoke(this, r);
            return true;
        }
        if (frame.Command == CivCommands.PttTunerStatus && frame.SubCommand == CivCommands.CivOutputAntSub && HasCivOutputForAnt)
        {
            CivOutputForAntOn = frame.Data[0] == CivCommands.FuncOn;
            CivOutputForAntChanged?.Invoke(this, CivOutputForAntOn.Value);
            return true;
        }
        return false;
    }
}
