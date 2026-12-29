using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// Text Modes window (Olivia, Contestia, MFSK, DominoEX, THOR, Throb): reads the mode off the radio's receive audio and sends typed text through
/// the guarded <see cref="AudioTransmitter"/>. The modes are slow, so the window shows how long a
/// message will keep the radio transmitting and can stop it part way.
/// </summary>
public partial class OliviaViewModel : ViewModelBase, IAsyncDisposable
{
    /// The FCC wants a call sign every 10 minutes, so one message may not run longer than this.
    private const double LongestSendSeconds = 9 * 60;

    private readonly SettingsService _settingsService;
    private readonly Transceiver _transceiver;
    private readonly IAudioPlayer _audioPlayer;
    private readonly AudioTransmitter _transmitter;
    private OliviaReceiveService? _service;
    private CancellationTokenSource? _sending;

    [ObservableProperty] private bool _isReceiving;
    [ObservableProperty] private bool _isSending;
    [ObservableProperty] private string _decodedText = "";
    [ObservableProperty] private string _sendText = "";
    [ObservableProperty] private string _sendTime = "";
    [ObservableProperty] private string _selectedFamily;
    [ObservableProperty] private IReadOnlyList<string> _modes;
    [ObservableProperty] private string _selectedMode;
    [ObservableProperty] private double _centerHz;
    [ObservableProperty] private bool _weakSignals;
    [ObservableProperty] private string _signalHint = "";
    [ObservableProperty] private string _status =
        "Set the radio to USB, pick the same mode as the other station, put the signal on the Center tone, then Start.";

    public IReadOnlyList<string> Families { get; } = TextModes.Families;

    public OliviaViewModel(SettingsService settingsService, Transceiver transceiver, IAudioPlayer audioPlayer)
    {
        _settingsService = settingsService;
        _transceiver = transceiver;
        _audioPlayer = audioPlayer;
        _transmitter = new AudioTransmitter(transceiver, audioPlayer);
        var settings = settingsService.Load();
        var mode = TextModes.Find(settings.OliviaModeName, settings.OliviaCenterHz);
        _selectedFamily = mode.Family;
        _modes = NamesIn(mode.Family);
        _selectedMode = mode.Name;
        _centerHz = mode.CenterHz;
        _weakSignals = settings.OliviaWeakSignals;
    }

    private ITextMode Mode => TextModes.Find(SelectedMode, CenterHz);

    private static IReadOnlyList<string> NamesIn(string family) =>
        TextModes.All.Where(m => m.Family == family).Select(m => m.Name).ToList();

    partial void OnSelectedFamilyChanged(string value)
    {
        Modes = NamesIn(value);
        SelectedMode = TextModes.UsualIn(value);
    }

    partial void OnSendTextChanged(string value) => UpdateSendTime();
    partial void OnSelectedModeChanged(string value) => UpdateSendTime();

    private void UpdateSendTime()
    {
        string text = SendText.Trim();
        SendTime = text.Length == 0 ? "" : $"About {Duration(Mode.Seconds(text))} on the air";
    }

    private static string Duration(double seconds) =>
        seconds < 90 ? $"{seconds:0} seconds" : $"{seconds / 60:0.#} minutes";

    private AppSettings SaveChoices()
    {
        var settings = _settingsService.Load();
        settings.OliviaModeName = SelectedMode;
        settings.OliviaCenterHz = CenterHz;
        settings.OliviaWeakSignals = WeakSignals;
        _settingsService.Save(settings);
        return settings;
    }

    [RelayCommand]
    private void ToggleWeakSignals()
    {
        WeakSignals = !WeakSignals;
        if (_service is not null) _service.WeakSignals = WeakSignals;
    }

    [RelayCommand]
    private void StartReceive()
    {
        if (_service is not null) return;
        try
        {
            var settings = SaveChoices();
            _service = new OliviaReceiveService(AudioDevices.CreateCapture(), Mode) { WeakSignals = WeakSignals };
            _service.TextDecoded += OnTextDecoded;
            _service.SignalChanged += OnSignalChanged;
            _service.Start(AudioDevices.RadioAudioDevice(settings, settings.RemoteAudioCaptureDevice));
            IsReceiving = true;
            SignalHint = "Listening…";
            Status = $"Listening for {SelectedMode}. Text appears about {Duration(Mode.TextDelaySeconds)} after it was sent.";
        }
        catch (Exception ex)
        {
            StopService();
            Status = $"Could not start: {ex.Message}";
        }
    }

    [RelayCommand]
    private void StopReceive()
    {
        StopService();
        IsReceiving = false;
        SignalHint = "";
        Status = "Stopped.";
    }

    [RelayCommand]
    private void Clear() => DecodedText = "";

    [RelayCommand]
    private void Save()
    {
        if (string.IsNullOrWhiteSpace(DecodedText)) { Status = "Nothing decoded yet to save."; return; }
        try
        {
            string path = DecodeLog.Save(Mode.Family, DecodedText);
            Status = $"Saved to {path} — open it to print.";
        }
        catch (Exception ex)
        {
            Status = $"Save failed: {ex.Message}";
        }
    }

    [RelayCommand]
    private void OpenDriveCalibration()
    {
        var vm = new AutoDriveViewModel(_settingsService, _transceiver, _audioPlayer);
        new Views.AutoDriveWindow { DataContext = vm }.Show();
    }

    [RelayCommand]
    private async Task Send()
    {
        string text = SendText.Trim();
        if (text.Length == 0 || IsSending) return;
        if (_transceiver.TransmitInhibited)
        {
            Status = "Not sent: the program is set to receive only (TX Inhibit).";
            return;
        }

        var mode = Mode;
        double seconds = mode.Seconds(text);
        if (seconds > LongestSendSeconds)
        {
            Status = $"Too long: this would transmit for {Duration(seconds)}. Send it in shorter parts.";
            return;
        }

        IsSending = true;
        using var sending = new CancellationTokenSource();
        _sending = sending;
        try
        {
            var settings = SaveChoices();
            _transmitter.Gain = settings.TxDriveGain; // the auto-drive/ALC calibration
            Status = $"Transmitting {mode.Name} for about {Duration(seconds)}…";
            float[] audio = await Task.Run(() => mode.Modulate(text));
            bool sent = await _transmitter.TransmitAsync(audio, 44100,
                AudioDevices.RadioAudioDevice(settings, settings.AudioOutputDeviceName), stop: sending.Token);
            if (sending.IsCancellationRequested) Status = "Stopped part way. Your text is still in the box.";
            else if (!sent) Status = "Busy transmitting — try again in a moment.";
            else
            {
                DecodedText = ReceivedText.Append(DecodedText,
                    (DecodedText.Length > 0 ? "\n" : "") + ">> " + text + "\n");
                SendText = "";
                Status = "Sent.";
            }
        }
        catch (Exception ex)
        {
            Status = sending.IsCancellationRequested ? "Stopped part way. Your text is still in the box." : $"Send error: {ex.Message}";
        }
        finally
        {
            _sending = null;
            IsSending = false;
        }
    }

    /// Ends the audio; the transmitter then unkeys the radio.
    [RelayCommand]
    private void StopSending() => _sending?.Cancel();

    private void OnTextDecoded(object? sender, string text) =>
        Dispatcher.UIThread.Post(() => DecodedText = ReceivedText.Append(DecodedText, text));

    private void OnSignalChanged(object? sender, OliviaSignal signal) => Dispatcher.UIThread.Post(() =>
    {
        if (!IsReceiving) return;
        if (!signal.Copying) { SignalHint = "Listening…"; return; }
        double off = Math.Abs(signal.OffsetHz);
        string tuning = off < 1 ? "on center" : $"{off:0} Hz {(signal.OffsetHz > 0 ? "above" : "below")} center";
        SignalHint = $"Copying ✓  strength {signal.SignalToNoise:0.0}, {tuning}";
    });

    private void StopService()
    {
        if (_service is null) return;
        _service.TextDecoded -= OnTextDecoded;
        _service.SignalChanged -= OnSignalChanged;
        _service.Stop();
        _service = null;
    }

    public ValueTask DisposeAsync()
    {
        StopService();
        StopSending();
        return ValueTask.CompletedTask;
    }
}
