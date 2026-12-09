using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.CivEngine;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>One decoded WSPR spot, formatted for the list.</summary>
public sealed class WsprSpotRow
{
    public required string TimeUtc { get; init; }
    public required string Callsign { get; init; }
    public required string Grid { get; init; }
    public required string Power { get; init; }
    public required string Snr { get; init; }
    public required string Frequency { get; init; }
    public double? Latitude { get; init; }
    public double? Longitude { get; init; }
    public bool HasLocation => Latitude.HasValue && Longitude.HasValue;
}

/// <summary>
/// WSPR Receive window: listens on the radio's RX audio and, once per even UTC minute, decodes any
/// WSPR beacon it hears into a running spot list (time, callsign, grid, power, signal-to-noise,
/// audio frequency). Each spot with a grid has a Map button (OpenStreetMap at the grid centre); a
/// top button opens wsprnet.org for the worldwide picture. Receive-only — nothing here keys the
/// radio. Non-modal, so the dashboard stays visible alongside it. See CLAUDE.md WSPR.
/// </summary>
public partial class WsprReceiveViewModel : ViewModelBase, IAsyncDisposable
{
    private const int MaxSpots = 300;

    private readonly SettingsService _settingsService;
    private WsprReceiveService? _service;

    [ObservableProperty] private bool _isReceiving;
    [ObservableProperty] private double _baseToneHz = 1500;
    [ObservableProperty] private string _status =
        "Set the radio to USB on a WSPR dial frequency (e.g. 14.0956 MHz), make sure your PC clock is accurate, then Start. WSPR decodes once every even UTC minute, so the first spots can take up to two minutes to appear.";

    public ObservableCollection<WsprSpotRow> Spots { get; } = new();

    public WsprReceiveViewModel(SettingsService settingsService)
    {
        _settingsService = settingsService;
        var settings = settingsService.Load();
        if (settings.WsprBaseToneHz is >= 300 and <= 3000) _baseToneHz = settings.WsprBaseToneHz;
    }

    [RelayCommand]
    private void StartReceive()
    {
        if (_service is not null) return;
        try
        {
            var settings = _settingsService.Load();
            settings.WsprBaseToneHz = BaseToneHz;
            _settingsService.Save(settings);

            string? device = string.IsNullOrWhiteSpace(settings.RemoteAudioCaptureDevice)
                ? null : settings.RemoteAudioCaptureDevice;

            _service = new WsprReceiveService(AudioDevices.CreateCapture(), new WsprProfile(BaseToneHz));
            _service.SpotDecoded += OnSpot;
            _service.StatusChanged += OnStatus;
            _service.Start(device);
            IsReceiving = true;
        }
        catch (Exception ex)
        {
            Status = $"Could not start: {ex.Message}";
        }
    }

    [RelayCommand]
    private void StopReceive()
    {
        StopService();
        IsReceiving = false;
        Status = "Stopped.";
    }

    [RelayCommand]
    private void Clear() => Spots.Clear();

    /// Open wsprnet.org — the worldwide WSPR spot map and database.
    [RelayCommand]
    private void OpenWsprnet()
    {
        try { Process.Start(new ProcessStartInfo("https://www.wsprnet.org/") { UseShellExecute = true }); }
        catch (Exception ex) { Status = $"Could not open the browser: {ex.Message}"; }
    }

    /// Open OpenStreetMap at the spot's grid-square centre.
    [RelayCommand]
    private void MapSpot(WsprSpotRow? row)
    {
        if (row is null || !row.HasLocation) return;
        try
        {
            string url = string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "https://www.openstreetmap.org/?mlat={0:F4}&mlon={1:F4}#map=6/{0:F4}/{1:F4}",
                row.Latitude!.Value, row.Longitude!.Value);
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception ex) { Status = $"Could not open the browser: {ex.Message}"; }
    }

    private void OnSpot(object? sender, WsprDecode d) => Dispatcher.UIThread.Post(() =>
    {
        var loc = MaidenheadLocator.ToLatLon(d.Message.Grid);
        var row = new WsprSpotRow
        {
            TimeUtc = DateTime.UtcNow.ToString("HH:mm"),
            Callsign = d.Message.Callsign,
            Grid = d.Message.Grid,
            Power = $"{d.Message.PowerDbm} dBm",
            Snr = $"{d.SnrDb:0} dB",
            Frequency = $"{d.BaseFrequencyHz:0} Hz",
            Latitude = loc?.Latitude,
            Longitude = loc?.Longitude,
        };
        Spots.Insert(0, row);
        while (Spots.Count > MaxSpots) Spots.RemoveAt(Spots.Count - 1);
    });

    private void OnStatus(object? sender, string status) =>
        Dispatcher.UIThread.Post(() => Status = status);

    private void StopService()
    {
        if (_service is not null)
        {
            _service.SpotDecoded -= OnSpot;
            _service.StatusChanged -= OnStatus;
            _service.Stop();
            _service = null;
        }
    }

    public ValueTask DisposeAsync()
    {
        StopService();
        return ValueTask.CompletedTask;
    }
}
