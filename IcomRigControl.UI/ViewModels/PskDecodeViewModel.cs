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
/// PSK31 reader/terminal window: decodes BPSK31 off the radio's RX audio
/// (PskDecodeService) into a scrolling text area, and transmits typed text as PSK31
/// (one-shot Send, honoring TX-inhibit). A Center box sets the audio sub-carrier the
/// decoder listens on; the AFC fine-tracks a few Hz around it and the live tuning hint
/// shows how far off the signal is. Non-modal, so the main dashboard stays visible
/// alongside it. See CLAUDE.md PSK31.
/// </summary>
public partial class PskDecodeViewModel : ViewModelBase, IAsyncDisposable
{
    private const int MaxTextLength = 4000;

    private readonly SettingsService _settingsService;
    private readonly AudioTransmitter _transmitter;
    private PskDecodeService? _service;

    [ObservableProperty] private bool _isReceiving;
    [ObservableProperty] private string _decodedText = "";
    [ObservableProperty] private string _sendText = "";
    [ObservableProperty] private double _centerHz = 1000;
    [ObservableProperty] private string _tuningHint = "";
    [ObservableProperty] private string _status =
        "Set the radio to USB and tune the PSK31 signal near the Center tone, then Start. The tuning hint shows how far off you are.";

    public PskDecodeViewModel(SettingsService settingsService, Transceiver transceiver, IAudioPlayer audioPlayer)
    {
        _settingsService = settingsService;
        _transmitter = new AudioTransmitter(transceiver, audioPlayer);
        _centerHz = settingsService.Load().PskCenterHz;
    }

    private PskProfile BuildProfile() => new(CenterHz, PskProfile.Bpsk31.BaudRate);

    [RelayCommand]
    private void StartReceive()
    {
        if (_service is not null) return;
        try
        {
            var settings = _settingsService.Load();
            settings.PskCenterHz = CenterHz;
            _settingsService.Save(settings);

            string? device = string.IsNullOrWhiteSpace(settings.RemoteAudioCaptureDevice)
                ? null : settings.RemoteAudioCaptureDevice;

            _service = new PskDecodeService(AudioDevices.CreateCapture(), BuildProfile());
            _service.TextDecoded += OnTextDecoded;
            _service.CarrierOffsetMeasured += OnOffset;
            _service.Start(device);
            IsReceiving = true;
            Status = "Decoding PSK31.";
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
        TuningHint = "";
        Status = "Stopped.";
    }

    [RelayCommand]
    private void Clear() => DecodedText = "";

    /// Modulates the typed text to PSK31 audio and transmits it in one shot (keys PTT,
    /// plays, unkeys — honoring TX-inhibit). The sent text is echoed into the window.
    [RelayCommand]
    private async Task Send()
    {
        string text = SendText.Trim();
        if (string.IsNullOrEmpty(text)) return;
        try
        {
            var settings = _settingsService.Load();
            string? device = string.IsNullOrWhiteSpace(settings.AudioOutputDeviceName) ? null : settings.AudioOutputDeviceName;

            float[] audio = PskModulator.Modulate(text, BuildProfile());
            Status = "Transmitting PSK31…";
            bool sent = await _transmitter.TransmitAsync(audio, 44100, device);
            if (sent)
            {
                DecodedText += (DecodedText.Length > 0 ? "\n" : "") + ">> " + text + "\n";
                SendText = "";
                Status = "Sent.";
            }
            else
            {
                Status = "Busy transmitting — try again in a moment.";
            }
        }
        catch (Exception ex)
        {
            Status = $"Send error: {ex.Message}";
        }
    }

    /// Writes the decoded text to a timestamped .txt file in Documents/IcomRigControl,
    /// ready to open and print.
    [RelayCommand]
    private void Save()
    {
        if (string.IsNullOrWhiteSpace(DecodedText)) { Status = "Nothing decoded yet to save."; return; }
        try
        {
            string path = DecodeLog.Save("PSK31", DecodedText);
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

    private void OnOffset(object? sender, double offsetHz) => Dispatcher.UIThread.Post(() =>
    {
        // Factual: a positive AFC estimate means the received tone sits above the
        // center the decoder is listening on (verified sign convention). The AFC is
        // already tracking it; this just tells the operator how far off they are.
        if (Math.Abs(offsetHz) < 1.0) TuningHint = "On frequency ✓";
        else TuningHint = $"Signal is {Math.Abs(offsetHz):0.#} Hz {(offsetHz > 0 ? "above" : "below")} center";
    });

    private void StopService()
    {
        if (_service is not null)
        {
            _service.TextDecoded -= OnTextDecoded;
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
