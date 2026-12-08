using System;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// "Home Assistant (MQTT)" window: publishes the radio's live frequency, mode,
/// meters and transmit state to an MQTT broker using Home Assistant's MQTT
/// Discovery convention (so the entities appear in HA automatically), and lets
/// Home Assistant set the mode and key/unkey PTT. Keying still routes through the
/// Transceiver, so Receive-Only (TX Inhibit) and the SWR guard remain in force.
/// See CLAUDE.md "MQTT / Home Assistant".
/// </summary>
public partial class MqttViewModel : ViewModelBase, IAsyncDisposable
{
    private readonly Transceiver _transceiver;
    private readonly RadioModel _model;
    private readonly SettingsService _settingsService;
    private HomeAssistantMqttBridge? _bridge;

    [ObservableProperty] private bool _isConnected;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _broker = "";
    [ObservableProperty] private int _port;
    [ObservableProperty] private string _username = "";
    [ObservableProperty] private string _password = "";
    [ObservableProperty] private string _baseTopic = "";
    [ObservableProperty] private string _discoveryPrefix = "";
    [ObservableProperty] private string _stationId = "";
    [ObservableProperty] private string _status =
        "Off. Enter your Home Assistant broker (usually the HA machine, port 1883), then Connect. "
        + "The radio will appear in Home Assistant automatically.";

    public MqttViewModel(Transceiver transceiver, RadioModel model, SettingsService settingsService)
    {
        _transceiver = transceiver;
        _model = model;
        _settingsService = settingsService;

        var s = settingsService.Load();
        _broker = s.MqttBroker;
        _port = s.MqttPort <= 0 ? 1883 : s.MqttPort;
        _username = s.MqttUsername;
        _password = s.MqttPassword;
        _baseTopic = string.IsNullOrWhiteSpace(s.MqttBaseTopic)
            ? HomeAssistantDiscovery.DefaultBaseTopic : s.MqttBaseTopic;
        _discoveryPrefix = string.IsNullOrWhiteSpace(s.MqttDiscoveryPrefix)
            ? HomeAssistantDiscovery.DefaultDiscoveryPrefix : s.MqttDiscoveryPrefix;
        _stationId = s.MqttStationId;
    }

    [RelayCommand]
    private async Task Connect()
    {
        if (IsBusy || IsConnected) return;
        if (string.IsNullOrWhiteSpace(Broker))
        {
            Status = "Enter the broker address first (the computer running Home Assistant / your MQTT broker).";
            return;
        }

        IsBusy = true;
        Status = $"Connecting to {Broker}:{Port}…";
        try
        {
            // Load-then-modify so no other window's settings are lost.
            var s = _settingsService.Load();
            s.MqttEnabled = true;
            s.MqttBroker = Broker.Trim();
            s.MqttPort = Port <= 0 ? 1883 : Port;
            s.MqttUsername = Username;
            s.MqttPassword = Password;
            s.MqttBaseTopic = string.IsNullOrWhiteSpace(BaseTopic) ? HomeAssistantDiscovery.DefaultBaseTopic : BaseTopic.Trim();
            s.MqttDiscoveryPrefix = string.IsNullOrWhiteSpace(DiscoveryPrefix) ? HomeAssistantDiscovery.DefaultDiscoveryPrefix : DiscoveryPrefix.Trim();
            s.MqttStationId = StationId.Trim();
            _settingsService.Save(s);

            _bridge = new HomeAssistantMqttBridge(_transceiver);
            _bridge.ConnectionChanged += OnBridgeConnectionChanged;

            var config = new HaMqttConfig(
                Broker: s.MqttBroker,
                Port: s.MqttPort,
                Username: s.MqttUsername,
                Password: s.MqttPassword,
                BaseTopic: s.MqttBaseTopic,
                DiscoveryPrefix: s.MqttDiscoveryPrefix,
                StationId: s.MqttStationId,
                RadioModel: BandPlan.DisplayName(_model),
                SoftwareVersion: SoftwareVersion());

            bool ok = await _bridge.ConnectAsync(config);
            IsConnected = ok;
            if (ok)
            {
                string station = HomeAssistantDiscovery.StationId(s.MqttStationId);
                Status = $"Connected. The radio is published to Home Assistant as device "
                       + $"\"IcomRigControl ({station})\" — open HA → Settings → Devices & services → MQTT.";
            }
            else
            {
                Status = "Could not connect: " + (_bridge.LastError ?? "unknown error") + ".";
                await TearDownBridgeAsync();
            }
        }
        catch (Exception ex)
        {
            Status = "Could not connect: " + ex.Message + ".";
            await TearDownBridgeAsync();
            IsConnected = false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task Disconnect()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            await TearDownBridgeAsync();
            IsConnected = false;

            var s = _settingsService.Load();
            s.MqttEnabled = false;
            _settingsService.Save(s);

            Status = "Disconnected. The radio shows as unavailable in Home Assistant until you reconnect.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void OnBridgeConnectionChanged(object? sender, EventArgs e)
    {
        var bridge = _bridge;
        if (bridge is null) return;
        Dispatcher.UIThread.Post(() =>
        {
            IsConnected = bridge.IsConnected;
            if (!bridge.IsConnected && !IsBusy)
                Status = "Connection lost. " + (bridge.LastError ?? "The broker closed the connection.")
                       + " Check the broker and Connect again.";
        });
    }

    private async Task TearDownBridgeAsync()
    {
        var bridge = _bridge;
        _bridge = null;
        if (bridge is null) return;
        bridge.ConnectionChanged -= OnBridgeConnectionChanged;
        await bridge.DisposeAsync();
    }

    private static string SoftwareVersion()
    {
        try
        {
            var v = typeof(MqttViewModel).Assembly.GetName().Version;
            return v is null ? "IcomRigControl" : $"IcomRigControl {v.Major}.{v.Minor}.{v.Build}";
        }
        catch { return "IcomRigControl"; }
    }

    public async ValueTask DisposeAsync()
    {
        await TearDownBridgeAsync();
    }
}
