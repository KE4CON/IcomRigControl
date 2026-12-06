using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// FT8 Traffic monitor: listens to WSJT-X's native UDP feed and shows the live
/// decode stream ("band activity") inside IcomRigControl — who is calling CQ,
/// their grid and DXCC entity, the real RF frequency, and the signal report.
/// It is strictly RECEIVE-ONLY: it opens a UDP socket and reads WSJT-X's
/// broadcasts; it never transmits, touches the radio, or replies to WSJT-X.
/// </summary>
public partial class Ft8TrafficViewModel : ViewModelBase, IDisposable
{
    private readonly SettingsService _settingsService;
    private readonly List<TrafficRow> _all = new();
    private WsjtxTrafficMonitor? _monitor;
    private const int MaxRows = 500;

    /// The decodes currently shown (subject to the CQ-only filter), newest first.
    public ObservableCollection<TrafficRow> Decodes { get; } = new();

    [ObservableProperty] private bool _isRunning;
    [ObservableProperty] private int _port;
    [ObservableProperty] private string _address = "";
    [ObservableProperty] private bool _cqOnly;
    [ObservableProperty] private int _cqCount;
    [ObservableProperty] private string _status =
        "Not listening. In WSJT-X: Settings → Reporting → enable \"Accept UDP requests\" and set the UDP Server port (default 2237), then Start.";
    [ObservableProperty] private string _context = "Waiting for WSJT-X…";

    public Ft8TrafficViewModel(SettingsService settingsService)
    {
        _settingsService = settingsService;
        var s = settingsService.Load();
        _port = s.WsjtxTrafficPort;
        _address = s.WsjtxTrafficAddress;
    }

    partial void OnPortChanged(int value)
    {
        var s = _settingsService.Load();
        s.WsjtxTrafficPort = value;
        _settingsService.Save(s);
    }

    partial void OnAddressChanged(string value)
    {
        var s = _settingsService.Load();
        s.WsjtxTrafficAddress = value?.Trim() ?? "";
        _settingsService.Save(s);
    }

    partial void OnCqOnlyChanged(bool value) => Refilter();

    [RelayCommand]
    private void Start()
    {
        if (_monitor is not null) return;
        _monitor = new WsjtxTrafficMonitor(Port, string.IsNullOrWhiteSpace(Address) ? null : Address.Trim());
        _monitor.DecodeReceived += OnDecode;
        _monitor.StatusReceived += OnStatus;
        _monitor.WsjtxClosed += OnWsjtxClosed;
        _monitor.ErrorRecorded += OnError;
        _monitor.Start();
        IsRunning = _monitor.IsRunning;
        if (IsRunning)
        {
            string where = string.IsNullOrWhiteSpace(Address) ? $"port {Port}" : $"{Address.Trim()}:{Port}";
            Status = $"Listening on {where}. Decodes from WSJT-X will appear below.";
        }
        else
        {
            // Start() recorded the reason via ErrorRecorded; leave _monitor so Stop cleans up.
            Status = $"Could not open UDP port {Port}. Is another program (or WSJT-X itself) already using it?";
        }
    }

    [RelayCommand]
    private void Stop()
    {
        StopMonitor();
        IsRunning = false;
        Status = "Stopped.";
    }

    [RelayCommand]
    private void Clear()
    {
        _all.Clear();
        Decodes.Clear();
        CqCount = 0;
    }

    /// Opens the station of interest on QRZ.com in the default browser (a lookup,
    /// not a map — FT8 stations aren't position beacons).
    [RelayCommand]
    private void OpenQrz(TrafficRow? row)
    {
        if (row?.Call is not { Length: > 0 } call) return;
        try
        {
            // The callsign comes off-air via WSJT-X (untrusted) — URL-encode it.
            string encoded = Uri.EscapeDataString(call);
            Process.Start(new ProcessStartInfo($"https://www.qrz.com/db/{encoded}") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Status = $"Could not open QRZ: {ex.Message}";
        }
    }

    private void OnDecode(object? sender, TrafficDecode d) =>
        Dispatcher.UIThread.Post(() => Ingest(d));

    private void OnStatus(object? sender, WsjtxStatus s) =>
        Dispatcher.UIThread.Post(() =>
        {
            string freq = s.DialFrequencyHz > 0
                ? $"{OperatingProfiles.FormatFrequency((long)s.DialFrequencyHz)} MHz"
                : "—";
            string mode = string.IsNullOrEmpty(s.Mode) ? "" : $" · {s.Mode}";
            string tx = s.Transmitting ? "  ▲ TX" : s.Decoding ? "  … decoding" : "";
            Context = $"WSJT-X: {freq}{mode}{tx}";
        });

    private void OnWsjtxClosed(object? sender, EventArgs e) =>
        Dispatcher.UIThread.Post(() => Context = "WSJT-X closed.");

    private void OnError(object? sender, string message) =>
        Dispatcher.UIThread.Post(() => Status = message);

    private void Ingest(TrafficDecode d)
    {
        string freqDisplay = d.FrequencyHz > 0
            ? OperatingProfiles.FormatFrequency((long)Math.Round(d.FrequencyHz))
            : "—";
        var row = new TrafficRow(
            TimeUtc: FormatTime(d.Time),
            Snr: d.Snr,
            FrequencyDisplay: freqDisplay,
            AudioOffsetHz: (int)d.AudioOffsetHz,
            IsCq: d.IsCq,
            Call: d.Call,
            Grid: d.Grid ?? "",
            Entity: d.Entity,
            Message: d.Message);

        _all.Insert(0, row);
        if (_all.Count > MaxRows) _all.RemoveAt(_all.Count - 1);
        if (row.IsCq) CqCount++;

        if (!CqOnly || row.IsCq)
        {
            Decodes.Insert(0, row);
            while (Decodes.Count > MaxRows) Decodes.RemoveAt(Decodes.Count - 1);
        }
    }

    private void Refilter()
    {
        Decodes.Clear();
        foreach (var row in _all)
            if (!CqOnly || row.IsCq)
                Decodes.Add(row);
    }

    private static string FormatTime(TimeSpan t)
    {
        // WSJT-X sends the decode's UTC time-of-day.
        var tod = t < TimeSpan.Zero ? TimeSpan.Zero : t;
        return $"{(int)tod.TotalHours % 24:00}:{tod.Minutes:00}:{tod.Seconds:00}";
    }

    private void StopMonitor()
    {
        if (_monitor is null) return;
        _monitor.DecodeReceived -= OnDecode;
        _monitor.StatusReceived -= OnStatus;
        _monitor.WsjtxClosed -= OnWsjtxClosed;
        _monitor.ErrorRecorded -= OnError;
        _monitor.Dispose();
        _monitor = null;
    }

    public void Dispose() => StopMonitor();
}

/// One decoded signal shown in the FT8 Traffic list.
public record TrafficRow(
    string TimeUtc,
    int Snr,
    string FrequencyDisplay,
    int AudioOffsetHz,
    bool IsCq,
    string? Call,
    string Grid,
    string Entity,
    string Message);
