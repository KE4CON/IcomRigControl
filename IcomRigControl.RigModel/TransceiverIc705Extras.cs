using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;

namespace IcomRigControl.RigModel;

/// <summary>
/// Group 6 of "control every radio feature Icom documents": the IC-705-only settings that are
/// not command-16 functions: the DV CSQL code (1B 07), Share Pictures (1A 0A) and the DV Set
/// items (22 02-05). (DSQL/CSQL 16 5B and the tone squelch type 16 5D go through the normal
/// SetFunctionAsync.) None of these key the radio. Every method does nothing on the IC-7300 and
/// IC-7300MK2, which have none of these commands.
/// </summary>
public partial class Transceiver
{
    private readonly Dictionary<Ic705Setting, byte> _ic705Settings = new();

    /// True on the IC-705, the only one of the three radios with these commands.
    public bool HasIc705Extras => Model == RadioModel.IC705;

    /// The IC-705 settings read back from the radio (or last sent).
    public IReadOnlyDictionary<Ic705Setting, byte> Ic705SettingValues => _ic705Settings;

    /// The DV CSQL code 00-99 (1B 07), once read or sent.
    public int? CsqlCode { get; private set; }

    public event EventHandler<(Ic705Setting Setting, byte Value)>? Ic705SettingChanged;
    public event EventHandler<int>? CsqlCodeChanged;

    public async Task SetIc705SettingAsync(Ic705Setting setting, byte value, CancellationToken ct = default)
    {
        if (!HasIc705Extras) return;
        await _transport.WriteAsync(_builder.SetIc705Setting(setting, value), ct);
        _ic705Settings[setting] = value;
        Ic705SettingChanged?.Invoke(this, (setting, value));
    }

    public Task ReadIc705SettingAsync(Ic705Setting setting, CancellationToken ct = default) =>
        HasIc705Extras ? _transport.WriteAsync(_builder.ReadIc705Setting(setting), ct) : Task.CompletedTask;

    /// Set the DV CSQL code (00-99). Returns false (and sends nothing) for a code out of range
    /// or on a radio other than the IC-705.
    public async Task<bool> SetCsqlCodeAsync(int code, CancellationToken ct = default)
    {
        if (!HasIc705Extras || code is < 0 or > 99) return false;
        await _transport.WriteAsync(_builder.SetCsqlCode(code), ct);
        CsqlCode = code;
        CsqlCodeChanged?.Invoke(this, code);
        return true;
    }

    public Task ReadCsqlCodeAsync(CancellationToken ct = default) =>
        HasIc705Extras ? _transport.WriteAsync(_builder.ReadCsqlCode(), ct) : Task.CompletedTask;

    /// Read every group-6 setting once (from RefreshExtraControlsAsync, IC-705 only).
    private async Task RefreshIc705ExtrasAsync(CancellationToken ct)
    {
        if (!HasIc705Extras) return;
        foreach (var sub in new[] { CivCommands.FuncDigitalSquelch, CivCommands.FuncToneSquelchType })
        {
            await ReadFunctionAsync(sub, ct);
            await Task.Delay(20, ct);
        }
        await ReadCsqlCodeAsync(ct);
        foreach (var s in Ic705Settings.All)
        {
            await Task.Delay(20, ct);
            await ReadIc705SettingAsync(s, ct);
        }
    }

    /// Handle a reply for a group-6 setting. Returns true when it was one.
    private bool ApplyIc705ExtraFrame(CivFrame frame)
    {
        if (!HasIc705Extras || frame.Data.Length < 1) return false;
        if (frame.Command == CivCommands.ToneFrequency && frame.SubCommand == CivCommands.CsqlCodeSub)
        {
            CsqlCode = BcdCodec.DecodeBcdByte(frame.Data[0]);
            CsqlCodeChanged?.Invoke(this, CsqlCode.Value);
            return true;
        }
        // The frame parser keeps a sub-command byte only for its known groups; command 22 is not
        // one of them, so a 22 reply arrives with the sub-command as the first data byte.
        byte? sub = frame.SubCommand;
        int at = 0;
        if (frame.Command == CivCommands.DvSettings && sub is null)
        {
            if (frame.Data.Length < 2) return false;
            sub = frame.Data[0];
            at = 1;
        }
        if (Ic705Settings.TryFind(frame.Command, sub, out var setting))
        {
            var value = (byte)BcdCodec.DecodeBcdByte(frame.Data[at]);
            _ic705Settings[setting] = value;
            Ic705SettingChanged?.Invoke(this, (setting, value));
            return true;
        }
        return false;
    }
}
