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

    public async ValueTask DisposeAsync()
    {
        if (_server is not null)
        {
            _server.ClientsChanged -= OnClientsChanged;
            await _server.DisposeAsync();
        }
        _server = null;
    }
}
