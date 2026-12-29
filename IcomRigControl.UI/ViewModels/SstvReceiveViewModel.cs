using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.CivEngine;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// SSTV (Slow-Scan Television) receive window: listens to the radio's RX audio, auto-detects the
/// mode from the incoming VIS header (<see cref="SstvReceiveService"/>), and paints the picture as
/// it scrolls in. Receive-only — nothing here keys the radio. A Save button writes the received
/// image to a PNG. Non-modal, so the main dashboard stays visible alongside it. See CLAUDE.md SSTV.
/// </summary>
public partial class SstvReceiveViewModel : ViewModelBase, IAsyncDisposable
{
    private readonly SettingsService _settingsService;
    private SstvReceiveService? _service;
    private SstvImage? _lastImage;

    [ObservableProperty] private bool _isReceiving;
    [ObservableProperty] private bool _hasImage;
    [ObservableProperty] private Bitmap? _image;
    [ObservableProperty] private string _modeName = "—";
    [ObservableProperty] private string _progress = "";
    [ObservableProperty] private string _status =
        "Set the radio to USB and tune to the SSTV calling frequency (e.g. 14.230 MHz). Click Start — the mode is detected automatically from the incoming signal, and the picture builds as it arrives.";

    public SstvReceiveViewModel(SettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    [RelayCommand]
    private void StartReceive()
    {
        if (_service is not null) return;
        try
        {
            var settings = _settingsService.Load();
            string? device = AudioDevices.RadioAudioDevice(settings, settings.RemoteAudioCaptureDevice);

            _service = new SstvReceiveService(AudioDevices.CreateCapture());
            _service.VisDetected += OnVisDetected;
            _service.ImageProgress += OnImageProgress;
            _service.ImageComplete += OnImageComplete;
            _service.Start(device);
            IsReceiving = true;
            ModeName = "—";
            Progress = "";
            Status = "Listening for an SSTV signal… tune a picture in and wait for the VIS tones.";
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

    /// <summary>Writes the most-recently received image to a PNG under Documents/IcomRigControl/SSTV.</summary>
    [RelayCommand]
    private void Save()
    {
        if (_lastImage is null) { Status = "No image received yet to save."; return; }
        try
        {
            string dir = Path.Combine(
                AppPaths.DataFolder, "SSTV");
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, $"SSTV_{ModeName.Replace(' ', '_')}_{DateTime.Now:yyyy-MM-dd_HHmmss}.png");
            using var bmp = SstvImageLoader.ToPreviewBitmap(_lastImage);
            bmp.Save(file, new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
            Status = $"Saved to {file}";
        }
        catch (Exception ex)
        {
            Status = $"Save failed: {ex.Message}";
        }
    }

    private void OnVisDetected(object? sender, SstvModeId mode) => Dispatcher.UIThread.Post(() =>
    {
        ModeName = SstvMode.Get(mode).DisplayName;
        Status = $"Receiving {ModeName}…";
    });

    private void OnImageProgress(object? sender, SstvProgress p) => Dispatcher.UIThread.Post(() =>
    {
        ShowImage(p);
        int pct = p.TotalLines > 0 ? p.LinesDecoded * 100 / p.TotalLines : 0;
        Progress = $"{p.LinesDecoded} / {p.TotalLines} lines ({pct}%)";
    });

    /// Shows a picture being received, for the guide pictures.
    internal void SeedDemo(SstvProgress p)
    {
        IsReceiving = true;
        OnVisDetected(this, p.Mode);
        OnImageProgress(this, p);
    }

    private void OnImageComplete(object? sender, SstvProgress p) => Dispatcher.UIThread.Post(() =>
    {
        ShowImage(p);
        Progress = $"{p.TotalLines} / {p.TotalLines} lines (100%)";
        Status = $"{SstvMode.Get(p.Mode).DisplayName} image complete — click Save to keep it. Still listening for the next picture.";
    });

    private void ShowImage(SstvProgress p)
    {
        _lastImage = p.Image;
        Image = SstvImageLoader.ToPreviewBitmap(p.Image);
        HasImage = true;
    }

    private void StopService()
    {
        if (_service is not null)
        {
            _service.VisDetected -= OnVisDetected;
            _service.ImageProgress -= OnImageProgress;
            _service.ImageComplete -= OnImageComplete;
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
