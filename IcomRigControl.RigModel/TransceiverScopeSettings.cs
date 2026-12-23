using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;

namespace IcomRigControl.RigModel;

/// <summary>
/// Group 2 of "control every radio feature Icom documents": the radio's own scope settings.
/// Hold (27 17), sweep speed (27 1A), scope during transmit (27 1B), center type (27 1C), VBW
/// (27 1D), and on the IC-7300MK2 the marker position (27 20) and the two scroll modes (27 14
/// 02 / 03). IC-705 CI-V reference p.15-16; IC-7300MK2 CI-V reference p.5 and p.25. Scope
/// settings only: nothing here can key the radio.
/// </summary>
public partial class Transceiver
{
    private readonly Dictionary<byte, byte> _scopeSettings = new();

    /// The IC-7300MK2 adds SCROLL-C and SCROLL-F to 27 14 (MK2 reference p.25). The IC-705
    /// reference lists Center and Fixed only; the original IC-7300 is not confirmed.
    public bool HasScopeScroll => Model == RadioModel.IC7300MK2;

    /// The scope settings this radio has. 27 1B is in the IC-705 and MK2 references; the
    /// original IC-7300's is not confirmed, so it is left out there. 27 20 is MK2 only.
    public IReadOnlyList<byte> ScopeSettingSubs
    {
        get
        {
            var subs = new List<byte>
            {
                CivCommands.ScopeHoldSub, CivCommands.ScopeSweepSpeedSub,
                CivCommands.ScopeCenterTypeSub, CivCommands.ScopeVbwSub,
            };
            if (Model != RadioModel.IC7300) subs.Add(CivCommands.ScopeDuringTxSub);
            if (Model == RadioModel.IC7300MK2) subs.Add(CivCommands.ScopeMarkerPositionSub);
            return subs;
        }
    }

    /// The last known value of each scope setting, by sub-command.
    public IReadOnlyDictionary<byte, byte> ScopeSettings => _scopeSettings;

    /// Raised when a scope setting is set from here or read back from the radio.
    public event EventHandler<(byte Sub, byte Value)>? ScopeSettingChanged;

    public bool HasScopeSetting(byte sub) => ScopeSettingSubs.Contains(sub);

    /// Set one of the radio's scope settings. Does nothing for a setting this radio lacks.
    public async Task SetScopeSettingAsync(byte sub, byte value, CancellationToken ct = default)
    {
        if (!HasScopeSetting(sub)) return;
        await _transport.WriteAsync(_builder.SetScopeSetting(sub, value), ct);
        StoreScopeSetting(sub, value, force: true);
    }

    /// Ask the radio for every scope setting it has; the replies raise ScopeSettingChanged.
    public async Task ReadScopeSettingsAsync(CancellationToken ct = default)
    {
        foreach (var sub in ScopeSettingSubs)
        {
            await _transport.WriteAsync(_builder.ReadScopeSetting(sub), ct);
            await Task.Delay(20, ct);
        }
    }

    private void StoreScopeSetting(byte sub, byte value, bool force)
    {
        bool changed = !_scopeSettings.TryGetValue(sub, out var old) || old != value;
        _scopeSettings[sub] = value;
        if (changed || force) ScopeSettingChanged?.Invoke(this, (sub, value));
    }

    /// Handle a scope-setting reply. Returns true when it was one.
    private bool ApplyScopeSettingFrame(CivFrame frame)
    {
        if (frame.Command != CivCommands.ScopeControl || frame.SubCommand is not byte sub) return false;
        if (!HasScopeSetting(sub)) return false;
        if (CivFrameBuilder.IsTwoByteScopeSetting(sub))
        {
            if (frame.Data.Length < 2) return false;
            StoreScopeSetting(sub, frame.Data[1], force: false);
        }
        else
        {
            if (frame.Data.Length < 1) return false;
            StoreScopeSetting(sub, frame.Data[0], force: false);
        }
        return true;
    }
}
