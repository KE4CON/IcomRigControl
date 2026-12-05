using System;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// D-STAR / DV panel for the IC-705: select DV mode, set the MY / UR / RPT1 / RPT2 call
/// signs and the TX message, and watch the received call signs + message. Consumes only
/// the Transceiver (so keying still honors TransmitInhibited — though none of these
/// commands key). All CI-V bytes are grounded on the IC-705 CI-V Reference (pp.22-25);
/// see CLAUDE.md "SCOPE REVERSAL 2026-12-04". IC-705 only.
/// </summary>
public partial class DStarViewModel : ViewModelBase
{
    private readonly Transceiver _transceiver;
    private readonly SettingsService _settings;

    [ObservableProperty] private string _myCall = "";
    [ObservableProperty] private string _myNote = "";
    [ObservableProperty] private string _urCall = "CQCQCQ";
    [ObservableProperty] private string _rpt1 = "";
    [ObservableProperty] private string _rpt2 = "";
    [ObservableProperty] private string _txMessage = "";

    // Received (read-only display).
    [ObservableProperty] private string _rxCaller = "—";
    [ObservableProperty] private string _rxCalled = "—";
    [ObservableProperty] private string _rxRepeaters = "—";
    [ObservableProperty] private string _rxMessage = "—";
    [ObservableProperty] private bool _autoRx;
    [ObservableProperty] private string _status = "IC-705 D-STAR. Set your call signs, then switch to DV mode.";

    public DStarViewModel(SettingsService settings, Transceiver transceiver)
    {
        _settings = settings;
        _transceiver = transceiver;

        var s = settings.Load();
        _myCall = s.DStarMyCall;
        _myNote = s.DStarMyNote;
        _urCall = string.IsNullOrWhiteSpace(s.DStarUrCall) ? "CQCQCQ" : s.DStarUrCall;
        _rpt1 = s.DStarRpt1;
        _rpt2 = s.DStarRpt2;
        _txMessage = s.DStarTxMessage;

        _transceiver.DvRxCallReceived += OnRxCall;
        _transceiver.DvRxMessageReceived += OnRxMessage;
    }

    private void OnRxCall(object? sender, DvRxCall rx) => Dispatcher.UIThread.Post(() =>
    {
        RxCaller = string.IsNullOrWhiteSpace(rx.Caller) ? "—"
            : rx.Caller + (string.IsNullOrWhiteSpace(rx.CallerNote) ? "" : $"  ({rx.CallerNote})");
        RxCalled = string.IsNullOrWhiteSpace(rx.Called) ? "—" : rx.Called;
        RxRepeaters = string.IsNullOrWhiteSpace(rx.Rpt1) && string.IsNullOrWhiteSpace(rx.Rpt2)
            ? "—" : $"{rx.Rpt1} / {rx.Rpt2}".Trim();
        Status = $"Heard {rx.Caller} at {DateTime.Now:HH:mm:ss}.";
    });

    private void OnRxMessage(object? sender, DvRxMessage rx) => Dispatcher.UIThread.Post(() =>
        RxMessage = string.IsNullOrWhiteSpace(rx.Message) ? "—" : rx.Message);

    private bool Connected => _transceiver.IsConnected;

    [RelayCommand]
    private async Task SetDvMode()
    {
        if (!Require()) return;
        try { await _transceiver.SetModeAsync("DV"); Status = "Switched to DV mode."; }
        catch (Exception ex) { Status = $"Couldn't set DV mode: {ex.Message}"; }
    }

    [RelayCommand]
    private async Task SetMyCallSign()
    {
        if (!Require()) return;
        await _transceiver.SetDvMyCallAsync(MyCall, MyNote);
        Persist(s => { s.DStarMyCall = MyCall; s.DStarMyNote = MyNote; });
        Status = $"MY call set to {MyCall}.";
    }

    [RelayCommand]
    private async Task SetTxCalls()
    {
        if (!Require()) return;
        await _transceiver.SetDvTxCallsAsync(UrCall, Rpt1, Rpt2);
        Persist(s => { s.DStarUrCall = UrCall; s.DStarRpt1 = Rpt1; s.DStarRpt2 = Rpt2; });
        Status = $"TX call signs set (UR={UrCall}).";
    }

    [RelayCommand]
    private void SimplexCq()
    {
        UrCall = "CQCQCQ";
        Rpt1 = "";
        Rpt2 = "";
        Status = "Set for a simplex / local DV call (UR=CQCQCQ, no repeaters). Click \"Set TX Calls\" to send.";
    }

    [RelayCommand]
    private async Task SetMessage()
    {
        if (!Require()) return;
        await _transceiver.SetDvTxMessageAsync(TxMessage);
        Persist(s => s.DStarTxMessage = TxMessage);
        Status = "TX message set.";
    }

    [RelayCommand]
    private async Task ReadRx()
    {
        if (!Require()) return;
        await _transceiver.ReadDvRxCallAsync();
        await _transceiver.ReadDvRxMessageAsync();
        Status = "Requested the last received DV call signs and message.";
    }

    partial void OnAutoRxChanged(bool value)
    {
        if (!Connected) { Status = "Connect to the radio first."; return; }
        _ = _transceiver.SetAutoDvRxCallAsync(value);
        Status = value ? "Auto DV-RX output ON — received calls update automatically."
                        : "Auto DV-RX output OFF.";
    }

    private bool Require()
    {
        if (Connected) return true;
        Status = "Connect to the radio first.";
        return false;
    }

    private void Persist(Action<AppSettings> mutate)
    {
        var s = _settings.Load();
        mutate(s);
        _settings.Save(s);
    }
}
