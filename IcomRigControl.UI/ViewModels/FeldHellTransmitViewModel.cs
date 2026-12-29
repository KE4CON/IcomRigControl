using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// Feld-Hell keyboard-transmit window. Feld-Hell is the classic "fuzzy" Hellschreiber text mode
/// that paints characters as a dot raster — famously readable by eye through noise. This ships
/// the transmit side (paint the text as on-off-keyed audio and key the radio), honoring
/// TX-Inhibit and the SWR guard through <see cref="AudioTransmitter"/>. Receiving Feld-Hell needs
/// a scrolling raster display and is a later phase, so this window has no decode area. See
/// CLAUDE.md Feld Hell.
/// </summary>
public partial class FeldHellTransmitViewModel : ViewModelBase
{
    private const int MaxTextLength = 4000;

    private readonly SettingsService _settingsService;
    private readonly Transceiver _transceiver;
    private readonly IAudioPlayer _audioPlayer;
    private readonly AudioTransmitter _transmitter;

    private CancellationTokenSource? _sending;

    public HellSetting[] Kinds => HellSetting.All;
    [ObservableProperty] private HellSetting _selectedKind;
    [ObservableProperty] private string _sendText = "";
    [ObservableProperty] private string _sentLog = "";
    [ObservableProperty] private double _centerHz = 1500;
    [ObservableProperty] private bool _isSending;
    [ObservableProperty] private string _status =
        "Set the radio to USB and pick the Kind the other station uses; Feld-Hell is the usual one. Keep your drive low (ALC barely moving); Hell is unforgiving of over-driving.";

    public FeldHellTransmitViewModel(SettingsService settingsService, Transceiver transceiver, IAudioPlayer audioPlayer)
    {
        _settingsService = settingsService;
        _transceiver = transceiver;
        _audioPlayer = audioPlayer;
        _transmitter = new AudioTransmitter(transceiver, audioPlayer);
        var settings = settingsService.Load();
        _centerHz = settings.FeldHellCenterHz;
        _selectedKind = HellSetting.Find(settings.HellKind);
    }

    /// Open the shared auto-drive / ALC calibration window.
    [RelayCommand]
    private void OpenDriveCalibration()
    {
        var vm = new AutoDriveViewModel(_settingsService, _transceiver, _audioPlayer);
        new Views.AutoDriveWindow { DataContext = vm }.Show();
    }

    /// Paints the typed text as Feld-Hell audio and transmits it in one shot (keys PTT, plays,
    /// unkeys — honoring TX-Inhibit and the SWR guard). The sent text is echoed into the window.
    [RelayCommand]
    private async Task Send()
    {
        string text = SendText.TrimEnd();
        if (string.IsNullOrEmpty(text)) return;
        try
        {
            var settings = _settingsService.Load();
            settings.FeldHellCenterHz = CenterHz;
            settings.HellKind = SelectedKind.Name;
            _settingsService.Save(settings);

            string? device = AudioDevices.RadioAudioDevice(settings, settings.AudioOutputDeviceName);
            _transmitter.Gain = settings.TxDriveGain; // apply the auto-drive/ALC calibration

            var mod = new FeldHellModulator(new FeldHellProfile(CenterHz, SelectedKind));
            float[] audio = mod.Modulate(text, 44100);
            IsSending = true;
            Status = $"Transmitting {SelectedKind}, about {Math.Ceiling(audio.Length / 44100.0):0} seconds…";
            using var sending = new CancellationTokenSource();
            _sending = sending;
            bool sent = await _transmitter.TransmitAsync(audio, 44100, device, stop: sending.Token);
            if (sending.IsCancellationRequested) Status = "Stopped part way. Your text is still in the box.";
            else if (sent)
            {
                string combined = SentLog + ">> " + text + "\n";
                if (combined.Length > MaxTextLength) combined = combined[^MaxTextLength..];
                SentLog = combined;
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
        finally
        {
            _sending = null;
            IsSending = false;
        }
    }

    /// Ends a transmission early and unkeys the radio. Slow Hell can take minutes, so this matters.
    [RelayCommand]
    private void StopSending() => _sending?.Cancel();

    [RelayCommand]
    private void Clear() => SentLog = "";
}
