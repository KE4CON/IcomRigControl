using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MQTTnet;
using MQTTnet.Protocol;
using IcomRigControl.RigModel;

namespace IcomRigControl.Services;

/// <summary>
/// Immutable connection + identity settings for the Home Assistant MQTT bridge.
/// </summary>
public sealed record HaMqttConfig(
    string Broker,
    int Port,
    string Username,
    string Password,
    string BaseTopic,
    string DiscoveryPrefix,
    string StationId,
    string RadioModel,
    string SoftwareVersion);

/// <summary>
/// Publishes the radio's live state to an MQTT broker using Home Assistant's
/// MQTT Discovery convention, and accepts Mode/PTT commands back from Home
/// Assistant. Layer 3: consumes ONLY the Transceiver, so every keying path still
/// routes through <see cref="Transceiver.SetPttAsync"/> and therefore honors
/// TransmitInhibited (Receive-Only) and the SWR guard.
///
/// Resilient: all broker I/O is best-effort and never throws back into the
/// Transceiver's event dispatch (a publish failure is recorded in LastError).
/// </summary>
public sealed class HomeAssistantMqttBridge : IAsyncDisposable
{
    private readonly Transceiver _tx;
    private readonly MqttClientFactory _factory = new();
    private IMqttClient? _client;
    private string _root = "";           // "<baseTopic>/<stationId>"
    private string _stationId = "";
    private bool _eventsHooked;

    public HomeAssistantMqttBridge(Transceiver transceiver)
    {
        _tx = transceiver ?? throw new ArgumentNullException(nameof(transceiver));
    }

    /// <summary>True while the MQTT client reports a live connection.</summary>
    public bool IsConnected => _client?.IsConnected ?? false;

    /// <summary>Last broker/connection error message, or null.</summary>
    public string? LastError { get; private set; }

    /// <summary>Raised (on an arbitrary thread) when the connection state may have changed.</summary>
    public event EventHandler? ConnectionChanged;

    /// <summary>
    /// Connect to the broker, publish retained HA discovery + initial state, and
    /// subscribe to the Mode/PTT command topics. Returns true on success.
    /// </summary>
    public async Task<bool> ConnectAsync(HaMqttConfig config, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(config);
        await DisconnectAsync().ConfigureAwait(false);

        LastError = null;
        _stationId = HomeAssistantDiscovery.StationId(config.StationId);
        _root = HomeAssistantDiscovery.BaseTopic(config.BaseTopic, _stationId);
        string availability = HomeAssistantDiscovery.AvailabilityTopic(_root);

        var client = _factory.CreateMqttClient();
        client.ApplicationMessageReceivedAsync += OnMessageReceivedAsync;
        client.DisconnectedAsync += OnDisconnectedAsync;

        var builder = new MqttClientOptionsBuilder()
            .WithTcpServer(config.Broker, config.Port <= 0 ? 1883 : config.Port)
            .WithClientId($"icomrigcontrol_{_stationId}_{Guid.NewGuid():N}")
            .WithCleanSession()
            .WithWillTopic(availability)
            .WithWillPayload(HomeAssistantDiscovery.PayloadNotAvailable)
            .WithWillRetain(true)
            .WithWillQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce);

        if (!string.IsNullOrEmpty(config.Username))
            builder = builder.WithCredentials(config.Username, config.Password ?? "");

        try
        {
            var result = await client.ConnectAsync(builder.Build(), ct).ConfigureAwait(false);
            if (result.ResultCode != MqttClientConnectResultCode.Success)
            {
                LastError = $"Broker refused the connection: {result.ResultCode}.";
                await SafeDisposeClientAsync(client).ConfigureAwait(false);
                ConnectionChanged?.Invoke(this, EventArgs.Empty);
                return false;
            }
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            await SafeDisposeClientAsync(client).ConfigureAwait(false);
            ConnectionChanged?.Invoke(this, EventArgs.Empty);
            return false;
        }

        _client = client;

        try
        {
            await PublishDiscoveryAsync(config, ct).ConfigureAwait(false);
            await PublishRawAsync(availability, HomeAssistantDiscovery.PayloadAvailable, retain: true, ct).ConfigureAwait(false);
            await SubscribeCommandsAsync(ct).ConfigureAwait(false);
            PublishAllState();
            HookEvents();
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
        }

        ConnectionChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>Disconnect: unhook events, publish "offline", and dispose the client.</summary>
    public async Task DisconnectAsync()
    {
        UnhookEvents();
        var client = _client;
        _client = null;
        if (client is null) return;

        try
        {
            if (client.IsConnected)
            {
                string availability = HomeAssistantDiscovery.AvailabilityTopic(_root);
                var msg = new MqttApplicationMessageBuilder()
                    .WithTopic(availability)
                    .WithPayload(HomeAssistantDiscovery.PayloadNotAvailable)
                    .WithRetainFlag(true)
                    .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                    .Build();
                await client.PublishAsync(msg, CancellationToken.None).ConfigureAwait(false);
                await client.DisconnectAsync().ConfigureAwait(false);
            }
        }
        catch (Exception ex) { LastError = ex.Message; }
        finally { await SafeDisposeClientAsync(client).ConfigureAwait(false); }

        ConnectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private static async Task SafeDisposeClientAsync(IMqttClient? client)
    {
        if (client is null) return;
        try { client.Dispose(); } catch { /* ignore */ }
        await Task.CompletedTask;
    }

    private async Task PublishDiscoveryAsync(HaMqttConfig config, CancellationToken ct)
    {
        foreach (var entity in HomeAssistantDiscovery.Entities)
        {
            string topic = HomeAssistantDiscovery.DiscoveryTopic(config.DiscoveryPrefix, entity.Component,
                HomeAssistantDiscovery.ObjectId(_stationId, entity.Key));
            string payload = HomeAssistantDiscovery.DiscoveryPayload(entity, _root, _stationId,
                config.RadioModel, config.SoftwareVersion);
            await PublishRawAsync(topic, payload, retain: true, ct).ConfigureAwait(false);
        }
    }

    private async Task SubscribeCommandsAsync(CancellationToken ct)
    {
        var client = _client;
        if (client is null) return;
        var options = new MqttClientSubscribeOptionsBuilder()
            .WithTopicFilter(HomeAssistantDiscovery.CommandTopic(_root, "mode"))
            .WithTopicFilter(HomeAssistantDiscovery.CommandTopic(_root, "transmit"))
            .Build();
        await client.SubscribeAsync(options, ct).ConfigureAwait(false);
    }

    private async Task PublishRawAsync(string topic, string payload, bool retain, CancellationToken ct)
    {
        var client = _client;
        if (client is null || !client.IsConnected) return;
        var msg = new MqttApplicationMessageBuilder()
            .WithTopic(topic)
            .WithPayload(payload)
            .WithRetainFlag(retain)
            .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
            .Build();
        await client.PublishAsync(msg, ct).ConfigureAwait(false);
    }

    private void SafePublish(string topic, string payload)
        => _ = SafePublishAsync(topic, payload);

    private async Task SafePublishAsync(string topic, string payload)
    {
        try { await PublishRawAsync(topic, payload, retain: true, CancellationToken.None).ConfigureAwait(false); }
        catch (Exception ex) { LastError = ex.Message; }
    }

    private void PublishAllState()
    {
        PublishFrequency();
        PublishMode();
        PublishMeters();
        PublishTransmit();
    }

    private void PublishFrequency()
        => SafePublish(HomeAssistantDiscovery.StateTopic(_root, "frequency"),
                       HomeAssistantDiscovery.FormatState("frequency", _tx.FrequencyHz));

    private void PublishMode()
        => SafePublish(HomeAssistantDiscovery.StateTopic(_root, "mode"),
                       string.IsNullOrWhiteSpace(_tx.Mode) ? "USB" : _tx.Mode);

    private void PublishTransmit()
        => SafePublish(HomeAssistantDiscovery.StateTopic(_root, "transmit"),
                       _tx.PttActive ? HomeAssistantDiscovery.PayloadOn : HomeAssistantDiscovery.PayloadOff);

    private void PublishMeters()
    {
        SafePublish(HomeAssistantDiscovery.StateTopic(_root, "signal"),
                    HomeAssistantDiscovery.FormatState("signal", _tx.SMeterDbm));
        SafePublish(HomeAssistantDiscovery.StateTopic(_root, "swr"),
                    HomeAssistantDiscovery.FormatState("swr", _tx.SwrRatio));
        SafePublish(HomeAssistantDiscovery.StateTopic(_root, "power"),
                    HomeAssistantDiscovery.FormatState("power", _tx.RfPowerPercent));
        SafePublish(HomeAssistantDiscovery.StateTopic(_root, "supply"),
                    HomeAssistantDiscovery.FormatState("supply", _tx.SupplyVoltage));
    }

    private void HookEvents()
    {
        if (_eventsHooked) return;
        _tx.FrequencyChanged += OnFrequencyChanged;
        _tx.ModeChanged += OnModeChanged;
        _tx.PttChanged += OnPttChanged;
        _tx.MeterUpdated += OnMeterUpdated;
        _eventsHooked = true;
    }

    private void UnhookEvents()
    {
        if (!_eventsHooked) return;
        _tx.FrequencyChanged -= OnFrequencyChanged;
        _tx.ModeChanged -= OnModeChanged;
        _tx.PttChanged -= OnPttChanged;
        _tx.MeterUpdated -= OnMeterUpdated;
        _eventsHooked = false;
    }

    private void OnFrequencyChanged(object? sender, long hz) => PublishFrequency();
    private void OnModeChanged(object? sender, string mode) => PublishMode();
    private void OnPttChanged(object? sender, bool on) => PublishTransmit();
    private void OnMeterUpdated(object? sender, MeterSnapshot snap) => PublishMeters();

    private async Task OnDisconnectedAsync(MqttClientDisconnectedEventArgs e)
    {
        ConnectionChanged?.Invoke(this, EventArgs.Empty);
        await Task.CompletedTask;
    }

    private async Task OnMessageReceivedAsync(MqttApplicationMessageReceivedEventArgs e)
    {
        try
        {
            string topic = e.ApplicationMessage.Topic;
            string payload = e.ApplicationMessage.ConvertPayloadToString() ?? "";

            if (topic == HomeAssistantDiscovery.CommandTopic(_root, "mode"))
            {
                string mode = payload.Trim().ToUpperInvariant();
                if (HomeAssistantDiscovery.ModeOptions.Contains(mode))
                    await _tx.SetModeAsync(mode).ConfigureAwait(false);
                // Reflect the real state (the ModeChanged event will also publish once the radio replies).
                PublishMode();
            }
            else if (topic == HomeAssistantDiscovery.CommandTopic(_root, "transmit"))
            {
                bool on = payload.Trim().Equals(HomeAssistantDiscovery.PayloadOn, StringComparison.OrdinalIgnoreCase);
                // SetPttAsync refuses to key when TransmitInhibited — so an HA "ON" is silently ignored then.
                await _tx.SetPttAsync(on).ConfigureAwait(false);
                // Publish the ACTUAL keyed state so HA's switch snaps back to OFF if keying was refused.
                PublishTransmit();
            }
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await DisconnectAsync().ConfigureAwait(false);
    }
}
