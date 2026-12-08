using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// "Winlink" window — the cockpit for the bundled Pat engine (radio email + ICS/Winlink
/// forms). It owns the native chrome: the transport picker (Pactor ▸ VARA ▸ Telnet, platform-
/// gated), a readiness check with a plain-language reason, Start/Stop of the Pat helper,
/// a live connected/dialing status read from Pat's HTTP API, and an "Open Winlink" button
/// that opens Pat's own web GUI (compose/forms) in the default browser.
///
/// Layering: this is a Layer-4 view-model over the Layer-3 <see cref="WinlinkService"/> and
/// the pure <see cref="WinlinkTransports"/> policy. CAT/PTT for a real session goes through
/// Pat's hamlib config → IcomRigControl's Rig Server, so TX-Inhibit + the SWR guard still
/// apply; this window never keys the radio itself.
///
/// VARA owns the PC sound card for a whole session, and only one program can hold it, so when
/// a VARA session goes live the window shows an unmissable banner telling the operator to stop
/// IcomRigControl's own audio features (the decoders, Band DVR, Remote Audio) until it ends.
/// </summary>
public partial class WinlinkViewModel : ViewModelBase, IDisposable
{
    private readonly SettingsService _settingsService;
    private readonly int _rigServerPort;
    private readonly WinlinkService _winlink;
    private readonly DispatcherTimer _poll;
    private readonly bool _isWindows = OperatingSystem.IsWindows();

    public ObservableCollection<WinlinkTransport> Transports { get; } = new();

    [ObservableProperty] private WinlinkTransport _selectedTransport;
    [ObservableProperty] private string _readiness = "";
    [ObservableProperty] private bool _isReady;
    [ObservableProperty] private bool _isRunning;
    [ObservableProperty] private bool _isConnected;
    [ObservableProperty] private string _sessionStatus = "Pat is not running.";
    [ObservableProperty] private string _status = "";
    [ObservableProperty] private bool _soundCardWarning;
    [ObservableProperty] private string _patPath = "";
    [ObservableProperty] private string _pactorPort = "";
    [ObservableProperty] private int _pactorBaud = 57600;
    [ObservableProperty] private string _webUrl = "";
    [ObservableProperty] private bool _pactorSettingsVisible;
    [ObservableProperty] private bool _varaSettingsVisible;

    public WinlinkViewModel(SettingsService settingsService)
    {
        _settingsService = settingsService;
        var s = settingsService.Load();
        _rigServerPort = s.RigServerPort;
        // Prefer a Pat the operator already set; otherwise fall back to a copy bundled with the app.
        _patPath = !string.IsNullOrWhiteSpace(s.PatPath) ? s.PatPath : (PatConfigWriter.BundledPatPath() ?? "");
        _pactorPort = s.WinlinkPactorPort;
        _pactorBaud = s.WinlinkPactorBaud <= 0 ? 57600 : s.WinlinkPactorBaud;

        foreach (var t in WinlinkTransports.Available(_isWindows))
            Transports.Add(t);

        _selectedTransport = Enum.TryParse<WinlinkTransport>(s.WinlinkTransport, out var saved) && Transports.Contains(saved)
            ? saved
            : Transports.FirstOrDefault();

        _webUrl = $"http://localhost:{(s.WinlinkHttpPort <= 0 ? 8080 : s.WinlinkHttpPort)}";

        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        _winlink = new WinlinkService(http, $"localhost:{(s.WinlinkHttpPort <= 0 ? 8080 : s.WinlinkHttpPort)}")
        {
            SelectedTransport = _selectedTransport,
        };
        _winlink.SoundCardInUseChanged += OnSoundCardInUseChanged;

        UpdateTransportVisibility();
        RefreshReadiness();

        _poll = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _poll.Tick += async (_, _) => await PollAsync();
        _poll.Start();
    }

    partial void OnSelectedTransportChanged(WinlinkTransport value)
    {
        _winlink.SelectedTransport = value;
        var s = _settingsService.Load();
        s.WinlinkTransport = value.ToString();
        _settingsService.Save(s);
        UpdateTransportVisibility();
        RefreshReadiness();
    }

    private void UpdateTransportVisibility()
    {
        PactorSettingsVisible = SelectedTransport == WinlinkTransport.Pactor;
        VaraSettingsVisible = SelectedTransport is WinlinkTransport.VaraHf or WinlinkTransport.VaraFm;
    }

    public string DisplayName(WinlinkTransport t) => WinlinkTransports.DisplayName(t);

    [RelayCommand]
    private void RefreshReadiness()
    {
        var prereq = ProbePrerequisites(SelectedTransport);
        var r = WinlinkTransports.CheckReadiness(SelectedTransport, _isWindows, prereq);
        IsReady = r.Ready;
        Readiness = r.Message;
    }

    /// <summary>
    /// Best-effort, honest probe of the one prerequisite the selected transport needs. The
    /// UI sees the real world; the readiness RULE over it is the pure <see cref="WinlinkTransports"/>.
    /// </summary>
    private TransportPrerequisites ProbePrerequisites(WinlinkTransport t)
    {
        switch (t)
        {
            case WinlinkTransport.Pactor:
                // An SCS modem shows up as a serial port. We can't tell an SCS port from any
                // other, so "a serial port exists" is the honest best we can check here.
                bool anyPort = false;
                try { anyPort = SerialPorts.List().Count > 0; } catch { }
                return new TransportPrerequisites(ScsSerialPortPresent: anyPort);

            case WinlinkTransport.VaraHf:
            case WinlinkTransport.VaraFm:
                bool vara = false;
                if (_isWindows)
                {
                    try
                    {
                        vara = Process.GetProcesses().Any(p =>
                        {
                            try { return p.ProcessName.StartsWith("VARA", StringComparison.OrdinalIgnoreCase); }
                            catch { return false; }
                        });
                    }
                    catch { }
                }
                return new TransportPrerequisites(VaraRunning: vara);

            case WinlinkTransport.Telnet:
                bool net = false;
                try { net = NetworkInterface.GetIsNetworkAvailable(); } catch { }
                return new TransportPrerequisites(InternetReachable: net);

            default:
                return new TransportPrerequisites();
        }
    }

    [RelayCommand]
    private void Start()
    {
        if (IsRunning) return;
        if (string.IsNullOrWhiteSpace(PatPath) || !System.IO.File.Exists(PatPath))
        {
            Status = "Set the path to the Pat program first (the 'pat' executable).";
            return;
        }

        // Persist the Pactor serial settings the operator entered.
        var s = _settingsService.Load();
        s.PatPath = PatPath;
        s.WinlinkPactorPort = PactorPort;
        s.WinlinkPactorBaud = PactorBaud <= 0 ? 57600 : PactorBaud;
        _settingsService.Save(s);

        // Point Pat at IcomRigControl (identity + Rig Server + the selected transport),
        // preserving every Pat setting we don't own.
        string? configPath = PatConfigWriter.DefaultConfigPath();
        if (configPath is null)
        {
            Status = "Could not work out where Pat keeps its settings on this computer.";
            return;
        }

        var input = new PatConfigInput
        {
            MyCall = s.MyCallsign,
            Locator = s.MyGrid,
            HttpAddr = $"localhost:{(s.WinlinkHttpPort <= 0 ? 8080 : s.WinlinkHttpPort)}",
            RigctldAddress = $"localhost:{_rigServerPort}",
            Transport = SelectedTransport,
            PactorPath = PactorPort,
            PactorBaud = PactorBaud <= 0 ? 57600 : PactorBaud,
            VaraAddr = string.IsNullOrWhiteSpace(s.WinlinkVaraAddr) ? "localhost:8300" : s.WinlinkVaraAddr,
            VaraBandwidth = s.WinlinkVaraBandwidth,
            VaraPttControl = true,
        };

        var (outcome, _, message) = PatConfigWriter.Configure(configPath, input);
        if (outcome == PatConfigWriter.Result.InvalidJson)
        {
            Status = message ?? "Pat's settings file is not valid — not touching it. Open Pat once to repair it.";
            return;
        }

        if (!_winlink.StartPat(PatPath, configPath))
        {
            Status = "Could not start Pat. Check the path to the program.";
            return;
        }

        IsRunning = true;
        Status = "Pat started. " + (message ?? "");
        SessionStatus = "Starting Pat…";
    }

    [RelayCommand]
    private void Stop()
    {
        _winlink.StopPat();
        _winlink.NotifyStatus(null);   // treat as disconnected → resume our audio
        IsRunning = false;
        IsConnected = false;
        SessionStatus = "Pat is not running.";
        Status = "Pat stopped.";
    }

    /// <summary>Open Pat's own web GUI (where you compose messages and fill Winlink forms) in the default browser.</summary>
    [RelayCommand]
    private void OpenWinlink()
    {
        try
        {
            Process.Start(new ProcessStartInfo(WebUrl) { UseShellExecute = true });
            Status = $"Opened {WebUrl} in your browser.";
        }
        catch (Exception ex)
        {
            Status = $"Could not open the browser: {ex.Message}";
        }
    }

    private async Task PollAsync()
    {
        if (!IsRunning) return;
        PatStatus? st = await _winlink.GetStatusAsync(CancellationToken.None);
        _winlink.NotifyStatus(st);   // drives the sound-card arbitration

        if (st is null)
        {
            IsConnected = false;
            SessionStatus = _winlink.IsPatRunning ? "Pat is starting up…" : "Pat is not responding.";
            if (!_winlink.IsPatRunning) IsRunning = false;
            return;
        }

        IsConnected = st.Connected;
        SessionStatus = st.Connected
            ? $"Connected to {(string.IsNullOrWhiteSpace(st.RemoteAddr) ? "a station" : st.RemoteAddr)}."
            : st.Dialing ? "Calling…"
            : "Ready. Open Winlink to send or receive, or start a session.";
    }

    private void OnSoundCardInUseChanged(bool inUse)
    {
        Dispatcher.UIThread.Post(() => SoundCardWarning = inUse);
    }

    public void Dispose()
    {
        _poll.Stop();
        _winlink.SoundCardInUseChanged -= OnSoundCardInUseChanged;
        _winlink.Dispose();
    }
}
