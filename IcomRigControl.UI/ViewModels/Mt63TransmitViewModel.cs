using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// MT63 keyboard-transmit window. MT63 is a rugged 64-tone HF data mode; this ships the
/// transmit side first (encode + modulate + key the radio), honoring TX-inhibit and the SWR
/// guard through <see cref="AudioTransmitter"/>. Receiving MT63 off the air is a later phase, so
/// this window has no decode area — just a Bandwidth + Interleave picker, a text box, and Send,
/// with an echo of what was sent. See CLAUDE.md MT63.
/// </summary>
public partial class Mt63TransmitViewModel : ViewModelBase
{
    private const int MaxTextLength = 4000;

    private readonly SettingsService _settingsService;
    private readonly Transceiver _transceiver;
    private readonly IAudioPlayer _audioPlayer;
    private readonly AudioTransmitter _transmitter;

    [ObservableProperty] private string _sendText = "";
    [ObservableProperty] private string _sentLog = "";
    [ObservableProperty] private int _selectedBandwidth = 1000;
    [ObservableProperty] private string _selectedInterleave = "Short";
    [ObservableProperty] private bool _isSending;
    [ObservableProperty] private string _status =
        "Set the radio to USB (dial on the MT63 signal's low edge), pick Bandwidth + Interleave to match the other station, type, then Send. Both stations must use the SAME bandwidth and interleave.";

    /// Standard MT63 bandwidths, in Hz.
    public int[] Bandwidths { get; } = { 500, 1000, 2000 };
    /// Interleave depth: Short = 32 symbols, Long = 64 (more robust, more delay).
    public string[] Interleaves { get; } = { "Short", "Long" };

    public Mt63TransmitViewModel(SettingsService settingsService, Transceiver transceiver, IAudioPlayer audioPlayer)
    {
        _settingsService = settingsService;
        _transceiver = transceiver;
        _audioPlayer = audioPlayer;
        _transmitter = new AudioTransmitter(transceiver, audioPlayer);
        var settings = settingsService.Load();
        _selectedBandwidth = settings.Mt63BandwidthHz is 500 or 1000 or 2000 ? settings.Mt63BandwidthHz : 1000;
        _selectedInterleave = settings.Mt63LongInterleave ? "Long" : "Short";
    }

    /// Open the shared auto-drive / ALC calibration window.
    [RelayCommand]
    private void OpenDriveCalibration()
    {
        var vm = new AutoDriveViewModel(_settingsService, _transceiver, _audioPlayer);
        new Views.AutoDriveWindow { DataContext = vm }.Show();
    }

    private bool LongInterleave => SelectedInterleave == "Long";

    private Mt63Profile BuildProfile() => new(SelectedBandwidth, LongInterleave);

    /// Modulates the typed text to MT63 audio and transmits it in one shot (keys PTT, plays,
    /// unkeys — honoring TX-inhibit and the SWR guard). The sent text is echoed into the window.
    [RelayCommand]
    private async Task Send()
    {
        string text = SendText.TrimEnd();
        if (string.IsNullOrEmpty(text)) return;
        try
        {
            var settings = _settingsService.Load();
            settings.Mt63BandwidthHz = SelectedBandwidth;
            settings.Mt63LongInterleave = LongInterleave;
            _settingsService.Save(settings);

            string? device = string.IsNullOrWhiteSpace(settings.AudioOutputDeviceName)
                ? null : settings.AudioOutputDeviceName;
            _transmitter.Gain = settings.TxDriveGain; // apply the auto-drive/ALC calibration

            float[] audio = Mt63Transmit.TextToAudio(text, BuildProfile(), 44100, out _);
            IsSending = true;
            Status = $"Transmitting MT63-{SelectedBandwidth} {SelectedInterleave}…";
            bool sent = await _transmitter.TransmitAsync(audio, 44100, device);
            if (sent)
            {
                string line = ">> " + text + "\n";
                string combined = SentLog + line;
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
            IsSending = false;
        }
    }

    [RelayCommand]
    private void Clear() => SentLog = "";
}
