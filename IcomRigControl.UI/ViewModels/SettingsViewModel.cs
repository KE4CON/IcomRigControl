using System;
using System.Linq;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.Services;
using IcomRigControl.UI.Theming;

namespace IcomRigControl.UI.ViewModels;

public partial class SettingsViewModel : ViewModelBase
{
    /// Raised after a successful save, so the View can close the window.
    public event EventHandler? RequestClose;

    private readonly SettingsService _settingsService;
    private readonly IAudioPlayer _audioPlayer = AudioDevices.CreatePlayer();

    // ── Radio model ──────────────────────────────────────────────────────
    [ObservableProperty]
    private string _selectedRadioModel = "IC7300";

    // Names match the RadioModel enum exactly so they parse back with no mapping.
    public List<string> AvailableRadioModels { get; } = new() { "IC7300", "IC7300MK2", "IC705" };

    // ── Appearance / theme ───────────────────────────────────────────────
    // Picked here (and only here); applied to the whole app live on Save.
    public List<string> AvailableThemeModes { get; } = new() { "Light", "Dark" };

    [ObservableProperty]
    private string _selectedThemeMode = "Light";

    // Shown as friendly labels; mapped to internal style keys on save/load.
    public List<string> AvailableThemeStyles { get; } =
        ThemeManager.Styles.Select(s => s.Label).ToList();

    [ObservableProperty]
    private string _selectedThemeStyle = "Soft raised";

    public List<string> AvailableAccentColors { get; } =
        ThemeManager.Accents.Select(a => a.Name).ToList();

    [ObservableProperty]
    private string _selectedAccentColor = "Amber";

    // Main-window layout (AppSettings.MainLayout): shown as friendly labels.
    public const string ClassicLayoutLabel = "Classic front panel";
    public const string ConsoleLayoutLabel = "Console (big display, meters, dial and knobs)";
    public List<string> AvailableMainLayouts { get; } = new() { ClassicLayoutLabel, ConsoleLayoutLabel };

    [ObservableProperty]
    private string _selectedMainLayout = ClassicLayoutLabel;

    // Console SIGNAL box (AppSettings.SignalMeterStyle): the segmented bar or a needle meter.
    public const string BarMeterLabel = "Bar (segments)";
    public const string NeedleMeterLabel = "Needle meter";
    public List<string> AvailableSignalMeters { get; } = new() { BarMeterLabel, NeedleMeterLabel };

    [ObservableProperty]
    private string _selectedSignalMeter = BarMeterLabel;

    // Custom LIGHT-mode page background, chosen from the color wheel below. When
    // the toggle is off the style's own light background (warm sand for Soft) is
    // used. Only meaningful in Light mode; Dark mode and the Night style ignore it.
    [ObservableProperty]
    private bool _useCustomLightBackground;

    [ObservableProperty]
    private Color _customLightBackgroundColor = Color.Parse("#e1d4b7"); // warm sand default

    private static string StyleKeyFromLabel(string label)
    {
        foreach (var s in ThemeManager.Styles)
            if (s.Label == label) return s.Key;
        return "Soft";
    }

    private static string StyleLabelFromKey(string key)
    {
        foreach (var s in ThemeManager.Styles)
            if (string.Equals(s.Key, key, StringComparison.OrdinalIgnoreCase)) return s.Label;
        return "Soft raised";
    }

    // ── My Station (location / contest identity) ─────────────────────────
    // Used to pre-fill contest exchanges and for location-derived features. Set
    // explicitly (not inferred from the callsign — a 4-land call can live anywhere).
    [ObservableProperty]
    private string _myCallsign = "";

    [ObservableProperty]
    private string _myState = "";

    [ObservableProperty]
    private string _mySection = "";

    [ObservableProperty]
    private string _myGrid = "";

    // ── Phase 9: Connection mode ────────────────────────────────────────
    [ObservableProperty]
    private string _connectionMode = "Demo";

    public List<string> AvailableConnectionModes { get; } = new() { "Demo", "Serial", "Network", "Remote" };

    [ObservableProperty]
    private string _serialPortName = "";

    // Serial ports the OS currently sees. Refreshable, since plugging/unplugging a
    // USB radio changes what's available.
    public System.Collections.ObjectModel.ObservableCollection<string> AvailablePorts { get; } = new();

    [RelayCommand]
    private void RefreshPorts()
    {
        AvailablePorts.Clear();
        foreach (string p in SerialPorts.List()) AvailablePorts.Add(p);
    }

    [ObservableProperty]
    private string _remoteHost = "";

    [ObservableProperty]
    private int _remotePort = 7300;

    [ObservableProperty]
    private string _remoteAuthToken = "";

    // Network (Icom LAN) mode — the radio's own Ethernet / Wi-Fi port.
    [ObservableProperty]
    private string _icomLanHost = "";

    [ObservableProperty]
    private int _icomLanControlPort = 50001;

    [ObservableProperty]
    private string _icomLanUser = "";

    [ObservableProperty]
    private string _icomLanPassword = "";

    // ── SWR protection (rig-saver) ───────────────────────────────────────
    [ObservableProperty]
    private bool _swrGuardEnabled;

    [ObservableProperty]
    private double _swrGuardThreshold = 3.0;

    // ── Voice announcements ──────────────────────────────────────────────
    // The master on/off lives on the dashboard; these choose WHAT is spoken.
    [ObservableProperty]
    private bool _voiceAnnounceFrequency = true;

    [ObservableProperty]
    private bool _voiceAnnounceIdReminder = true;

    [ObservableProperty]
    private bool _voiceAnnounceAlerts = true;

    // ── Phone push alerts (ntfy.sh) ──────────────────────────────────────
    [ObservableProperty]
    private bool _pushEnabled;

    [ObservableProperty]
    private string _pushTopic = "";

    // ── Phase 10: APRS beacon settings ──────────────────────────────────
    [ObservableProperty]
    private string _aprsCallsign = "";

    [ObservableProperty]
    private int _aprsSsid = 9;

    [ObservableProperty]
    private string _aprsSymbolTable = "/";

    [ObservableProperty]
    private string _aprsSymbolCode = ">";

    [ObservableProperty]
    private string _aprsComment = "";

    [ObservableProperty]
    private double _aprsLatitude;

    [ObservableProperty]
    private double _aprsLongitude;

    [ObservableProperty]
    private string _audioOutputDeviceName = "";

    [ObservableProperty]
    private int _aprsBeaconIntervalMinutes = 10;

    public List<string> AvailableAudioDevices { get; }

    [ObservableProperty]
    private string _callsignLookupSource = "Callook";

    public List<string> AvailableLookupSources { get; } = new() { "Callook", "QRZ", "HamQTH" };

    [ObservableProperty]
    private string _qrzUsername = "";

    [ObservableProperty]
    private string _qrzPassword = "";

    [ObservableProperty]
    private string _hamQthUsername = "";

    [ObservableProperty]
    private string _hamQthPassword = "";

    [ObservableProperty]
    private string _tqslExecutablePath = "";

    [ObservableProperty]
    private bool _hrdBridgeEnabled;

    [ObservableProperty]
    private string _hrdDatabasePath = "";

    [ObservableProperty]
    private bool _n1mmSendEnabled;

    [ObservableProperty]
    private bool _n1mmReceiveEnabled;

    [ObservableProperty]
    private string _n1mmDestinationInput = "127.0.0.1:12060";

    [ObservableProperty]
    private int _contactListenPort = 12070;

    [ObservableProperty]
    private bool _contactBroadcastEnabled;

    [ObservableProperty]
    private bool _cloudlogEnabled;

    [ObservableProperty]
    private string _cloudlogUrl = "";

    [ObservableProperty]
    private string _cloudlogApiKey = "";

    [ObservableProperty]
    private string _cloudlogStationProfileId = "";

    [ObservableProperty]
    private bool _clubLogEnabled;

    [ObservableProperty]
    private string _clubLogEmail = "";

    [ObservableProperty]
    private string _clubLogPassword = "";

    [ObservableProperty]
    private string _clubLogCallsign = "";

    [ObservableProperty]
    private string _clubLogApiKey = "";

    [ObservableProperty]
    private bool _qrzLogbookEnabled;

    [ObservableProperty]
    private string _qrzLogbookApiKey = "";

    [ObservableProperty]
    private bool _eqslEnabled;

    [ObservableProperty]
    private string _eqslUsername = "";

    [ObservableProperty]
    private string _eqslPassword = "";

    [ObservableProperty]
    private string _statusMessage = "";

    public SettingsViewModel(SettingsService settingsService)
    {
        _settingsService = settingsService;

        // Populate the audio device list once at startup; a "System Default"
        // option is prepended so the user can explicitly choose "let Windows
        // decide" rather than always requiring a specific named device.
        var devices = new List<string> { "(System Default)" };
        devices.AddRange(_audioPlayer.GetAvailableDevices());
        AvailableAudioDevices = devices;

        RefreshPorts(); // list serial ports (incl. a paired Bluetooth radio)

        LoadFromSettings(_settingsService.Load());
    }

    private void LoadFromSettings(AppSettings settings)
    {
        SelectedRadioModel = AvailableRadioModels.Contains(settings.RadioModel)
            ? settings.RadioModel
            : "IC7300";

        SelectedThemeMode = string.Equals(settings.ThemeMode, "Dark", StringComparison.OrdinalIgnoreCase) ? "Dark" : "Light";
        SelectedThemeStyle = StyleLabelFromKey(settings.ThemeStyle);
        SelectedAccentColor = AvailableAccentColors.Contains(settings.AccentColor) ? settings.AccentColor : "Amber";
        SelectedMainLayout = string.Equals(settings.MainLayout, "Console", StringComparison.OrdinalIgnoreCase)
            ? ConsoleLayoutLabel : ClassicLayoutLabel;
        SelectedSignalMeter = SignalMeterStyle.IsNeedle(settings.SignalMeterStyle) ? NeedleMeterLabel : BarMeterLabel;

        UseCustomLightBackground = !string.IsNullOrWhiteSpace(settings.CustomLightBackground)
            && ThemeManager.IsValidColor(settings.CustomLightBackground);
        if (UseCustomLightBackground)
            CustomLightBackgroundColor = Color.Parse(settings.CustomLightBackground);

        MyCallsign = settings.MyCallsign;
        MyState = settings.MyState;
        MySection = settings.MySection;
        MyGrid = settings.MyGrid;

        ConnectionMode = settings.ConnectionMode;
        SerialPortName = settings.SerialPortName;
        RemoteHost = settings.RemoteHost;
        RemotePort = settings.RemotePort;
        RemoteAuthToken = settings.RemoteAuthToken;
        IcomLanHost = settings.IcomLanHost;
        IcomLanControlPort = settings.IcomLanControlPort;
        IcomLanUser = settings.IcomLanUser;
        IcomLanPassword = settings.IcomLanPassword;
        SwrGuardEnabled = settings.SwrGuardEnabled;
        SwrGuardThreshold = settings.SwrGuardThreshold;
        VoiceAnnounceFrequency = settings.VoiceAnnounceFrequency;
        VoiceAnnounceIdReminder = settings.VoiceAnnounceIdReminder;
        VoiceAnnounceAlerts = settings.VoiceAnnounceAlerts;
        PushEnabled = settings.PushEnabled;
        PushTopic = settings.PushTopic;

        AprsCallsign = settings.AprsCallsign;
        AprsSsid = settings.AprsSsid;
        AprsSymbolTable = settings.AprsSymbolTable.ToString();
        AprsSymbolCode = settings.AprsSymbolCode.ToString();
        AprsComment = settings.AprsComment;
        AprsLatitude = settings.AprsLatitude;
        AprsLongitude = settings.AprsLongitude;
        AudioOutputDeviceName = string.IsNullOrWhiteSpace(settings.AudioOutputDeviceName)
            ? "(System Default)"
            : settings.AudioOutputDeviceName;
        AprsBeaconIntervalMinutes = settings.AprsBeaconIntervalMinutes;

        CallsignLookupSource = settings.CallsignLookupSource;
        QrzUsername = settings.QrzUsername;
        QrzPassword = settings.QrzPassword;
        HamQthUsername = settings.HamQthUsername;
        HamQthPassword = settings.HamQthPassword;
        TqslExecutablePath = settings.TqslExecutablePath;
        HrdBridgeEnabled = settings.HrdBridgeEnabled;
        HrdDatabasePath = settings.HrdDatabasePath;
        N1mmSendEnabled = settings.N1mmSendEnabled;
        N1mmReceiveEnabled = settings.N1mmReceiveEnabled;
        ContactListenPort = settings.ContactListenPort;
        ContactBroadcastEnabled = settings.ContactBroadcastEnabled;
        CloudlogEnabled = settings.CloudlogEnabled;
        CloudlogUrl = settings.CloudlogUrl;
        CloudlogApiKey = settings.CloudlogApiKey;
        CloudlogStationProfileId = settings.CloudlogStationProfileId;
        ClubLogEnabled = settings.ClubLogEnabled;
        ClubLogEmail = settings.ClubLogEmail;
        ClubLogPassword = settings.ClubLogPassword;
        ClubLogCallsign = settings.ClubLogCallsign;
        ClubLogApiKey = settings.ClubLogApiKey;
        QrzLogbookEnabled = settings.QrzLogbookEnabled;
        QrzLogbookApiKey = settings.QrzLogbookApiKey;
        EqslEnabled = settings.EqslEnabled;
        EqslUsername = settings.EqslUsername;
        EqslPassword = settings.EqslPassword;

        if (settings.N1mmDestinations.Count > 0)
        {
            var (ip, port) = settings.N1mmDestinations[0];
            N1mmDestinationInput = $"{ip}:{port}";
        }
    }

    [RelayCommand]
    private void SaveSettings()
    {
        try
        {
            var destinations = new List<(string Ip, int Port)>();
            var parts = N1mmDestinationInput.Split(':');
            if (parts.Length == 2 && int.TryParse(parts[1], out int port))
            {
                destinations.Add((parts[0], port));
            }

            char symbolTable = string.IsNullOrEmpty(AprsSymbolTable) ? '/' : AprsSymbolTable[0];
            char symbolCode = string.IsNullOrEmpty(AprsSymbolCode) ? '>' : AprsSymbolCode[0];

            // Load-then-modify so settings owned by OTHER windows (CW pitch, RTTY
            // reverse, web remote, ID timer, etc.) are preserved rather than reset.
            var settings = _settingsService.Load();
            settings.RadioModel = SelectedRadioModel;

            settings.MyCallsign = (MyCallsign ?? "").Trim().ToUpperInvariant();
            settings.MyState = (MyState ?? "").Trim().ToUpperInvariant();
            settings.MySection = (MySection ?? "").Trim().ToUpperInvariant();
            settings.MyGrid = (MyGrid ?? "").Trim();

            settings.ThemeMode = SelectedThemeMode;
            settings.ThemeStyle = StyleKeyFromLabel(SelectedThemeStyle);
            settings.AccentColor = SelectedAccentColor;
            settings.MainLayout = SelectedMainLayout == ConsoleLayoutLabel ? "Console" : "Classic";
            settings.SignalMeterStyle = SelectedSignalMeter == NeedleMeterLabel ? SignalMeterStyle.Needle : SignalMeterStyle.Bar;
            settings.CustomLightBackground = UseCustomLightBackground
                ? $"#{CustomLightBackgroundColor.R:X2}{CustomLightBackgroundColor.G:X2}{CustomLightBackgroundColor.B:X2}"
                : "";

            settings.ConnectionMode = ConnectionMode;
            settings.SerialPortName = SerialPortName;
            settings.RemoteHost = RemoteHost;
            settings.RemotePort = RemotePort;
            settings.RemoteAuthToken = RemoteAuthToken;
            settings.IcomLanHost = IcomLanHost.Trim();
            settings.IcomLanControlPort = IcomLanControlPort;
            settings.IcomLanUser = IcomLanUser;
            settings.IcomLanPassword = IcomLanPassword;

            settings.AprsCallsign = AprsCallsign;
            settings.AprsSsid = AprsSsid;
            settings.AprsSymbolTable = symbolTable;
            settings.AprsSymbolCode = symbolCode;
            settings.AprsComment = AprsComment;
            settings.AprsLatitude = AprsLatitude;
            settings.AprsLongitude = AprsLongitude;
            settings.AudioOutputDeviceName = AudioOutputDeviceName == "(System Default)" ? "" : AudioOutputDeviceName;
            settings.AprsBeaconIntervalMinutes = AprsBeaconIntervalMinutes;

            settings.CallsignLookupSource = CallsignLookupSource;
            settings.QrzUsername = QrzUsername;
            settings.QrzPassword = QrzPassword;
            settings.HamQthUsername = HamQthUsername;
            settings.HamQthPassword = HamQthPassword;
            settings.TqslExecutablePath = TqslExecutablePath;
            settings.HrdBridgeEnabled = HrdBridgeEnabled;
            settings.HrdDatabasePath = HrdDatabasePath;
            settings.N1mmSendEnabled = N1mmSendEnabled;
            settings.N1mmReceiveEnabled = N1mmReceiveEnabled;
            settings.N1mmDestinations = destinations;
            settings.ContactListenPort = ContactListenPort;
            settings.ContactBroadcastEnabled = ContactBroadcastEnabled;
            settings.CloudlogEnabled = CloudlogEnabled;
            settings.CloudlogUrl = (CloudlogUrl ?? "").Trim();
            settings.CloudlogApiKey = (CloudlogApiKey ?? "").Trim();
            settings.CloudlogStationProfileId = (CloudlogStationProfileId ?? "").Trim();
            settings.ClubLogEnabled = ClubLogEnabled;
            settings.ClubLogEmail = (ClubLogEmail ?? "").Trim();
            settings.ClubLogPassword = ClubLogPassword ?? "";
            settings.ClubLogCallsign = (ClubLogCallsign ?? "").Trim();
            settings.ClubLogApiKey = (ClubLogApiKey ?? "").Trim();
            settings.QrzLogbookEnabled = QrzLogbookEnabled;
            settings.QrzLogbookApiKey = (QrzLogbookApiKey ?? "").Trim();
            settings.EqslEnabled = EqslEnabled;
            settings.EqslUsername = (EqslUsername ?? "").Trim();
            settings.EqslPassword = EqslPassword ?? "";

            settings.SwrGuardEnabled = SwrGuardEnabled;
            settings.SwrGuardThreshold = SwrGuardThreshold;
            settings.VoiceAnnounceFrequency = VoiceAnnounceFrequency;
            settings.VoiceAnnounceIdReminder = VoiceAnnounceIdReminder;
            settings.VoiceAnnounceAlerts = VoiceAnnounceAlerts;
            settings.PushEnabled = PushEnabled;
            settings.PushTopic = PushTopic;

            _settingsService.Save(settings);

            // Apply the chosen look to the whole app immediately (no restart).
            ThemeManager.Apply(settings);

            StatusMessage = "Settings saved. Connection mode changes require an app restart to take effect.";
            RequestClose?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error saving settings: {ex.Message}";
        }
    }
}