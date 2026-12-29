using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.CivEngine;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>One signal in the list.</summary>
public partial class PskBandRowViewModel : ObservableObject
{
    private const int TailLetters = 90;

    [ObservableProperty] private string _tone = "";
    [ObservableProperty] private string _text = "";
    [ObservableProperty] private string _state = "";
    [ObservableProperty] private bool _isCallingCq;
    [ObservableProperty] private double _strength = 1;

    public PskBandLine Line { get; private set; } = null!;

    public PskBandRowViewModel(PskBandLine line) => Take(line);

    public void Take(PskBandLine line)
    {
        const double quietLook = 0.55; // a station that has stopped is dimmed, not hidden
        Line = line;
        Tone = $"{line.FrequencyHz:0} Hz";
        Text = line.Tail(TailLetters);
        IsCallingCq = line.IsCallingCq;
        State = line.IsHeard ? "now" : line.QuietSeconds < 60 ? $"{line.QuietSeconds:0} s ago" : $"{line.QuietSeconds / 60:0} min ago";
        Strength = line.IsHeard ? 1 : quietLook;
    }
}

/// <summary>
/// "Many PSK Signals" window: lists every PSK31 or PSK63 signal in the receive audio with the end of what
/// each has said. Receive only; to answer one, "Open in PSK window" starts the PSK window on its tone.
/// </summary>
public partial class PskBandViewModel : ViewModelBase, IAsyncDisposable
{
    private readonly SettingsService _settingsService;
    private readonly Action<double, string> _openPskWindow;
    private PskBandService? _service;
    private IReadOnlyList<PskBandLine> _lines = Array.Empty<PskBandLine>();

    [ObservableProperty] private bool _isReceiving;
    [ObservableProperty] private string _selectedSpeed = PskProfile.Bpsk31.Name;
    [ObservableProperty] private bool _onlyCq;
    [ObservableProperty] private PskBandRowViewModel? _selectedRow;
    [ObservableProperty] private string _selectedText = "";
    [ObservableProperty] private string _status =
        "Set the radio to USB with its widest filter, tune to the PSK part of the band, then Start.";

    public string[] Speeds { get; } = { PskProfile.Bpsk31.Name, PskProfile.Bpsk63.Name };
    public ObservableCollection<PskBandRowViewModel> Rows { get; } = new();

    public PskBandViewModel(SettingsService settingsService, Action<double, string> openPskWindow)
    {
        _settingsService = settingsService;
        _openPskWindow = openPskWindow;
    }

    [RelayCommand]
    private void Start()
    {
        if (_service is not null) return;
        try
        {
            var settings = _settingsService.Load();
            string? device = AudioDevices.RadioAudioDevice(settings, settings.RemoteAudioCaptureDevice);
            _service = new PskBandService(AudioDevices.CreateCapture(), PskProfile.Find(SelectedSpeed));
            _service.Updated += OnUpdated;
            _service.Start(device);
            IsReceiving = true;
            Status = $"Listening for {SelectedSpeed} between 200 and 3000 Hz.";
        }
        catch (Exception ex)
        {
            StopService();
            Status = $"Could not start: {ex.Message}";
        }
    }

    [RelayCommand]
    private void Stop()
    {
        StopService();
        IsReceiving = false;
        Status = "Stopped.";
    }

    [RelayCommand]
    private void Clear()
    {
        _service?.Clear();
        Show(Array.Empty<PskBandLine>());
    }

    [RelayCommand]
    private void OpenSelected()
    {
        if (SelectedRow is not { } row) { Status = "Click a signal in the list first."; return; }
        _openPskWindow(Math.Round(row.Line.FrequencyHz), SelectedSpeed);
    }

    [RelayCommand]
    private void Save()
    {
        if (_lines.Count == 0) { Status = "Nothing read yet to save."; return; }
        try
        {
            string text = string.Join(Environment.NewLine + Environment.NewLine,
                _lines.Select(l => $"{l.FrequencyHz:0} Hz{Environment.NewLine}{l.Text.Trim()}"));
            Status = $"Saved to {DecodeLog.Save("PSK-many", text)}";
        }
        catch (Exception ex)
        {
            Status = $"Save failed: {ex.Message}";
        }
    }

    partial void OnOnlyCqChanged(bool value) => Show(_lines);
    partial void OnSelectedRowChanged(PskBandRowViewModel? value) => SelectedText = value?.Line.Text.Trim() ?? "";

    private void OnUpdated(object? sender, IReadOnlyList<PskBandLine> lines) => Dispatcher.UIThread.Post(() =>
    {
        if (_service is null) return;
        Show(lines);
        Status = $"Listening for {SelectedSpeed}. Hearing {lines.Count(l => l.IsHeard)} now, {lines.Count} in the list.";
    });

    /// Brings the rows up to date without rebuilding the list, so the chosen row stays chosen.
    internal void Show(IReadOnlyList<PskBandLine> lines)
    {
        _lines = lines;
        var wanted = OnlyCq ? lines.Where(l => l.IsCallingCq).ToList() : lines;
        for (int i = Rows.Count - 1; i >= 0; i--)
            if (wanted.All(l => l.Id != Rows[i].Line.Id)) Rows.RemoveAt(i);
        for (int i = 0; i < wanted.Count; i++)
        {
            int at = IndexOf(wanted[i].Id);
            if (at < 0) Rows.Insert(i, new PskBandRowViewModel(wanted[i]));
            else
            {
                if (at != i) Rows.Move(at, i);
                Rows[i].Take(wanted[i]);
            }
        }
        if (SelectedRow is { } row) SelectedText = row.Line.Text.Trim();
    }

    private int IndexOf(int id)
    {
        for (int i = 0; i < Rows.Count; i++) if (Rows[i].Line.Id == id) return i;
        return -1;
    }

    /// Made-up stations for the guide's picture (demo mode only).
    internal void SeedDemo()
    {
        Show(new PskBandLine[]
        {
            new(1, 612, true, 0, "CQ CQ CQ de W1AW W1AW W1AW pse k"),
            new(2, 874, true, 0, "UR RST 599 599 NAME IS SAM SAM QTH DENVER CO DENVER CO HOW COPY? BTU"),
            new(3, 1130, false, 22, "TNX FER QSO 73 73 de W1AW SK"),
            new(4, 1498, true, 0, "RIG HR IS 25 WATTS TO A DIPOLE UP 30 FT WX SUNNY"),
            new(5, 2045, true, 0, "CQ CQ de N0CALL N0CALL CQ"),
        });
        SelectedRow = Rows[1];
        Status = "Listening for PSK31. Hearing 4 now, 5 in the list.";
    }

    private void StopService()
    {
        if (_service is null) return;
        _service.Updated -= OnUpdated;
        _service.Stop();
        _service = null;
    }

    public ValueTask DisposeAsync()
    {
        StopService();
        return ValueTask.CompletedTask;
    }
}
