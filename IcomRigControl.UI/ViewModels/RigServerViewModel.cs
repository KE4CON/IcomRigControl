using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// "Rig Server" window: runs the Hamlib NET rigctl server against the running
/// Transceiver so other ham programs (WSJT-X, N1MM+, JTDX, fldigi, …) can use
/// IcomRigControl as their radio. Point the other program's rig control at the
/// address shown here (choose "Hamlib NET rigctl" and the host:port). Keep this
/// window open while they use it — closing it stops the server. See CLAUDE.md
/// "Rig server (Hamlib NET rigctl)".
/// </summary>
public partial class RigServerViewModel : ViewModelBase, IAsyncDisposable
{
    private readonly Transceiver _transceiver;
    private readonly RadioModel _model;
    private readonly SettingsService _settingsService;
    private RigctldServer? _server;

    [ObservableProperty] private bool _isRunning;
    [ObservableProperty] private int _port;
    [ObservableProperty] private bool _allowLan;
    [ObservableProperty] private int _clientCount;
    [ObservableProperty] private string _status =
        "Off. Start the server, then in your other program choose \"Hamlib NET rigctl\" and enter one of the addresses below.";

    public ObservableCollection<string> Urls { get; } = new();

    public RigServerViewModel(Transceiver transceiver, RadioModel model, SettingsService settingsService)
    {
        _transceiver = transceiver;
        _model = model;
        _settingsService = settingsService;
        var s = settingsService.Load();
        _port = s.RigServerPort;
        _allowLan = s.RigServerAllowLan;
        _hrdPort = s.HrdLinkPort;
    }

    [RelayCommand]
    private void Start()
    {
        if (_server is not null) return;
        try
        {
            var s = _settingsService.Load();
            s.RigServerEnabled = true;
            s.RigServerPort = Port;
            s.RigServerAllowLan = AllowLan;
            _settingsService.Save(s);

            _server = new RigctldServer(_transceiver, _model, Port, AllowLan);
            _server.ClientsChanged += OnClientsChanged;
            _server.Start();

            Urls.Clear();
            Urls.Add($"127.0.0.1:{Port}   (this computer)");
            if (AllowLan)
                foreach (string url in RigctldServer.GetLanHosts())
                    Urls.Add($"{url}:{Port}   (other computers on your network)");

            IsRunning = true;
            ClientCount = 0;
            Status = AllowLan
                ? "Running on your network. WARNING: the rigctl protocol has no password — anyone who can reach this port can retune and key your radio. Use only on a trusted network."
                : "Running on this computer only (safest). Point software on THIS PC at 127.0.0.1 and the port below.";
        }
        catch (Exception ex)
        {
            Status = $"Could not start: {ex.Message}";
            _server = null;
        }
    }

    [RelayCommand]
    private void Stop()
    {
        if (_server is not null) _server.ClientsChanged -= OnClientsChanged;
        _server?.Stop();
        _server = null;
        IsRunning = false;
        ClientCount = 0;
        var s = _settingsService.Load();
        s.RigServerEnabled = false;
        _settingsService.Save(s);
        Status = "Stopped.";
    }

    private void OnClientsChanged(object? sender, EventArgs e)
    {
        // Marshal to the UI thread; the event fires from the accept/handle tasks.
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            ClientCount = _server?.ClientCount ?? 0;
        });
    }

    // ── Ham Radio Deluxe link (for DM780) ────────────────────────────────

    private const int MaxHrdRequestLines = 200;
    private HrdRadioServer? _hrdServer;

    [ObservableProperty] private bool _isHrdRunning;
    [ObservableProperty] private int _hrdPort;
    [ObservableProperty] private int _hrdClientCount;
    [ObservableProperty] private string _hrdStatus = "Off. Not yet tried with DM780.";

    /// Each different request a connected program has sent, and the answer it got.
    public ObservableCollection<string> HrdRequests { get; } = new();

    [RelayCommand]
    private void StartHrd()
    {
        if (_hrdServer is not null) return;
        var server = new HrdRadioServer(_transceiver, HrdPort);
        try
        {
            server.Start();
        }
        catch (System.Net.Sockets.SocketException)
        {
            HrdStatus = $"Could not start: another program is using port {HrdPort}. Close HRD Rig Control and try again.";
            return;
        }
        catch (ArgumentOutOfRangeException)
        {
            HrdStatus = "Could not start: the port must be a number from 1 to 65535.";
            return;
        }

        var s = _settingsService.Load();
        s.HrdLinkPort = HrdPort;
        _settingsService.Save(s);

        server.ClientsChanged += OnHrdClientsChanged;
        server.RequestSeen += OnHrdRequestSeen;
        _hrdServer = server;
        HrdRequests.Clear();
        HrdClientCount = 0;
        IsHrdRunning = true;
        HrdStatus = $"Running on this computer only. In DM780 use address 127.0.0.1 and port {HrdPort}.";
    }

    [RelayCommand]
    private void StopHrd()
    {
        CloseHrdServer();
        IsHrdRunning = false;
        HrdClientCount = 0;
        HrdStatus = "Stopped.";
    }

    private void CloseHrdServer()
    {
        if (_hrdServer is not { } server) return;
        server.ClientsChanged -= OnHrdClientsChanged;
        server.RequestSeen -= OnHrdRequestSeen;
        server.Stop();
        _hrdServer = null;
    }

    private void OnHrdClientsChanged(object? sender, EventArgs e) =>
        Avalonia.Threading.Dispatcher.UIThread.Post(() => HrdClientCount = _hrdServer?.ClientCount ?? 0);

    private void OnHrdRequestSeen(object? sender, HrdRequestSeen seen) =>
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            if (HrdRequests.Count >= MaxHrdRequestLines) return;
            HrdRequests.Add($"{(seen.Understood ? "  " : "? ")}{seen.Request}  ->  {seen.Reply}");
        });

    public async ValueTask DisposeAsync()
    {
        CloseHrdServer();
        if (_server is not null)
        {
            _server.ClientsChanged -= OnClientsChanged;
            await _server.DisposeAsync();
        }
        _server = null;
    }
}
