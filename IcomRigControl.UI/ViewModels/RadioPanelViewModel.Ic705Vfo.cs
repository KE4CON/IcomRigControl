using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// The IC-705's own frequency area on the Console (Jim approved the drawing, 2026-12-24):
/// the VFO in use with band / mode / DUP / TONE chips and a repeater line (FM), and the other
/// VFO with its own band and mode (26 01) plus its repeater settings as REMEMBERED from when it
/// was last in use (the radio cannot report them for the other VFO; Services VfoRecall).
/// "VFO A" / "VFO B" is shown only once the program itself selected A or B (07 has no read
/// form); otherwise "VFO IN USE". The IC-7300 and IC-7300MK2 keep their layout: on them the
/// captions are the plain roles and the new lines stay empty.
/// </summary>
public partial class RadioPanelViewModel
{
    private readonly VfoRecall _vfoRecall = new();
    private long _ic705MainHz, _ic705OtherHz;
    private string _ic705OtherMode = "";
    private int _fmReadRequest;

    /// True on the IC-705: the extra chips and lines are shown.
    public bool ShowIc705VfoDetails => IsIc705;

    [ObservableProperty] private string _mainVfoCaption = "RECEIVE + TRANSMIT";
    [ObservableProperty] private string _otherVfoCaption = "OTHER VFO";
    [ObservableProperty] private string _mainDuplexChip = "";
    [ObservableProperty] private string _mainToneChip = "";
    [ObservableProperty] private string _mainRepeaterLine = "";
    [ObservableProperty] private string _otherVfoBandLabel = "";
    [ObservableProperty] private string _otherVfoModeLabel = "";
    [ObservableProperty] private string _otherVfoRememberedLine = "";

    private void InitIc705Vfo()
    {
        if (!IsIc705) return;
        void Post() => Dispatcher.UIThread.Post(RefreshIc705Vfo);

        _transceiver.FrequencyChanged += (_, hz) =>
            Dispatcher.UIThread.Post(() =>
            {
                bool moved = hz != _ic705MainHz;
                _ic705MainHz = hz;
                RefreshIc705Vfo();
                if (moved) RequestFmReadSoon();
            });
        _transceiver.UnselectedVfoFrequencyChanged += (_, hz) =>
            Dispatcher.UIThread.Post(() => { _ic705OtherHz = hz; RefreshIc705Vfo(); });
        _transceiver.UnselectedVfoModeChanged += (_, mode) =>
            Dispatcher.UIThread.Post(() => { _ic705OtherMode = mode; RefreshIc705Vfo(); });
        _transceiver.ModeChanged += (_, _) => Post();
        _transceiver.FmSettingRead += (_, _) => Post();
        _transceiver.SelectedVfoChanged += (_, _) =>
            Dispatcher.UIThread.Post(() => { RefreshIc705Vfo(); RequestFmReadSoon(); });
        _transceiver.SplitChanged += (_, _) => Post();
        RefreshIc705Vfo();
    }

    /// After the VFO in use moves (tuning, a swap, A or B), read its FM settings once it has
    /// settled for 0.7 s, so the repeater line comes back quickly. Reads only; never keys.
    private void RequestFmReadSoon()
    {
        if (!IsConnected || Mode != "FM") return;
        int mine = ++_fmReadRequest;
        DispatcherTimer.RunOnce(() =>
        {
            if (mine != _fmReadRequest || !IsConnected) return;
            _ = SafeReadFmSettingsAsync();
        }, TimeSpan.FromMilliseconds(700));
    }

    private async Task SafeReadFmSettingsAsync()
    {
        try { await _transceiver.ReadFmSettingsAsync(); }
        catch { /* a failed read only delays the repeater line (P6) */ }
    }

    /// Rebuild every caption, chip and line from the radio's last report.
    private void RefreshIc705Vfo()
    {
        if (!IsIc705) return;
        bool split = _transceiver.SplitOn;
        var vfo = _transceiver.SelectedVfo;
        (MainVfoCaption, OtherVfoCaption) = VfoReadout.Captions(vfo, split);

        bool fm = Mode == "FM";
        var settings = CurrentFmSettings();
        bool current = _transceiver.FmSettingsCurrent;
        if (fm && current && _ic705MainHz > 0) _vfoRecall.Remember(_ic705MainHz, settings);

        MainDuplexChip = fm && current ? VfoReadout.DuplexChip(settings.Duplex) : "";
        MainToneChip = fm && current ? VfoReadout.ToneChip(settings.ToneOn, settings.ToneSquelchOn) : "";
        MainRepeaterLine = fm && current ? VfoReadout.RepeaterLine(_ic705MainHz, settings) : "";

        OtherVfoBandLabel = Bands.FirstOrDefault(b => _ic705OtherHz >= b.LowHz && _ic705OtherHz <= b.HighHz)?.Label ?? "";
        OtherVfoModeLabel = _ic705OtherMode;
        OtherVfoRememberedLine = _ic705OtherMode == "FM" || _ic705OtherMode == ""
            ? VfoReadout.RememberedLine(_vfoRecall.Recall(_ic705OtherHz))
            : "";
    }

    private VfoFmSettings CurrentFmSettings()
    {
        var f = _transceiver.Functions;
        bool toneOn = f.TryGetValue(CivCommands.FuncRepeaterTone, out var t) && t != 0;
        bool tsqlOn = f.TryGetValue(CivCommands.FuncToneSquelch, out var q) && q != 0;
        return new VfoFmSettings(_transceiver.Duplex, _transceiver.DuplexOffsetHz, toneOn,
                                 _transceiver.RepeaterToneHz, tsqlOn, _transceiver.ToneSquelchHz);
    }

    // On the HF radios the captions stay the plain roles the split handler sets.
    partial void OnMainVfoRoleChanged(string value) { if (!IsIc705) MainVfoCaption = value; }
    partial void OnOtherVfoRoleChanged(string value) { if (!IsIc705) OtherVfoCaption = value; }
}
