using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// SSTV (Slow-Scan Television) transmit window. Picks an image file, fits it to the chosen SSTV
/// mode's frame, and sends it as audio through <see cref="AudioTransmitter"/> (so TX-inhibit and
/// the SWR guard still gate keying). Receiving has its own window; this one is just a mode picker,
/// image picker + preview, Send and Stop Sending. All timing/color is
/// grounded on the Dayton SSTV spec (see <see cref="SstvMode"/>). See CLAUDE.md SSTV.
/// </summary>
public partial class SstvTransmitViewModel : ViewModelBase
{
    private readonly SettingsService _settingsService;
    private readonly Transceiver _transceiver;
    private readonly IAudioPlayer _audioPlayer;
    private readonly AudioTransmitter _transmitter;

    private string? _imagePath;
    private CancellationTokenSource? _sending;

    [ObservableProperty] private SstvModeOption _selectedMode;
    [ObservableProperty] private Bitmap? _preview;
    [ObservableProperty] private bool _hasImage;
    [ObservableProperty] private bool _isSending;
    [ObservableProperty] private string _status =
        "Set the radio to USB. Pick an SSTV mode, choose an image, then Send. The list shows how long each mode takes — do not touch the dial while it transmits.";

    /// <summary>The transmittable SSTV modes, wrapping <see cref="SstvMode"/> for the picker.</summary>
    public SstvModeOption[] Modes { get; } =
        SstvMode.All.Select(m => new SstvModeOption(m)).ToArray();

    public SstvTransmitViewModel(SettingsService settingsService, Transceiver transceiver, IAudioPlayer audioPlayer)
    {
        _settingsService = settingsService;
        _transceiver = transceiver;
        _audioPlayer = audioPlayer;
        _transmitter = new AudioTransmitter(transceiver, audioPlayer);

        var settings = settingsService.Load();
        _selectedMode = Modes.FirstOrDefault(o => o.Mode.Id.ToString() == settings.SstvModeName) ?? Modes[0];
    }

    partial void OnSelectedModeChanged(SstvModeOption value)
    {
        // Re-fit the picked image to the new mode's aspect/size, and persist the choice.
        if (value is null) return;
        var settings = _settingsService.Load();
        settings.SstvModeName = value.Mode.Id.ToString();
        _settingsService.Save(settings);
        if (_imagePath is not null) LoadImage(_imagePath);
    }

    /// <summary>
    /// Load an image file from disk, fit it to the selected mode's frame (letterboxed on black),
    /// and show the exact letterboxed result as the preview. Called by the window code-behind
    /// after the file picker returns a path.
    /// </summary>
    public void LoadImage(string path)
    {
        try
        {
            var img = SstvImageLoader.Load(path, SelectedMode.Mode);
            Preview = SstvImageLoader.ToPreviewBitmap(img);
            _imagePath = path;
            HasImage = true;
            Status = $"Loaded {System.IO.Path.GetFileName(path)} — ready to send as {SelectedMode.Mode.DisplayName}.";
        }
        catch (Exception ex)
        {
            HasImage = false;
            _imagePath = null;
            Preview = null;
            Status = $"Could not load image: {ex.Message}";
        }
    }

    /// Shows a picture without a file, for the guide pictures. Send still asks for a real one.
    internal void SeedDemo(SstvImage picture)
    {
        Preview = SstvImageLoader.ToPreviewBitmap(picture);
        HasImage = true;
        Status = $"Loaded sunset.jpg — ready to send as {SelectedMode.Mode.DisplayName}.";
    }

    /// Open the shared auto-drive / ALC calibration window.
    [RelayCommand]
    private void OpenDriveCalibration()
    {
        var vm = new AutoDriveViewModel(_settingsService, _transceiver, _audioPlayer);
        new Views.AutoDriveWindow { DataContext = vm }.Show();
    }

    /// Encode the fitted image to SSTV audio and transmit it in one shot (keys PTT, plays,
    /// unkeys — honoring TX-inhibit and the SWR guard).
    [RelayCommand]
    private async Task Send()
    {
        if (_imagePath is null) { Status = "Pick an image first."; return; }
        try
        {
            var settings = _settingsService.Load();
            string? device = AudioDevices.RadioAudioDevice(settings, settings.AudioOutputDeviceName);
            _transmitter.Gain = settings.TxDriveGain; // apply the auto-drive/ALC calibration

            // Re-load at send time so the sent image always matches the current mode exactly.
            var img = SstvImageLoader.Load(_imagePath, SelectedMode.Mode);
            float[] audio = SstvModulator.Modulate(img, SelectedMode.Mode.Id, 44100);

            IsSending = true;
            Status = $"Transmitting {SelectedMode.Mode.DisplayName} ({SstvModeOption.Length(audio.Length / 44100.0)})… do not touch the dial.";
            using var sending = new CancellationTokenSource();
            _sending = sending;
            bool sent = await _transmitter.TransmitAsync(audio, 44100, device, stop: sending.Token);
            Status = sending.IsCancellationRequested ? "Stopped part way. The other station gets the top of the picture."
                : sent ? "Image sent." : "Busy transmitting — try again in a moment.";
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

    /// Ends a transmission early and unkeys the radio. The slowest mode takes almost 7 minutes.
    [RelayCommand]
    private void StopSending() => _sending?.Cancel();
}

/// <summary>Picker-friendly wrapper around an <see cref="SstvMode"/>.</summary>
public sealed class SstvModeOption
{
    public SstvMode Mode { get; }
    public SstvModeOption(SstvMode mode) => Mode = mode;
    public string DisplayName => $"{Mode.DisplayName} ({Mode.Width}×{Mode.Lines}, {Length(Mode.ImageSeconds)})";
    public static string Length(double seconds)
    {
        int whole = (int)Math.Round(seconds);
        return whole < 60 ? $"{whole} s" : $"{whole / 60} min {whole % 60} s";
    }
    public override string ToString() => DisplayName;
}
