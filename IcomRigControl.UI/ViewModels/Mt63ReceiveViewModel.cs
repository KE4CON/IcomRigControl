using System;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.CivEngine;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// MT63 receive window: decodes MT63 off the radio's RX audio (Mt63ReceiveService) into a
/// scrolling text area. The receiver acquires the signal itself — the operator only matches the
/// Bandwidth + Interleave to the sending station (same as the transmit window) and tunes near the
/// signal; a lock indicator and tuning hint show when it's copying. Receive-only: nothing here
/// keys the radio (use the MT63 Transmit window to send). Non-modal, so the dashboard stays
/// visible alongside it. See CLAUDE.md MT63.
/// </summary>
public partial class Mt63ReceiveViewModel : ViewModelBase, IAsyncDisposable
{
    private const int MaxTextLength = 8000;

    private readonly SettingsService _settingsService;
    private Mt63ReceiveService? _service;

    [ObservableProperty] private bool _isReceiving;
    [ObservableProperty] private string _decodedText = "";
    [ObservableProperty] private int _selectedBandwidth = 1000;
    [ObservableProperty] private string _selectedInterleave = "Short";
    [ObservableProperty] private string _lockStatus = "Listening…";
    [ObservableProperty] private string _tuningHint = "";
    [ObservableProperty] private string _status =
        "Set the radio to USB, match the Bandwidth + Interleave to the sending station, tune the signal in, then Start. The lock indicator lights when it's copying.";

    /// Standard MT63 bandwidths, in Hz.
    public int[] Bandwidths { get; } = { 500, 1000, 2000 };
    /// Interleave depth: Short = 32 symbols, Long = 64 (more robust, more delay).
    public string[] Interleaves { get; } = { "Short", "Long" };

    public Mt63ReceiveViewModel(SettingsService settingsService)
    {
        _settingsService = settingsService;
        var settings = settingsService.Load();
        _selectedBandwidth = settings.Mt63BandwidthHz is 500 or 1000 or 2000 ? settings.Mt63BandwidthHz : 1000;
        _selectedInterleave = settings.Mt63LongInterleave ? "Long" : "Short";
    }

    private bool LongInterleave => SelectedInterleave == "Long";
    private Mt63Profile BuildProfile() => new(SelectedBandwidth, LongInterleave);

    [RelayCommand]
    private void StartReceive()
    {
        if (_service is not null) return;
        try
        {
            var settings = _settingsService.Load();
            settings.Mt63BandwidthHz = SelectedBandwidth;
            settings.Mt63LongInterleave = LongInterleave;
            _settingsService.Save(settings);

            string? device = string.IsNullOrWhiteSpace(settings.RemoteAudioCaptureDevice)
                ? null : settings.RemoteAudioCaptureDevice;

            _service = new Mt63ReceiveService(AudioDevices.CreateCapture(), BuildProfile());
            _service.TextDecoded += OnTextDecoded;
            _service.LockChanged += OnLockChanged;
            _service.CarrierOffsetMeasured += OnOffset;
            _service.Start(device);
            IsReceiving = true;
            LockStatus = "Listening…";
            Status = $"Decoding MT63-{SelectedBandwidth} {SelectedInterleave}.";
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
        LockStatus = "Listening…";
        TuningHint = "";
        Status = "Stopped.";
    }

    [RelayCommand]
    private void Clear() => DecodedText = "";

    /// Writes the decoded text to a timestamped .txt file in Documents/IcomRigControl, ready to
    /// open and print.
    [RelayCommand]
    private void Save()
    {
        if (string.IsNullOrWhiteSpace(DecodedText)) { Status = "Nothing decoded yet to save."; return; }
        try
        {
            string path = DecodeLog.Save("MT63", DecodedText);
            Status = $"Saved to {path} — open it to print.";
        }
        catch (Exception ex)
        {
            Status = $"Save failed: {ex.Message}";
        }
    }

    private void OnTextDecoded(object? sender, string text) => Dispatcher.UIThread.Post(() =>
    {
        string combined = DecodedText + text;
        if (combined.Length > MaxTextLength) combined = combined[^MaxTextLength..];
        DecodedText = combined;
    });

    private void OnLockChanged(object? sender, bool locked) => Dispatcher.UIThread.Post(() =>
        LockStatus = locked ? "● LOCKED — copying" : "Listening…");

    private void OnOffset(object? sender, double offsetHz) => Dispatcher.UIThread.Post(() =>
    {
        if (Math.Abs(offsetHz) < 1.0) TuningHint = "On frequency ✓";
        else TuningHint = $"Signal is {Math.Abs(offsetHz):0.#} Hz {(offsetHz > 0 ? "above" : "below")} center";
    });

    private void StopService()
    {
        if (_service is not null)
        {
            _service.TextDecoded -= OnTextDecoded;
            _service.LockChanged -= OnLockChanged;
            _service.CarrierOffsetMeasured -= OnOffset;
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
