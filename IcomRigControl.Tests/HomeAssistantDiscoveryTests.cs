using System.Linq;
using System.Text.Json;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class HomeAssistantDiscoveryTests
{
    [Theory]
    [InlineData("My Shack!", "my_shack")]
    [InlineData("KE4CON-705", "ke4con-705")]
    [InlineData("  ", "station")]
    [InlineData("a/b c.d", "a_b_c_d")]
    public void Sanitize_KeepsOnlySafeCharacters(string input, string expected)
        => Assert.Equal(expected, HomeAssistantDiscovery.Sanitize(input));

    [Fact]
    public void StationId_UsesConfiguredValueWhenPresent()
        => Assert.Equal("shack_pi", HomeAssistantDiscovery.StationId("Shack Pi"));

    [Fact]
    public void StationId_FallsBackToMachineNameWhenBlank()
    {
        // Blank → a non-empty sanitized id (machine name), never throws.
        string id = HomeAssistantDiscovery.StationId("");
        Assert.False(string.IsNullOrWhiteSpace(id));
        Assert.DoesNotContain('/', id);
        Assert.Equal(id, id.ToLowerInvariant());
    }

    [Fact]
    public void TopicBuilders_FollowTheDocumentedLayout()
    {
        string root = HomeAssistantDiscovery.BaseTopic("icomrigcontrol", "shack");
        Assert.Equal("icomrigcontrol/shack", root);
        Assert.Equal("icomrigcontrol/shack/status", HomeAssistantDiscovery.AvailabilityTopic(root));
        Assert.Equal("icomrigcontrol/shack/frequency/state", HomeAssistantDiscovery.StateTopic(root, "frequency"));
        Assert.Equal("icomrigcontrol/shack/mode/set", HomeAssistantDiscovery.CommandTopic(root, "mode"));
        Assert.Equal("irc_shack_mode", HomeAssistantDiscovery.ObjectId("shack", "mode"));
        Assert.Equal("homeassistant/select/irc_shack_mode/config",
            HomeAssistantDiscovery.DiscoveryTopic("homeassistant", "select", "irc_shack_mode"));
    }

    [Fact]
    public void DiscoveryPayload_IsValidJsonWithDeviceAndAvailability()
    {
        var entity = HomeAssistantDiscovery.Entities.First(e => e.Key == "frequency");
        string json = HomeAssistantDiscovery.DiscoveryPayload(entity, "icomrigcontrol/shack", "shack", "IC-705", "IcomRigControl 1.2.3");
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.Equal("Frequency", root.GetProperty("name").GetString());
        Assert.Equal("irc_shack_frequency", root.GetProperty("unique_id").GetString());
        Assert.Equal("icomrigcontrol/shack/frequency/state", root.GetProperty("state_topic").GetString());
        Assert.Equal("icomrigcontrol/shack/status", root.GetProperty("availability_topic").GetString());
        Assert.Equal("online", root.GetProperty("payload_available").GetString());
        Assert.Equal("offline", root.GetProperty("payload_not_available").GetString());
        Assert.Equal("MHz", root.GetProperty("unit_of_measurement").GetString());
        Assert.Equal("frequency", root.GetProperty("device_class").GetString());

        var device = root.GetProperty("device");
        Assert.Equal("IC-705", device.GetProperty("model").GetString());
        Assert.Equal("Icom", device.GetProperty("manufacturer").GetString());
        Assert.Equal("IcomRigControl 1.2.3", device.GetProperty("sw_version").GetString());
        Assert.Contains("icomrigcontrol_shack",
            device.GetProperty("identifiers").EnumerateArray().Select(x => x.GetString()));
    }

    [Fact]
    public void DiscoveryPayload_ReadOnlySensorHasNoCommandTopic()
    {
        var entity = HomeAssistantDiscovery.Entities.First(e => e.Key == "swr");
        using var doc = JsonDocument.Parse(
            HomeAssistantDiscovery.DiscoveryPayload(entity, "r", "s", "IC-7300", "v"));
        Assert.False(doc.RootElement.TryGetProperty("command_topic", out _));
    }

    [Fact]
    public void DiscoveryPayload_ModeSelectAdvertisesEveryMode()
    {
        var entity = HomeAssistantDiscovery.Entities.First(e => e.Key == "mode");
        using var doc = JsonDocument.Parse(
            HomeAssistantDiscovery.DiscoveryPayload(entity, "r", "s", "IC-705", "v"));
        var root = doc.RootElement;

        Assert.Equal("r/mode/set", root.GetProperty("command_topic").GetString());
        var options = root.GetProperty("options").EnumerateArray().Select(x => x.GetString()!).ToList();
        Assert.Equal(HomeAssistantDiscovery.ModeOptions, options);
    }

    [Fact]
    public void DiscoveryPayload_TransmitSwitchHasOnOffPayloads()
    {
        var entity = HomeAssistantDiscovery.Entities.First(e => e.Key == "transmit");
        using var doc = JsonDocument.Parse(
            HomeAssistantDiscovery.DiscoveryPayload(entity, "r", "s", "IC-705", "v"));
        var root = doc.RootElement;
        Assert.Equal("ON", root.GetProperty("payload_on").GetString());
        Assert.Equal("OFF", root.GetProperty("payload_off").GetString());
        Assert.Equal("r/transmit/set", root.GetProperty("command_topic").GetString());
    }

    [Theory]
    [InlineData("frequency", 14074000, "14.074000")]
    [InlineData("signal", -73, "-73")]
    [InlineData("swr", 1.5, "1.50")]
    [InlineData("power", 82, "82")]
    [InlineData("supply", 13.8, "13.8")]
    public void FormatState_IsInvariantAndCorrectlyScaled(string key, double value, string expected)
        => Assert.Equal(expected, HomeAssistantDiscovery.FormatState(key, value));

    [Fact]
    public void FormatState_NeverUsesALocaleComma()
    {
        // Frequency and SWR must use a dot decimal separator regardless of the machine's culture.
        Assert.DoesNotContain(",", HomeAssistantDiscovery.FormatState("frequency", 7074000));
        Assert.DoesNotContain(",", HomeAssistantDiscovery.FormatState("swr", 2.5));
    }
}
