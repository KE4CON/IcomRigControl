using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using IcomRigControl.CivEngine;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// Group 2 of "control every radio feature Icom documents": the radio's own scope settings
/// (hold, sweep speed, center type, VBW, scope during transmit, and on the IC-7300MK2 the
/// marker position and the scroll modes). The Classic and Console scope strips both show
/// <see cref="ScopeSettingControls"/> and the Scroll switch, so the two layouts stay in step.
/// </summary>
public partial class RadioPanelViewModel
{
    /// One stepping button per scope setting this radio has.
    public ObservableCollection<SteppedControlViewModel> ScopeSettingControls { get; } = new();

    /// The Scroll switch (SCROLL-C / SCROLL-F): the IC-7300MK2 only.
    public bool ShowScopeScroll => _transceiver.HasScopeScroll;

    /// Scroll on: the scope scrolls (SCROLL-C in Center mode, SCROLL-F in Fixed mode).
    [ObservableProperty]
    private bool _scopeScroll;

    partial void OnScopeScrollChanged(bool value)
    {
        if (_applyingScopeFromRadio) return;
        _ = _transceiver.SetScopeModeAsync(SelectedScopeMode());
    }

    /// The 27 14 mode the Mode and Scroll switches add up to.
    private ScopeDisplayMode SelectedScopeMode() => (ScopeFixedMode, ScopeScroll && ShowScopeScroll) switch
    {
        (false, false) => ScopeDisplayMode.Center,
        (true, false) => ScopeDisplayMode.Fixed,
        (false, true) => ScopeDisplayMode.ScrollCenter,
        (true, true) => ScopeDisplayMode.ScrollFixed,
    };

    private void SetScopeScrollFromRadio(bool scroll)
    {
        _applyingScopeFromRadio = true;
        ScopeScroll = scroll;
        _applyingScopeFromRadio = false;
    }

    private void BuildScopeSettings()
    {
        foreach (var sub in _transceiver.ScopeSettingSubs)
        {
            var (name, steps) = ScopeSettingSteps(sub);
            byte s = sub;
            ScopeSettingControls.Add(new SteppedControlViewModel(name, s, steps,
                v => _transceiver.SetScopeSettingAsync(s, v)));
        }

        _transceiver.ScopeSettingChanged += (_, e) =>
            Dispatcher.UIThread.Post(() =>
                ScopeSettingControls.FirstOrDefault(c => c.Sub == e.Sub)?.SetFromValue(e.Value));
    }

    /// The button name and the radio's own choices for each scope setting (the labels are the
    /// radio's menu words, from the IC-705 and IC-7300MK2 CI-V references).
    private static (string Name, (byte, string)[] Steps) ScopeSettingSteps(byte sub) => sub switch
    {
        CivCommands.ScopeHoldSub => ("Radio hold", new (byte, string)[] { (0x00, "OFF"), (0x01, "ON") }),
        CivCommands.ScopeSweepSpeedSub => ("Speed", new (byte, string)[] { (0x00, "FAST"), (0x01, "MID"), (0x02, "SLOW") }),
        CivCommands.ScopeCenterTypeSub => ("Center type", new (byte, string)[]
            { (0x00, "Filter"), (0x01, "Carrier"), (0x02, "Carrier (abs)") }),
        CivCommands.ScopeVbwSub => ("VBW", new (byte, string)[] { (0x00, "NAR"), (0x01, "WIDE") }),
        CivCommands.ScopeDuringTxSub => ("Scope in TX", new (byte, string)[] { (0x00, "OFF"), (0x01, "ON") }),
        CivCommands.ScopeMarkerPositionSub => ("Marker", new (byte, string)[] { (0x00, "Filter"), (0x01, "Carrier") }),
        _ => ("Scope", new (byte, string)[] { (0x00, "OFF"), (0x01, "ON") }),
    };
}
