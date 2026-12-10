using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// Band Map window: connects to a DX cluster and shows the spots as a
/// frequency-ordered map around your current dial frequency — low frequencies at
/// the top, high at the bottom, your VFO marked, and the spot nearest your dial
/// highlighted. Unlike the DX Cluster list (newest first), this answers "who is
/// where on the band right now?". Click any spot to tune to it. Spots age out after
/// a while so the map stays current.
///
/// It is self-contained: it makes its own cluster connection using the same saved
/// host/port/login as the DX Cluster window, so either (or both) can be open.
/// </summary>
public partial class BandmapViewModel : ViewModelBase, IAsyncDisposable
{
    private readonly Transceiver _transceiver;
    private readonly SettingsService _settingsService;
    private readonly QsoLogger _qsoLogger;
    private readonly Bandmap _map = new();
    private readonly DispatcherTimer _pruneTimer;
    private DxClusterService? _service;

    /// The spots currently shown, frequency-ordered, for the selected band.
    public ObservableCollection<BandmapRow> Rows { get; } = new();

    /// The bands the user can pick when not following the radio. 2 m/70 cm appear only on the
    /// IC-705 — the HF-only 7300/MK2 can't use them (capability-accurate, like the panel bands).
    public List<string> Bands { get; }

    [ObservableProperty] private string _host;
    [ObservableProperty] private int _port;
    [ObservableProperty] private string _loginCall;
    [ObservableProperty] private bool _isConnected;
    [ObservableProperty] private string _status = "Not connected. This uses your saved DX-cluster login. Click Connect to start the map.";

    /// When on, the shown band follows the radio's current band automatically.
    [ObservableProperty] private bool _followRadio = true;
    /// The band currently shown.
    [ObservableProperty] private string _band = "20M";
    /// The radio's current dial frequency (the VFO marker), in kHz.
    [ObservableProperty] private double _currentFrequencyKHz;
    [ObservableProperty] private int _count;

    public BandmapViewModel(Transceiver transceiver, SettingsService settingsService, QsoLogger qsoLogger)
    {
        _transceiver = transceiver;
        _settingsService = settingsService;
        _qsoLogger = qsoLogger;

        var hfBands = new[] { "160M", "80M", "60M", "40M", "30M", "20M", "17M", "15M", "12M", "10M", "6M" };
        Bands = _transceiver.Model == RadioModel.IC705
            ? new List<string>(hfBands) { "2M", "70CM" }
            : new List<string>(hfBands);

        var s = _settingsService.Load();
        _host = s.DxClusterHost;
        _port = s.DxClusterPort;
        _loginCall = s.DxClusterLoginCall;

        _currentFrequencyKHz = _transceiver.FrequencyHz / 1000.0;
        _band = Services.Bands.FromHz(_transceiver.FrequencyHz);
        if (_band == "UNKNOWN") _band = "20M";

        _transceiver.FrequencyChanged += OnFrequencyChanged;

        // Prune stale spots every 30 s so the map reflects who's on the band now.
        _pruneTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        _pruneTimer.Tick += (_, _) => { _map.Prune(DateTime.UtcNow); Refresh(); };
        _pruneTimer.Start();
    }

    partial void OnBandChanged(string value) => Refresh();

    partial void OnFollowRadioChanged(bool value)
    {
        if (value) SyncBandToRadio();
    }

    [RelayCommand]
    private async Task Connect()
    {
        if (string.IsNullOrWhiteSpace(Host)) { Status = "Enter a cluster host (e.g. dxc.nc7j.com)."; return; }
        if (string.IsNullOrWhiteSpace(LoginCall)) { Status = "Enter your login callsign."; return; }

        var settings = _settingsService.Load();
        settings.DxClusterHost = Host;
        settings.DxClusterPort = Port;
        settings.DxClusterLoginCall = LoginCall;
        _settingsService.Save(settings);

        await DisposeServiceAsync();
        _service = new DxClusterService(LoginCall);
        _service.SpotReceived += OnSpotReceived;
        _service.StatusChanged += OnStatusChanged;
        await _service.ConnectAsync(Host, Port);
        IsConnected = _service.IsConnected;
    }

    [RelayCommand]
    private async Task Disconnect()
    {
        await DisposeServiceAsync();
        IsConnected = false;
        Status = "Disconnected.";
    }

    [RelayCommand]
    private void ClearMap()
    {
        _map.Clear();
        Refresh();
    }

    [RelayCommand]
    private async Task TuneToRow(BandmapRow? row)
    {
        if (row is null) return;
        try
        {
            await _transceiver.SetFrequencyAsync(row.FrequencyHz);
            Status = $"Tuned to {row.Callsign} on {row.FrequencyKHz:F1} kHz.";
        }
        catch (Exception ex)
        {
            Status = $"Tune error: {ex.Message}";
        }
    }

    private void OnFrequencyChanged(object? sender, long hz) =>
        Dispatcher.UIThread.Post(() =>
        {
            CurrentFrequencyKHz = hz / 1000.0;
            if (FollowRadio) SyncBandToRadio();
            else Refresh(); // VFO marker / nearest may have moved within the shown band
        });

    private void SyncBandToRadio()
    {
        string b = Services.Bands.FromHz(_transceiver.FrequencyHz);
        if (b != "UNKNOWN" && b != Band) Band = b; // triggers Refresh via OnBandChanged
        else Refresh();
    }

    // A spot is a "new one" if its DXCC entity isn't in this app's log yet.
    private bool IsNewEntity(string call)
    {
        string entity = DxccResolver.Resolve(call);
        if (entity == "Unknown") return false;
        foreach (var q in _qsoLogger.Qsos)
            if (DxccResolver.Resolve(q.Callsign).Equals(entity, StringComparison.OrdinalIgnoreCase)) return false;
        return true;
    }

    private void OnSpotReceived(object? sender, DxSpot spot) =>
        Dispatcher.UIThread.Post(() =>
        {
            _map.Add(spot.DxCallsign, spot.FrequencyHz, spot.Spotter, spot.Comment,
                     DateTime.UtcNow, IsNewEntity(spot.DxCallsign));
            Refresh();
        });

    private void OnStatusChanged(object? sender, string message) =>
        Dispatcher.UIThread.Post(() =>
        {
            Status = message;
            IsConnected = _service?.IsConnected ?? false;
        });

    /// Rebuilds the visible, frequency-ordered rows for the selected band, marking
    /// the one nearest the dial and each row's offset from it.
    private void Refresh()
    {
        long vfo = _transceiver.FrequencyHz;
        var nearest = _map.Nearest(Band, vfo);
        var visible = _map.Visible(Band);

        Rows.Clear();
        foreach (var e in visible)
        {
            double offsetKHz = (e.FrequencyHz - vfo) / 1000.0;
            bool isNear = nearest is not null && e.Callsign == nearest.Callsign;
            Rows.Add(new BandmapRow(e, offsetKHz, isNear));
        }
        Count = Rows.Count;
    }

    private async Task DisposeServiceAsync()
    {
        if (_service is not null)
        {
            _service.SpotReceived -= OnSpotReceived;
            _service.StatusChanged -= OnStatusChanged;
            await _service.DisconnectAsync();
            _service = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        _pruneTimer.Stop();
        _transceiver.FrequencyChanged -= OnFrequencyChanged;
        await DisposeServiceAsync();
    }
}

/// One row of the band map for display: a spot plus how far it sits from your dial
/// (positive = above your frequency, negative = below) and whether it is the spot
/// closest to your dial right now.
public record BandmapRow(BandmapEntry Entry, double OffsetKHz, bool IsNearVfo)
{
    public string Callsign => Entry.Callsign;
    public long FrequencyHz => Entry.FrequencyHz;
    public double FrequencyKHz => Entry.FrequencyKHz;
    public string Comment => Entry.Comment;
    public string Spotter => Entry.Spotter;
    public bool IsNew => Entry.IsNew;

    /// The offset shown with an explicit sign, e.g. "+3.2" or "-1.5" (kHz), or "0.0".
    public string OffsetDisplay => OffsetKHz == 0 ? "0.0" : OffsetKHz.ToString("+0.0;-0.0");
}
