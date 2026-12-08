using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;

namespace IcomRigControl.Services;

/// <summary>
/// Pure builder for Home Assistant MQTT Discovery topics and config payloads,
/// plus IcomRigControl's own state/command topic layout. No broker, no network,
/// no I/O — fully unit-testable.
///
/// GROUNDED on the Home Assistant MQTT integration "MQTT Discovery" docs:
///   discovery topic = &lt;discovery_prefix&gt;/&lt;component&gt;/&lt;object_id&gt;/config
///   (default discovery_prefix "homeassistant"); the config JSON uses the keys
///   name, unique_id, state_topic, command_topic, availability_topic,
///   payload_available/payload_not_available, unit_of_measurement, device_class,
///   options (select), payload_on/payload_off (switch), and a device{} block
///   (identifiers, name, manufacturer, model, sw_version). Discovery configs are
///   published retained; an entity is removed by publishing an empty payload to
///   its discovery topic.
/// </summary>
public static class HomeAssistantDiscovery
{
    public const string DefaultDiscoveryPrefix = "homeassistant";
    public const string DefaultBaseTopic = "icomrigcontrol";
    public const string PayloadAvailable = "online";
    public const string PayloadNotAvailable = "offline";
    public const string PayloadOn = "ON";
    public const string PayloadOff = "OFF";

    /// <summary>The modes exposed as the HA "Mode" select — exactly what Transceiver.SetModeAsync accepts.</summary>
    public static readonly IReadOnlyList<string> ModeOptions = new[]
    {
        "LSB", "USB", "AM", "CW", "RTTY", "FM", "CW-R", "RTTY-R", "DV"
    };

    /// <summary>One entity IcomRigControl exposes to Home Assistant.</summary>
    /// <param name="Key">Short topic key (also the state/command sub-topic), e.g. "frequency".</param>
    /// <param name="Component">HA component: "sensor", "binary_sensor", "select", "switch".</param>
    /// <param name="Name">Human-readable entity name shown in HA.</param>
    /// <param name="Writable">True if HA can command it (needs a command_topic).</param>
    public sealed record Entity(string Key, string Component, string Name, bool Writable);

    /// <summary>The fixed set of entities. Read-only meters as sensors; Mode as a select; PTT as a switch.</summary>
    public static readonly IReadOnlyList<Entity> Entities = new[]
    {
        new Entity("frequency", "sensor", "Frequency", false),
        new Entity("signal",    "sensor", "Signal",    false),
        new Entity("swr",       "sensor", "SWR",       false),
        new Entity("power",     "sensor", "Power output", false),
        new Entity("supply",    "sensor", "Supply voltage", false),
        new Entity("mode",      "select", "Mode",      true),
        new Entity("transmit",  "switch", "Transmit (PTT)", true),
    };

    /// <summary>Keep only characters Home Assistant and MQTT accept in an id/topic segment.</summary>
    public static string Sanitize(string? value, string fallback = "station")
    {
        if (string.IsNullOrWhiteSpace(value)) return fallback;
        var sb = new StringBuilder(value.Length);
        foreach (char c in value)
        {
            if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
            else if (c is '_' or '-') sb.Append(c);
            else sb.Append('_');
        }
        string s = sb.ToString().Trim('_');
        return string.IsNullOrEmpty(s) ? fallback : s;
    }

    /// <summary>Resolve the station id: the configured value if any, else the sanitized machine name.</summary>
    public static string StationId(string? configured)
        => Sanitize(string.IsNullOrWhiteSpace(configured) ? SafeMachineName() : configured);

    private static string SafeMachineName()
    {
        try { return Environment.MachineName; }
        catch { return "station"; }
    }

    /// <summary>The state/command topic root: "&lt;baseTopic&gt;/&lt;stationId&gt;".</summary>
    public static string BaseTopic(string? baseTopic, string stationId)
    {
        string b = Sanitize(baseTopic, DefaultBaseTopic);
        return $"{b}/{stationId}";
    }

    public static string AvailabilityTopic(string topicRoot) => $"{topicRoot}/status";
    public static string StateTopic(string topicRoot, string key) => $"{topicRoot}/{key}/state";
    public static string CommandTopic(string topicRoot, string key) => $"{topicRoot}/{key}/set";

    public static string ObjectId(string stationId, string key) => $"irc_{stationId}_{key}";

    public static string DiscoveryTopic(string discoveryPrefix, string component, string objectId)
    {
        string p = Sanitize(discoveryPrefix, DefaultDiscoveryPrefix);
        return $"{p}/{component}/{objectId}/config";
    }

    /// <summary>Build the retained discovery config JSON for one entity.</summary>
    public static string DiscoveryPayload(
        Entity entity,
        string topicRoot,
        string stationId,
        string radioModel,
        string softwareVersion)
    {
        string objectId = ObjectId(stationId, entity.Key);
        string availability = AvailabilityTopic(topicRoot);

        var device = new JsonObject
        {
            ["identifiers"] = new JsonArray($"icomrigcontrol_{stationId}"),
            ["name"] = $"IcomRigControl ({stationId})",
            ["manufacturer"] = "Icom",
            ["model"] = string.IsNullOrWhiteSpace(radioModel) ? "Icom transceiver" : radioModel,
            ["sw_version"] = string.IsNullOrWhiteSpace(softwareVersion) ? "IcomRigControl" : softwareVersion,
        };

        var cfg = new JsonObject
        {
            ["name"] = entity.Name,
            ["unique_id"] = objectId,
            ["object_id"] = objectId,
            ["availability_topic"] = availability,
            ["payload_available"] = PayloadAvailable,
            ["payload_not_available"] = PayloadNotAvailable,
            ["device"] = device,
        };

        // The current value is always published to the state topic (a select/switch reflects state too).
        cfg["state_topic"] = StateTopic(topicRoot, entity.Key);
        if (entity.Writable)
            cfg["command_topic"] = CommandTopic(topicRoot, entity.Key);

        switch (entity.Key)
        {
            case "frequency":
                cfg["unit_of_measurement"] = "MHz";
                cfg["device_class"] = "frequency";
                cfg["icon"] = "mdi:sine-wave";
                break;
            case "signal":
                cfg["unit_of_measurement"] = "dBm";
                cfg["device_class"] = "signal_strength";
                break;
            case "swr":
                cfg["icon"] = "mdi:radio-tower";
                break;
            case "power":
                cfg["unit_of_measurement"] = "%";
                cfg["icon"] = "mdi:gauge";
                break;
            case "supply":
                cfg["unit_of_measurement"] = "V";
                cfg["device_class"] = "voltage";
                break;
            case "mode":
                cfg["options"] = new JsonArray(ModeOptions.Select(m => (JsonNode)m!).ToArray());
                break;
            case "transmit":
                cfg["payload_on"] = PayloadOn;
                cfg["payload_off"] = PayloadOff;
                cfg["icon"] = "mdi:antenna";
                break;
        }

        return cfg.ToJsonString();
    }

    /// <summary>Format a state value for one entity key, invariant-culture (never a locale comma).</summary>
    public static string FormatState(string key, double value) => key switch
    {
        "frequency" => (value / 1_000_000.0).ToString("F6", CultureInfo.InvariantCulture),
        "signal" => value.ToString("F0", CultureInfo.InvariantCulture),
        "swr" => value.ToString("F2", CultureInfo.InvariantCulture),
        "power" => value.ToString("F0", CultureInfo.InvariantCulture),
        "supply" => value.ToString("F1", CultureInfo.InvariantCulture),
        _ => value.ToString(CultureInfo.InvariantCulture),
    };
}
