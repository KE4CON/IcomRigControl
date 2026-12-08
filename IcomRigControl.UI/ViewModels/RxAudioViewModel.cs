using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// RX Audio EQ &amp; Notch window: a software receive-audio tone shaper. It captures the
/// radio's RX audio from the USB sound card, runs it through a three-band equalizer and a
/// switchable heterodyne notch, and plays the shaped result to the PC speakers — so the
/// operator can tailor the receive tone and kill a tuning whistle without touching the
/// radio's own DSP. RECEIVE-ONLY: it listens and plays, never keys the radio. Controls are
/// live — moving a slider re-shapes the running audio without a restart. Non-modal, so the
/// dashboard stays visible. See CLAUDE.md RX EQ/notch.
/// </summary>
public partial class RxAudioViewModel : ViewModelBase, IAsyncDisposable
{
    private readonly SettingsService _settingsService;
    private RxAudioProcessorService? _service;

    [ObservableProperty] private bool _isRunning;
    [ObservableProperty] private double _lowDb;
    [ObservableProperty] private double _midDb;
    [ObservableProperty] private double _highDb;
    [ObservableProperty] private bool _notchEnabled;
    [ObservableProperty] private double _notchHz = 1000;
    [ObservableProperty] private bool _notchAuto;
    [ObservableProperty] private string? _selectedCaptureDevice;
    [ObservableProperty] private string _status =
        "Pick the radio's USB audio as the input, then Start. The processed receive audio plays out your computer's default speakers/headphones. This only shapes what you hear — it never transmits and never changes the radio.";
    [ObservableProperty] private string _notchReadout = "";

    public ObservableCollection<string> CaptureDevices { get; } = new();

    public RxAudioViewModel(SettingsService settingsService)
    {
        _settingsService = settingsService;
        try
        {
            var s = _settingsService.Load();
            LowDb = s.RxEqLowDb; MidDb = s.RxEqMidDb; HighDb = s.RxEqHighDb;
            NotchEnabled = s.RxEqNotchEnabled; NotchHz = s.RxEqNotchHz; NotchAuto = s.RxEqNotchAuto;
            SelectedCaptureDevice = string.IsNullOrWhiteSpace(s.RxEqCaptureDevice) ? null : s.RxEqCaptureDevice;
        }
        catch { /* keep defaults */ }

        try
        {
            foreach (string d in AudioDevices.CreateCapture().GetAvailableDevices()) CaptureDevices.Add(d);
        }
        catch { /* device enumeration is best-effort */ }
    }

    private RxAudioSettings Snapshot() =>
        new(LowDb, MidDb, HighDb, NotchEnabled, NotchHz, NotchAuto);

    // Persist the current controls (load-then-modify, so other windows' settings survive).
    private void Persist()
    {
        try
        {
            var s = _settingsService.Load();
            s.RxEqLowDb = LowDb; s.RxEqMidDb = MidDb; s.RxEqHighDb = HighDb;
            s.RxEqNotchEnabled = NotchEnabled; s.RxEqNotchHz = NotchHz; s.RxEqNotchAuto = NotchAuto;
            s.RxEqCaptureDevice = SelectedCaptureDevice ?? "";
            _settingsService.Save(s);
        }
        catch { /* best-effort */ }
    }

    [RelayCommand]
    private void Start()
    {
        if (_service is not null) return;
        try
        {
            Persist();
            var s = _settingsService.Load();
            string? inDev = string.IsNullOrWhiteSpace(SelectedCaptureDevice) ? null : SelectedCaptureDevice;
            string? outDev = string.IsNullOrWhiteSpace(s.RxEqOutputDevice) ? null : s.RxEqOutputDevice;

            _service = new RxAudioProcessorService(AudioDevices.CreateCapture(), AudioDevices.CreateStreamOutput());
            _service.NotchMoved += OnNotchMoved;
            _service.Start(Snapshot(), inDev, outDev);
            IsRunning = true;
            Status = "Listening — shaping the receive audio to your speakers. Adjust the sliders and notch live.";
            UpdateNotchReadout();
        }
        catch (Exception ex)
        {
            Status = $"Could not start: {ex.Message}";
        }
    }

    [RelayCommand]
    private void Stop()
    {
        StopService();
        IsRunning = false;
        Status = "Stopped.";
    }

    [RelayCommand]
    private void Flatten()
    {
        LowDb = 0; MidDb = 0; HighDb = 0;   // OnChanged handlers apply + persist
    }

    private void OnNotchMoved(object? sender, double hz) => Dispatcher.UIThread.Post(UpdateNotchReadout);

    private void UpdateNotchReadout()
    {
        if (_service is { } svc && NotchEnabled)
            NotchReadout = NotchAuto
                ? $"Auto-notch parked at {svc.CurrentNotchHz:F0} Hz"
                : $"Notch at {NotchHz:F0} Hz";
        else
            NotchReadout = "";
    }

    // Any control change is pushed to the running service live and persisted.
    partial void OnLowDbChanged(double value) => ApplyLive();
    partial void OnMidDbChanged(double value) => ApplyLive();
    partial void OnHighDbChanged(double value) => ApplyLive();
    partial void OnNotchEnabledChanged(bool value) => ApplyLive();
    partial void OnNotchHzChanged(double value) => ApplyLive();
    partial void OnNotchAutoChanged(bool value) => ApplyLive();

    private void ApplyLive()
    {
        _service?.Apply(Snapshot());
        Persist();
        UpdateNotchReadout();
    }

    private void StopService()
    {
        if (_service is not null)
        {
            _service.NotchMoved -= OnNotchMoved;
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
