using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// One row in the Voice Keyer window: a named message and its recording state.
/// </summary>
public partial class VoiceKeyerRow : ObservableObject
{
    [ObservableProperty] private string _name;
    [ObservableProperty] private string _filePath;
    [ObservableProperty] private bool _hasRecording;
    [ObservableProperty] private bool _isRecording;

    public VoiceKeyerRow(string name, string filePath)
    {
        _name = name;
        _filePath = filePath;
        _hasRecording = HasAudio(filePath);
    }

    /// A WAV with more than just its 44-byte header counts as a real recording.
    public static bool HasAudio(string path) =>
        !string.IsNullOrWhiteSpace(path) && File.Exists(path) && new FileInfo(path).Length > 44;

    public VoiceKeyerMessage ToMessage() => new(Name, FilePath);
}

/// <summary>
/// The Voice Keyer window's view-model: record, play-to-radio, and manage named voice
/// messages. Recording captures the operator's microphone to a WAV; sending plays the
/// recording into the radio's transmit audio through <see cref="VoiceKeyer"/> (so
/// TX-Inhibit and the SWR guard gate every keying). Messages persist in AppSettings.
/// </summary>
public partial class VoiceKeyerViewModel : ObservableObject, IDisposable
{
    private readonly SettingsService _settingsService;
    private readonly Transceiver _transceiver;
    private readonly IAudioPlayer _audioPlayer;
    private readonly VoiceKeyer _keyer;
    private readonly string _storageDir;

    public ObservableCollection<VoiceKeyerRow> Messages { get; } = new();

    public ObservableCollection<string> CaptureDevices { get; } = new();

    [ObservableProperty] private string _selectedCaptureDevice = "";
    [ObservableProperty] private string _newMessageName = "";
    [ObservableProperty] private string _status =
        "Record a message (speak into your microphone), then click Send to transmit it. " +
        "Set the radio to a voice mode (USB/LSB/FM) first. Sending honors Receive-Only and the SWR guard.";

    public VoiceKeyerViewModel(SettingsService settingsService, Transceiver transceiver, IAudioPlayer audioPlayer)
    {
        _settingsService = settingsService;
        _transceiver = transceiver;
        _audioPlayer = audioPlayer;
        _keyer = new VoiceKeyer(transceiver, audioPlayer, AudioDevices.CreateCapture);

        _storageDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "IcomRigControl", "VoiceKeyer");

        var settings = settingsService.Load();
        _selectedCaptureDevice = settings.VoiceKeyerCaptureDevice ?? "";
        foreach (var m in settings.VoiceKeyerMessages)
            Messages.Add(new VoiceKeyerRow(m.Name, m.FilePath));
        if (Messages.Count == 0)
            foreach (var name in new[] { "CQ", "My Call", "Exchange", "73" })
                Messages.Add(new VoiceKeyerRow(name, PathFor(name)));

        try
        {
            foreach (var d in AudioDevices.CreateCapture().GetAvailableDevices())
                CaptureDevices.Add(d);
        }
        catch { /* capture enumeration is best-effort */ }
    }

    [RelayCommand]
    private void AddMessage()
    {
        string name = NewMessageName.Trim();
        if (string.IsNullOrEmpty(name)) { Status = "Type a name for the new message first."; return; }
        if (Messages.Any(m => string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            Status = $"A message named “{name}” already exists.";
            return;
        }
        Messages.Add(new VoiceKeyerRow(name, PathFor(name)));
        NewMessageName = "";
        Persist();
        Status = $"Added “{name}”. Click Record to record it.";
    }

    [RelayCommand]
    private void DeleteMessage(VoiceKeyerRow? row)
    {
        if (row is null) return;
        if (row.IsRecording) { _keyer.StopRecording(); }
        Messages.Remove(row);
        Persist();
        Status = $"Removed “{row.Name}”. The recording file on disk was left in place.";
    }

    /// Start recording this message (stopping any other), or stop if it's already recording.
    [RelayCommand]
    private void RecordToggle(VoiceKeyerRow? row)
    {
        if (row is null) return;

        if (row.IsRecording)
        {
            _keyer.StopRecording();
            row.IsRecording = false;
            row.HasRecording = VoiceKeyerRow.HasAudio(row.FilePath);
            Persist();
            Status = row.HasRecording
                ? $"Recorded “{row.Name}”. Click Send to transmit it."
                : $"Nothing was recorded for “{row.Name}”. Check your microphone and device.";
            return;
        }

        // Stop any other row that is recording first (one recorder at a time).
        foreach (var other in Messages.Where(m => m.IsRecording).ToList())
        {
            _keyer.StopRecording();
            other.IsRecording = false;
            other.HasRecording = VoiceKeyerRow.HasAudio(other.FilePath);
        }

        string? device = string.IsNullOrWhiteSpace(SelectedCaptureDevice) ? null : SelectedCaptureDevice;
        if (_keyer.StartRecording(row.FilePath, device))
        {
            row.IsRecording = true;
            Status = $"Recording “{row.Name}”… speak now, then click Stop.";
        }
        else
        {
            Status = "Could not start recording — check the capture device.";
        }
    }

    /// Transmit this message's recording.
    [RelayCommand]
    private async Task Send(VoiceKeyerRow? row)
    {
        if (row is null) return;
        if (row.IsRecording) { Status = "Stop recording before sending."; return; }

        var settings = _settingsService.Load();
        string? device = string.IsNullOrWhiteSpace(settings.AudioOutputDeviceName)
            ? null : settings.AudioOutputDeviceName;

        Status = $"Transmitting “{row.Name}”…";
        var result = await _keyer.SendAsync(row.ToMessage(), settings.TxDriveGain, device);
        Status = result switch
        {
            VoiceKeyerResult.Sent => $"Sent “{row.Name}”.",
            VoiceKeyerResult.Busy => "Busy transmitting — try again in a moment.",
            VoiceKeyerResult.Inhibited => "Receive-Only (TX-Inhibit) is on — nothing was transmitted.",
            VoiceKeyerResult.NoRecording => $"“{row.Name}” has no recording yet. Click Record first.",
            _ => $"Could not send “{row.Name}” (the recording may be unreadable).",
        };
    }

    partial void OnSelectedCaptureDeviceChanged(string value)
    {
        var s = _settingsService.Load();
        s.VoiceKeyerCaptureDevice = value ?? "";
        _settingsService.Save(s);
    }

    private void Persist()
    {
        var s = _settingsService.Load();
        s.VoiceKeyerMessages = Messages.Select(m => m.ToMessage()).ToList();
        _settingsService.Save(s);
    }

    private string PathFor(string name)
    {
        var safe = new string(name.Select(ch => char.IsLetterOrDigit(ch) ? ch : '_').ToArray());
        if (string.IsNullOrEmpty(safe)) safe = "message";
        return Path.Combine(_storageDir, safe + ".wav");
    }

    public void Dispose() => _keyer.Dispose();
}
