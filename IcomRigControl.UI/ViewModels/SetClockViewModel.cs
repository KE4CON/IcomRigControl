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
}
