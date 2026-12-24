using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// "Set Radio Clock" window. Pushes the date, 24-hour local time, and UTC offset to the
/// connected radio over CI-V (Time-Set group 1A 05) so a radio whose coin-cell backup
/// battery is dead stops coming up with the wrong date/time at every power-on. The time can
/// come from this PC's clock, internet time (NTP), or — on the IC-705 — the radio's own GPS.
/// Setting the clock never keys the radio, so it works even under Receive-Only. An optional
/// "set automatically when the radio connects" toggle makes it hands-off. All work goes
/// through the Layer-3 <see cref="RadioClockService"/>; this VM just picks the source + shows
/// the outcome. Non-modal, drives the same shared Transceiver as the main window.
/// </summary>
public partial class SetClockViewModel : ViewModelBase
{
    private const string PcLabel = "This computer's clock";
    private const string NtpLabel = "Internet time (NTP)";
    private const string GpsLabel = "IC-705 GPS";

    private readonly Transceiver _transceiver;
    private readonly SettingsService _settingsService;

    [ObservableProperty] private string _selectedSource;
    [ObservableProperty] private string _ntpServer;
    [ObservableProperty] private bool _autoSetOnConnect;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _status;

    /// The source options offered — the GPS option only appears on the IC-705.
    public ObservableCollection<string> Sources { get; } = new();

    public bool IsNtpSelected => SelectedSource == NtpLabel;

    /// The IC-705 and IC-7300MK2 can also fetch internet time themselves, over their own network
    /// connection (1A 07 / 1A 08). The original IC-7300 has no network, so the row is hidden there.
    public bool HasRadioNtp => _transceiver.HasRadioNtp;

    /// How long to wait for the radio's own internet-time fetch to finish before giving up asking.
    private static readonly TimeSpan RadioNtpTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan RadioNtpPollInterval = TimeSpan.FromSeconds(2);

    public SetClockViewModel(Transceiver transceiver, SettingsService settingsService)
    {
        _transceiver = transceiver;
        _settingsService = settingsService;

        var s = settingsService.Load();
        _ntpServer = string.IsNullOrWhiteSpace(s.ClockNtpServer) ? "pool.ntp.org" : s.ClockNtpServer;
        _autoSetOnConnect = s.ClockAutoSetOnConnect;

        Sources.Add(PcLabel);
        Sources.Add(NtpLabel);
        if (_transceiver.Model == RadioModel.IC705) Sources.Add(GpsLabel);

        _selectedSource = LabelFor(s.ClockSource);
        _status = _transceiver.IsConnected
            ? "Pick where the time comes from, then press Set clock now."
            : "The radio isn't connected yet — connect it first, then set the clock.";
    }

    private string LabelFor(string stored) => stored switch
    {
        "Ntp" => NtpLabel,
        "Gps" when _transceiver.Model == RadioModel.IC705 => GpsLabel,
        _ => PcLabel,
    };

    private static ClockSource SourceFor(string label) => label switch
    {
        NtpLabel => ClockSource.Ntp,
        GpsLabel => ClockSource.Gps,
        _ => ClockSource.Pc,
    };

    partial void OnSelectedSourceChanged(string value)
    {
        OnPropertyChanged(nameof(IsNtpSelected));
        var s = _settingsService.Load();
        s.ClockSource = SourceFor(value).ToString();
        _settingsService.Save(s);
    }

    partial void OnNtpServerChanged(string value)
    {
        var s = _settingsService.Load();
        s.ClockNtpServer = string.IsNullOrWhiteSpace(value) ? "pool.ntp.org" : value.Trim();
        _settingsService.Save(s);
    }

    partial void OnAutoSetOnConnectChanged(bool value)
    {
        var s = _settingsService.Load();
        s.ClockAutoSetOnConnect = value;
        _settingsService.Save(s);
    }

    [RelayCommand]
    private async Task SetClockNow()
    {
        if (IsBusy) return;
        if (!_transceiver.IsConnected)
        {
            Status = "The radio isn't connected. Connect it first, then try again.";
            return;
        }

        IsBusy = true;
        Status = "Setting the radio clock…";
        try
        {
            var service = new RadioClockService(_transceiver);
            ClockSetResult result = await service.SetAsync(SourceFor(SelectedSource), NtpServer);
            Status = result.Message;
        }
        catch (Exception ex)
        {
            Status = $"Could not set the clock: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// Ask the radio to fetch the time from its own internet time server (1A 07 01), then read
    /// its answer (1A 08) every two seconds until it says succeeded or failed, or 30 s pass.
    [RelayCommand]
    private async Task RadioFetchInternetTime()
    {
        if (IsBusy || !HasRadioNtp) return;
        if (!_transceiver.IsConnected)
        {
            Status = "The radio isn't connected. Connect it first, then try again.";
            return;
        }

        IsBusy = true;
        Status = "Asking the radio to get the time from the internet…";
        var done = new TaskCompletionSource<RadioNtpResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnResult(object? sender, RadioNtpResult r)
        {
            if (r != RadioNtpResult.Accessing) done.TrySetResult(r);
        }
        _transceiver.RadioNtpResultChanged += OnResult;
        try
        {
            await _transceiver.SetRadioNtpAccessAsync(true);
            var deadline = DateTime.UtcNow + RadioNtpTimeout;
            while (DateTime.UtcNow < deadline && !done.Task.IsCompleted)
            {
                await Task.WhenAny(done.Task, Task.Delay(RadioNtpPollInterval));
                if (!done.Task.IsCompleted) await _transceiver.ReadRadioNtpResultAsync();
            }
            Status = done.Task.IsCompleted
                ? done.Task.Result == RadioNtpResult.Succeeded
                    ? "The radio set its clock from the internet."
                    : "The radio could not reach its internet time server. Check that it is on your network (Ethernet on the IC-7300MK2, Wi-Fi on the IC-705) and that its NTP server is set in its own menu."
                : "The radio did not say whether it got the time within 30 seconds. Look at its clock, or use \"Set clock now\" instead.";
        }
        catch (Exception ex)
        {
            Status = $"Could not ask the radio for internet time: {ex.Message}";
        }
        finally
        {
            _transceiver.RadioNtpResultChanged -= OnResult;
            IsBusy = false;
        }
    }
}
