using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.CivEngine;
using IcomRigControl.CivEngine.IcomLan;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using IcomRigControl.UI.Demo;

namespace IcomRigControl.UI.ViewModels;

public partial class MainWindowViewModel : ViewModelBase, IAsyncDisposable
{
    private readonly Transceiver _transceiver;
    public Transceiver TransceiverInstance => _transceiver;

    // Two-radio coordinator (Wave 6c). With one radio it simply wraps the single
    // Transceiver; a second radio + side-by-side panel are added in the follow-up.
    // The master receive-only switch is routed through it so, once a second radio
    // exists, the radio you are NOT operating is always held receive-only.
    private readonly RadioManager _radios;

    private readonly ActivityLogger _logger;
    private readonly SettingsService _settingsService;
    private readonly string _dataFolder;
    private readonly CtyService _ctyService;
    private readonly QsoLogger _qsoLogger;
    private readonly BandRecorder _bandRecorder;
    private readonly ScopeRecorder _scopeRecorder;
    private SwrProtection? _swrProtection;
    private AlertRulesEngine? _alertEngine;
    private Scheduler? _scheduler;
    private readonly PushNotifier _push = new(new HttpClient());
    private readonly VoiceAnnouncer _voice;

    /// Dashboard clock (local + UTC) and the FCC station-ID reminder.
    public StationClockViewModel Clock { get; }
    private readonly IAudioPlayer _audioPlayer = AudioDevices.CreatePlayer();

    private RadioInfoUdpBroadcaster? _radioInfoBroadcaster;
    private ContactUdpListener? _contactListener;
    private ContactUdpBroadcaster? _contactBroadcaster;
    private CloudlogUploader? _cloudlogUploader;
    private ClubLogUploader? _clubLogUploader;
    private QrzLogbookUploader? _qrzUploader;
    private EqslUploader? _eqslUploader;
    // One shared HttpClient for the lifetime of the app (avoids socket exhaustion).
    private static readonly System.Net.Http.HttpClient _httpClient = new() { Timeout = TimeSpan.FromSeconds(20) };
    private ICallsignLookupSource? _callsignLookupSource;
    private LotwBridge? _lotwBridge;
    private HrdLogWriter? _hrdLogWriter;
    private string _integrationsSummary = "";
    private AprsBeaconService? _aprsBeaconService;
    private PeriodicBeaconScheduler? _beaconScheduler;
    private AppSettings _currentSettings = new();

    [ObservableProperty]
    private bool _isAutoBeaconRunning;

    // Voice announcements master switch, bound to the dashboard toggle. The setter
    // flips the announcer live and persists (load-then-modify).
    [ObservableProperty]
    private bool _voiceEnabled;

    partial void OnVoiceEnabledChanged(bool value)
    {
        if (_voice is not null) _voice.Enabled = value;
        var s = _settingsService.Load();
        if (s.VoiceEnabled != value)
        {
            s.VoiceEnabled = value;
            _settingsService.Save(s);
        }
    }

    [ObservableProperty]
    private bool _isLogging;

    [ObservableProperty]
    private string _loggingStatus = "Activity log off";

    [ObservableProperty]
    private string _integrationsStatus = "Integrations: not started";

    /// The one (later two) per-radio front panel: VFO head, waterfall, meters, and the
    /// radio-control drawer. Extracted so the same panel can be shown once per radio
    /// (Wave 6c). The station chrome (menu/clock/voice/feature windows) stays here.
    public RadioPanelViewModel Panel { get; }

    /// True only for the IC-705 — gates the 705-only menu items (D-STAR, GPS/D-PRS,
    /// battery). Kept here (as well as on the panel) because the shared menu bar binds it.
    public bool IsIc705 { get; private set; }

    [ObservableProperty]
    private string _aprsBeaconStatus = "APRS: not configured (see Settings)";

    [ObservableProperty]
    private bool _isSendingBeacon;

    [ObservableProperty]
    private bool _transmitInhibited;

    /// True when Settings > Appearance > Main window layout is "Console"; MainWindow then shows
    /// ConsolePanelView instead of the Classic RadioPanelView (both drive the same Panel).
    [ObservableProperty]
    private bool _useConsoleLayout;

    /// <summary>Name of the main-window view, shown beside the SWR button so the layout is never in doubt.</summary>
    [ObservableProperty]
    private string _layoutName = MainLayoutName.Classic;

    public MainWindowViewModel()
    {
        var docsFolder = AppPaths.DataFolder;
        _dataFolder = docsFolder;

        // Settings and secrets live in the app-data folder (moved there from Documents at
        // start-up by App.OnFrameworkInitializationCompleted).
        _settingsService = new SettingsService(AppPaths.SettingsFile);
        HelpLinks.Failed += message => Dispatcher.UIThread.Post(() => { if (Panel is not null) Panel.StatusMessage = message; });
        var settings = _settingsService.Load();

        // Full DXCC coverage: if a cty.dat country file was imported before, reload it
        // now so every entity lookup (Awards, DX cluster, contest scoring) is exact.
        // Falls back silently to the built-in curated table when none is cached.
        _ctyService = new CtyService();
        if (_ctyService.HasCachedFile)
            _ctyService.LoadCachedIfPresent();

        Clock = new StationClockViewModel(_settingsService);

        // Phase 9: choose the real transport based on saved connection mode.
        // Demo (default) needs no hardware/network; Serial connects to a
        // local USB radio; Remote connects to a CivTcpServer over TCP,
        // possibly reachable via LAN, VPN, or 44Net/AMPRNet.
        ICivTransport transport = settings.ConnectionMode switch
        {
            "Serial" when !string.IsNullOrWhiteSpace(settings.SerialPortName) =>
                new SerialCivTransport(settings.SerialPortName),
            "Remote" when !string.IsNullOrWhiteSpace(settings.RemoteHost) =>
                new TcpCivTransport(settings.RemoteHost, settings.RemotePort, settings.RemoteAuthToken),
            // Network (Icom LAN, decision F): the radio's own Ethernet / Wi-Fi port,
            // Icom's RS-BA1 protocol, no computer at the radio.
            "Network" when !string.IsNullOrWhiteSpace(settings.IcomLanHost)
                        && !string.IsNullOrEmpty(settings.IcomLanUser) =>
                _lanTransport = new IcomLanTransport(settings.IcomLanHost, settings.IcomLanUser,
                    settings.IcomLanPassword, settings.IcomLanControlPort),
            _ => new DemoCivTransport()
        };

        var radioModel = Enum.TryParse<RadioModel>(settings.RadioModel, ignoreCase: true, out var rm)
            ? rm
            : RadioModel.IC7300;
        _transceiver = new Transceiver(transport, radioModel);
        // The two-radio coordinator. For now it holds just the primary radio; the
        // second radio and its side-by-side panel land in the follow-up. Routing the
        // master receive-only switch through it means that, once a second radio is
        // connected, the non-focused radio is always held receive-only.
        _radios = new RadioManager(_transceiver);

        // Voice announcements (hands-free / accessibility): speaks freq/mode, status,
        // and alerts via the platform TTS. Configured from settings below; wired to the
        // FCC-ID reminder (Clock) and the SWR trip. Off unless enabled in settings.
        _voice = new VoiceAnnouncer(_transceiver, SpeechServiceFactory.Create());
        _voice.Configure(settings.VoiceEnabled, settings.VoiceAnnounceFrequency,
            settings.VoiceAnnounceIdReminder, settings.VoiceAnnounceAlerts);
        _voiceEnabled = settings.VoiceEnabled;

        // Speak the FCC ID reminder when it falls due (the Clock raises IdDue).
        Clock.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(StationClockViewModel.IdDue) && Clock.IdDue)
                _voice.AnnounceIdDue();
        };

        // Gate the 705-only menu items (D-STAR, GPS/D-PRS, battery).
        IsIc705 = radioModel == RadioModel.IC705;

        // The per-radio front panel owns all the VFO/waterfall/meter/control state and
        // its own Transceiver event wiring. A second panel is added beside it when a
        // second radio is enabled (Wave 6c).
        Panel = new RadioPanelViewModel(_transceiver, radioModel, _settingsService);

        _logger = new ActivityLogger(_transceiver, System.IO.Path.Combine(docsFolder, "Logs"));
        _qsoLogger = new QsoLogger(_transceiver, System.IO.Path.Combine(docsFolder, "Logs"));
        // One shared Band DVR recorder: the DVR window controls it, and while it's
        // monitoring, each logged QSO gets a short audio clip attached.
        _bandRecorder = new BandRecorder(AudioDevices.CreateCapture());
        _qsoLogger.AudioSource = _bandRecorder;
        // Offline per-QSO transcription (Whisper). Runs in the background after a QSO is
        // logged and never touches the log path. Cross-platform (managed Whisper.net CPU
        // runtime), so it works on Windows, macOS, Linux, and the Pi.
        _qsoLogger.Transcription = new TranscriptionService(new WhisperTranscriber());
        // Waterfall history buffer — just listens to the scope that's already running.
        _scopeRecorder = new ScopeRecorder(_transceiver);
        _aprsBeaconService = new AprsBeaconService(_transceiver, _audioPlayer);
        _beaconScheduler = new PeriodicBeaconScheduler(SendBeacon);

        ApplySettings(settings);

        // Apply the persisted receive-only state to the radio and the UI without
        // re-saving (set the backing field directly, not the property).
        _transmitInhibited = settings.TransmitInhibited;
        _radios.UserTransmitInhibited = settings.TransmitInhibited;

        WireNetworkStatus();
        _ = ConnectAndMaybeSetClockAsync();
    }

    /// Set only in Network (Icom LAN) mode, so its progress and problems can be shown.
    private IcomLanTransport? _lanTransport;

    /// Network mode: show the connection's own progress and problems (login, radio
    /// found, link lost) on the panel status line. They arrive on network threads.
    private void WireNetworkStatus()
    {
        if (_lanTransport == null) return;
        _lanTransport.StatusChanged += (_, message) =>
            Dispatcher.UIThread.Post(() => Panel.StatusMessage = message);
        _lanTransport.ConnectionLost += (_, why) =>
            Dispatcher.UIThread.Post(() => Panel.StatusMessage = "Network connection lost: " + why);

        // The radio's receive audio comes over the same connection; offer it to every
        // feature that listens to the radio (decoders, Band DVR, RX Audio, web remote).
        var lan = _lanTransport;
        NetworkRadioAudio.Shared.IsOffered = true;
        lan.AudioReceived += (_, samples) => NetworkRadioAudio.Shared.Publish(samples, lan.AudioSampleRateHz);

        // Transmit audio (APRS, digital modes, voice keyer, web remote Talk) goes back the
        // same way. Keying stays with the Transceiver's guarded PTT; this only carries sound.
        NetworkRadioAudio.Shared.Transmitter = new NetworkTransmitEndpoint(
            lan.TxAudioSampleRateHz, lan.TxAudioBufferMs,
            Enqueue: samples => lan.EnqueueTxAudio(samples),
            Clear: lan.ClearTxAudio,
            QueuedSamples: () => lan.TxAudioQueuedSamples,
            WaitSentAsync: ct => lan.WaitForTxAudioSentAsync(ct));
    }

    /// Network mode: the radio says which CI-V address it uses. If that is not the
    /// address of the model chosen in Settings, commands would go unanswered, so say so.
    private void CheckNetworkRadioAddress()
    {
        if (_lanTransport?.RadioCivAddress is not byte reported) return;
        if (reported == _transceiver.RadioAddress) return;
        Panel.StatusMessage =
            $"The radio on the network ({_lanTransport.RadioName}) uses CI-V address {reported:X2}h, " +
            $"but Settings is set for a radio at {_transceiver.RadioAddress:X2}h. " +
            "Pick the matching Radio Model in Settings, or check the radio's CI-V Address menu.";
    }

    /// Connect the radio, then — if the operator enabled "set clock automatically when the
    /// radio connects" (Set Radio Clock window) — push the clock from the chosen source. The
    /// clock set never keys the radio, so it is safe here; failures are surfaced on the panel
    /// status line and never block the connection.
    private async Task ConnectAndMaybeSetClockAsync()
    {
        await Panel.ConnectAsync();
        CheckNetworkRadioAddress();

        var settings = _settingsService.Load();
        if (!settings.ClockAutoSetOnConnect || !_transceiver.IsConnected) return;

        var source = settings.ClockSource switch
        {
            "Ntp" => ClockSource.Ntp,
            "Gps" => ClockSource.Gps,
            _ => ClockSource.Pc,
        };
        try
        {
            var result = await new RadioClockService(_transceiver).SetAsync(source, settings.ClockNtpServer);
            Panel.StatusMessage = result.Message;
        }
        catch { /* never let an auto clock-set disturb startup */ }
    }

    /// Master receive-only switch. Applies the guard to the Transceiver (so no
    /// path can key the radio) and persists the choice.
    partial void OnTransmitInhibitedChanged(bool value)
    {
        // Apply via the coordinator: with one radio this is just the radio's own
        // guard; with two, the focused radio follows this choice and the other stays
        // held receive-only.
        _radios.UserTransmitInhibited = value;

        var settings = _settingsService.Load();
        settings.TransmitInhibited = value;
        _settingsService.Save(settings);
    }

    /// Toggles automatic periodic beaconing on/off, using the interval
    /// configured in Settings (AprsBeaconIntervalMinutes). See CLAUDE.md
    /// Phase 10.
    [RelayCommand]
    private void ToggleAutoBeacon()
    {
        if (_beaconScheduler == null) return;

        if (IsAutoBeaconRunning)
        {
            _beaconScheduler.Stop();
            IsAutoBeaconRunning = false;
            AprsBeaconStatus = string.IsNullOrWhiteSpace(_currentSettings.AprsCallsign)
                ? "APRS: no callsign configured (see Settings)"
                : $"APRS: ready ({_currentSettings.AprsCallsign}-{_currentSettings.AprsSsid})";
        }
        else
        {
            if (_currentSettings.AprsBeaconIntervalMinutes <= 0)
            {
                AprsBeaconStatus = "APRS: auto-beacon interval is 0 (set one in Settings)";
                return;
            }

            _beaconScheduler.Start(TimeSpan.FromMinutes(_currentSettings.AprsBeaconIntervalMinutes));
            IsAutoBeaconRunning = true;
            AprsBeaconStatus = $"APRS: auto-beaconing every {_currentSettings.AprsBeaconIntervalMinutes} min";
        }
    }

    /// Sends one APRS beacon using the currently saved AprsX settings. Keys
    /// PTT, plays the AFSK audio through the configured device, and always
    /// releases PTT afterward (see AprsBeaconService for the safety
    /// guarantee). See CLAUDE.md Phase 10.
    [RelayCommand]
    private async Task SendBeacon()
    {
        if (_aprsBeaconService == null) return;

        if (!Panel.IsConnected)
        {
            AprsBeaconStatus = "APRS: not connected to a radio — connect first";
            return;
        }

        if (!CallsignValidator.IsPlausibleAmateurCallsign(_currentSettings.AprsCallsign))
        {
            AprsBeaconStatus = "APRS: callsign missing or invalid — set your real callsign in Settings before transmitting";
            return;
        }

        IsSendingBeacon = true;
        AprsBeaconStatus = "APRS: sending beacon...";

        try
        {
            // Always append live frequency/mode to whatever comment is
            // configured, so a listening station sees both the operator's
            // own note AND current activity, rather than one replacing
            // the other.
            string freqModeSuffix = AprsPositionFormatter.FormatFrequencyBeaconComment(_transceiver.FrequencyHz, Panel.Mode);
            string comment = string.IsNullOrWhiteSpace(_currentSettings.AprsComment)
                ? freqModeSuffix
                : $"{_currentSettings.AprsComment} {freqModeSuffix}";

            string? deviceName = AudioDevices.RadioAudioDevice(_currentSettings, _currentSettings.AudioOutputDeviceName);

            await _aprsBeaconService.SendBeaconAsync(
                callsign: _currentSettings.AprsCallsign,
                ssid: _currentSettings.AprsSsid,
                latitude: _currentSettings.AprsLatitude,
                longitude: _currentSettings.AprsLongitude,
                symbolTable: _currentSettings.AprsSymbolTable,
                symbolCode: _currentSettings.AprsSymbolCode,
                comment: comment,
                profile: AfskProfile.Hf300Baud,
                audioDeviceName: deviceName);

            AprsBeaconStatus = $"APRS: beacon sent at {DateTime.Now:HH:mm:ss}";
        }
        catch (Exception ex)
        {
            AprsBeaconStatus = $"APRS: error sending beacon ({ex.Message})";
        }
        finally
        {
            IsSendingBeacon = false;
        }
    }

    /// Reads the saved AppSettings and configures the real services for
    /// callsign lookup, LoTW, HRD, and N1MM/WSJT-X UDP integration accordingly.
    /// This is the piece that connects the Settings window to actual runtime
    /// behavior — previously the Settings UI only saved values that nothing
    /// consumed. See CLAUDE.md Phase 8 "remaining" note.
    private void ApplySettings(AppSettings settings)
    {
        _currentSettings = settings;

        // Main-window layout (Classic / Console): MainWindow swaps the panel view when this changes.
        UseConsoleLayout = MainLayoutName.IsConsole(settings.MainLayout);
        // The always-visible name of the view on screen ("Classic", "Light Console", "Dark Console").
        LayoutName = MainLayoutName.Describe(settings);
        // The Console SIGNAL box: segmented bar (default) or needle meter (Settings > Appearance).
        Panel.UseNeedleMeter = SignalMeterStyle.IsNeedle(settings.SignalMeterStyle);

        // Voice announcements: re-apply the flags whenever settings change.
        _voice.Configure(settings.VoiceEnabled, settings.VoiceAnnounceFrequency,
            settings.VoiceAnnounceIdReminder, settings.VoiceAnnounceAlerts);
        VoiceEnabled = settings.VoiceEnabled;

        // SWR rig-saver: created once, reconfigured on every settings apply.
        if (_swrProtection is null)
        {
            _swrProtection = new SwrProtection(_transceiver);
            _swrProtection.Tripped += swr => Dispatcher.UIThread.Post(() =>
            {
                TransmitInhibited = true; // reflect the guard's inhibit in the UI
                Panel.StatusMessage = $"⚠ SWR guard tripped at {swr:F1}:1 — transmit inhibited. Fix the antenna/tuner, then clear Receive-Only.";
                _voice.AnnounceSwrTrip(swr);
                var s = _settingsService.Load();
                if (s.PushEnabled && !string.IsNullOrWhiteSpace(s.PushTopic))
                    _ = _push.SendAsync(s.PushTopic, "SWR guard tripped",
                        $"Transmit inhibited at {swr:F1}:1 SWR — check the antenna/tuner.");
            });
        }
        _swrProtection.Enabled = settings.SwrGuardEnabled;
        _swrProtection.Threshold = settings.SwrGuardThreshold;

        // Operator alert rules: a read-only meter watcher that notifies on-screen / phone /
        // voice. Created once, wired to the same push + voice sinks the SWR guard uses, then
        // reloaded with the current rule set on every settings apply.
        if (_alertEngine is null)
        {
            _alertEngine = new AlertRulesEngine(_transceiver);
            _alertEngine.Alerted += a => Dispatcher.UIThread.Post(() =>
            {
                if (a.NotifyOnScreen) Panel.StatusMessage = $"🔔 {a.Text}";
            });
            _alertEngine.SpeakSink = a => _voice.AnnounceAlert(a.Text);
            _alertEngine.PushSink = async a =>
            {
                var s = _settingsService.Load();
                if (s.PushEnabled && !string.IsNullOrWhiteSpace(s.PushTopic))
                    await _push.SendAsync(s.PushTopic, a.RuleName, a.Text);
            };
        }
        _alertEngine.SetRules(settings.AlertRules);

        // Scheduled station actions (nets / unattended operation).
        if (_scheduler is null)
        {
            _scheduler = new Scheduler();
            _scheduler.TaskDue += t => Dispatcher.UIThread.Post(() => _ = RunScheduledTaskAsync(t));
        }
        _scheduler.SetTasks(settings.ScheduledTasks);

        try
        {
            // Callsign lookup source selection (Phase 8c)
            _callsignLookupSource = settings.CallsignLookupSource switch
            {
                "QRZ" when !string.IsNullOrWhiteSpace(settings.QrzUsername) =>
                    new QrzLookupSource(new HttpClient(), settings.QrzUsername, settings.QrzPassword),
                "HamQTH" when !string.IsNullOrWhiteSpace(settings.HamQthUsername) =>
                    new HamQthLookupSource(new HttpClient(), settings.HamQthUsername, settings.HamQthPassword),
                _ => new CallookLookupSource(new HttpClient())
            };

            // LoTW (Phase 8d) — only configured if a TQSL path was provided
            if (!string.IsNullOrWhiteSpace(settings.TqslExecutablePath))
            {
                var tqslRunner = new TqslProcessRunner(settings.TqslExecutablePath);
                _lotwBridge = new LotwBridge(tqslRunner, new HttpClient());
            }

            // Add each live QSO to HRD Logbook (Phase 8e, Layer 3) — only if enabled
            _hrdLogWriter = null;
            if (settings.HrdBridgeEnabled && !string.IsNullOrWhiteSpace(settings.HrdDatabasePath))
            {
                var hrdWriter = new HrdLogWriter(_qsoLogger, new HrdSqliteBridge(settings.HrdDatabasePath),
                    System.IO.Path.Combine(AppPaths.DataFolder, "HrdBackups"));
                hrdWriter.StatusChanged += text => Dispatcher.UIThread.Post(() =>
                {
                    if (ReferenceEquals(_hrdLogWriter, hrdWriter)) IntegrationsStatus = $"{_integrationsSummary}. {text}";
                });
                _hrdLogWriter = hrdWriter;
                hrdWriter.Start();
            }

            // N1MM/WSJT-X/HRD UDP integration (Phase 8f)
            if (settings.N1mmSendEnabled)
            {
                _radioInfoBroadcaster = new RadioInfoUdpBroadcaster(_transceiver);
                foreach (var (ip, port) in settings.N1mmDestinations)
                {
                    _radioInfoBroadcaster.AddDestination(ip, port);
                }
                _radioInfoBroadcaster.Start();
            }

            if (settings.N1mmReceiveEnabled)
            {
                _contactListener = new ContactUdpListener(_qsoLogger, settings.ContactListenPort);
                _contactListener.Start();
            }

            // Broadcast each QSO logged live here as an N1MM-style contactinfo packet
            // (contacts OUT), so other loggers record it automatically. Uses the same
            // destinations as the rig-state broadcaster above.
            if (settings.ContactBroadcastEnabled)
            {
                string myCall = !string.IsNullOrWhiteSpace(settings.MyCallsign)
                    ? settings.MyCallsign
                    : (!string.IsNullOrWhiteSpace(settings.AprsCallsign) ? settings.AprsCallsign : settings.DxClusterLoginCall);
                _contactBroadcaster = new ContactUdpBroadcaster(_qsoLogger, myCall, settings.MyGrid, Environment.MachineName);
                foreach (var (ip, port) in settings.N1mmDestinations)
                {
                    _contactBroadcaster.AddDestination(ip, port);
                }
                _contactBroadcaster.Start();
            }

            // Push each live QSO to a Cloudlog/Wavelog web logbook (best-effort, never
            // blocks local logging).
            if (settings.CloudlogEnabled && !string.IsNullOrWhiteSpace(settings.CloudlogUrl))
            {
                _cloudlogUploader = new CloudlogUploader(_qsoLogger, _httpClient,
                    settings.CloudlogUrl, settings.CloudlogApiKey, settings.CloudlogStationProfileId);
                _cloudlogUploader.Start();
            }

            // Push each live QSO to Club Log (DXCC/award tracking) in real time
            // (best-effort, never blocks local logging). Callsign falls back to the
            // station callsign if the Club Log-specific one is left blank.
            if (settings.ClubLogEnabled
                && !string.IsNullOrWhiteSpace(settings.ClubLogEmail)
                && !string.IsNullOrWhiteSpace(settings.ClubLogPassword)
                && !string.IsNullOrWhiteSpace(settings.ClubLogApiKey))
            {
                string clubCall = !string.IsNullOrWhiteSpace(settings.ClubLogCallsign)
                    ? settings.ClubLogCallsign
                    : (!string.IsNullOrWhiteSpace(settings.MyCallsign)
                        ? settings.MyCallsign
                        : (!string.IsNullOrWhiteSpace(settings.AprsCallsign) ? settings.AprsCallsign : settings.DxClusterLoginCall));
                _clubLogUploader = new ClubLogUploader(_qsoLogger, _httpClient,
                    settings.ClubLogEmail, settings.ClubLogPassword, clubCall, settings.ClubLogApiKey);
                _clubLogUploader.Start();
            }

            // Push each live QSO to the operator's QRZ.com logbook (best-effort, never
            // blocks local logging).
            if (settings.QrzLogbookEnabled && !string.IsNullOrWhiteSpace(settings.QrzLogbookApiKey))
            {
                _qrzUploader = new QrzLogbookUploader(_qsoLogger, _httpClient, settings.QrzLogbookApiKey);
                _qrzUploader.Start();
            }

            // Push each live QSO to the operator's eQSL.cc account (best-effort, never
            // blocks local logging).
            if (settings.EqslEnabled
                && !string.IsNullOrWhiteSpace(settings.EqslUsername)
                && !string.IsNullOrWhiteSpace(settings.EqslPassword))
            {
                _eqslUploader = new EqslUploader(_qsoLogger, _httpClient, settings.EqslUsername, settings.EqslPassword);
                _eqslUploader.Start();
            }

            AprsBeaconStatus = string.IsNullOrWhiteSpace(settings.AprsCallsign)
                ? "APRS: no callsign configured (see Settings)"
                : $"APRS: ready ({settings.AprsCallsign}-{settings.AprsSsid})";

            var activeIntegrations = new List<string>();
            if (settings.ConnectionMode == "Remote") activeIntegrations.Add($"Remote radio ({settings.RemoteHost}:{settings.RemotePort})");
            if (settings.ConnectionMode == "Serial") activeIntegrations.Add($"Serial radio ({settings.SerialPortName})");
            if (settings.ConnectionMode == "Network") activeIntegrations.Add($"Network radio ({settings.IcomLanHost}, Icom LAN)");
            if (settings.N1mmSendEnabled) activeIntegrations.Add("N1MM send");
            if (settings.N1mmReceiveEnabled) activeIntegrations.Add("N1MM receive");
            if (settings.ContactBroadcastEnabled) activeIntegrations.Add("QSO broadcast");
            if (settings.CloudlogEnabled && !string.IsNullOrWhiteSpace(settings.CloudlogUrl)) activeIntegrations.Add("Cloudlog/Wavelog");
            if (settings.ClubLogEnabled && !string.IsNullOrWhiteSpace(settings.ClubLogEmail)) activeIntegrations.Add("Club Log");
            if (settings.QrzLogbookEnabled && !string.IsNullOrWhiteSpace(settings.QrzLogbookApiKey)) activeIntegrations.Add("QRZ logbook");
            if (settings.EqslEnabled && !string.IsNullOrWhiteSpace(settings.EqslUsername)) activeIntegrations.Add("eQSL.cc");
            if (_hrdLogWriter != null) activeIntegrations.Add("HRD bridge");
            if (_lotwBridge != null) activeIntegrations.Add("LoTW ready");

            IntegrationsStatus = activeIntegrations.Count > 0
                ? $"Integrations: {string.Join(", ", activeIntegrations)}"
                : "Integrations: none enabled (see Settings)";
            _integrationsSummary = IntegrationsStatus;
        }
        catch (Exception ex)
        {
            // Never let a settings misconfiguration prevent the app from starting —
            // per the never-crash pattern used throughout this project.
            IntegrationsStatus = $"Integrations: error applying settings ({ex.Message})";
        }
    }

    [RelayCommand]
    private void OpenMemoryEditor()
    {
        var editorViewModel = new MemoryEditorViewModel(_transceiver);
        var editorWindow = new Views.MemoryEditorWindow
        {
            DataContext = editorViewModel
        };
        editorWindow.Show();
    }

    [RelayCommand]
    private void OpenCwKeyer()
    {
        var keyerViewModel = new CwKeyerViewModel(_transceiver, _settingsService);
        var keyerWindow = new Views.CwKeyerWindow
        {
            DataContext = keyerViewModel
        };
        keyerWindow.Closed += (_, _) => keyerViewModel.Dispose(); // stop listening for keyer memory replies
        keyerWindow.Show();
    }

    [RelayCommand]
    private void OpenDxCluster()
    {
        var clusterViewModel = new DxClusterViewModel(_transceiver, _settingsService, _qsoLogger);
        var clusterWindow = new Views.DxClusterWindow
        {
            DataContext = clusterViewModel
        };
        clusterWindow.Show();
    }

    [RelayCommand]
    private void OpenFt8Traffic()
    {
        var vm = new Ft8TrafficViewModel(_settingsService);
        var window = new Views.Ft8TrafficWindow { DataContext = vm };
        window.Closed += (_, _) => vm.Dispose(); // release the UDP socket
        window.Show();
    }

    [RelayCommand]
    private void OpenBandmap()
    {
        var vm = new BandmapViewModel(_transceiver, _settingsService, _qsoLogger);
        var window = new Views.BandmapWindow { DataContext = vm };
        window.Closed += async (_, _) => await vm.DisposeAsync(); // close the cluster connection + timer
        window.Show();
    }

    [RelayCommand]
    private void OpenAwards()
    {
        var awardsViewModel = new AwardsViewModel(_qsoLogger, _settingsService, _ctyService);
        var awardsWindow = new Views.AwardsWindow { DataContext = awardsViewModel };
        awardsWindow.Show();
    }

    [RelayCommand]
    private void OpenGridMap()
    {
        var vm = new GridMapViewModel(_qsoLogger, _settingsService);
        new Views.GridMapWindow { DataContext = vm }.Show();
    }

    [RelayCommand]
    private void OpenAnalytics()
    {
        var vm = new LogAnalyticsViewModel(_qsoLogger);
        new Views.LogAnalyticsWindow { DataContext = vm }.Show();
    }

    [RelayCommand]
    private void OpenIcsForms()
    {
        var vm = new IcsFormsViewModel(_qsoLogger, _settingsService);
        new Views.IcsFormsWindow { DataContext = vm }.Show();
    }

    // Several nets can be open at once, one window each. Each window owns one saved-net slot
    // (NetSessionStore slot 1..MaxOpenNets), so two windows never write the same file.
    private readonly Dictionary<int, Views.NetControlWindow> _netControlWindows = new();

    private static NetSessionStore NetStore() =>
        new(System.IO.Path.Combine(AppPaths.DataFolder, "Logs", "Nets"));

    /// <summary>
    /// Opens Net Control. Any net left open on disk (the program closed with nets running) comes
    /// back, each in its own window. With nothing to bring back, a window already open is brought
    /// to the front, or else a window for a new net opens.
    /// </summary>
    [RelayCommand]
    private void OpenNetControl()
    {
        var store = NetStore();
        int reopened = 0;
        foreach (int slot in store.SlotsInProgress())
        {
            if (_netControlWindows.ContainsKey(slot)) continue;
            ShowNetWindow(store.ForSlot(slot));
            reopened++;
        }
        if (reopened > 0) return;
        if (_netControlWindows.Count > 0)
        {
            _netControlWindows.Values.First().Activate();
            return;
        }
        ShowNetWindow(store);
    }

    /// <summary>Opens a window for one more net, beside any already open (up to NetSessionStore.MaxOpenNets).</summary>
    [RelayCommand]
    private void OpenAnotherNet()
    {
        var store = NetStore();
        var inProgress = store.SlotsInProgress();
        for (int slot = 1; slot <= NetSessionStore.MaxOpenNets; slot++)
        {
            // A slot whose net is still on disk but not on screen is left for Net Control to bring back.
            if (_netControlWindows.ContainsKey(slot) || inProgress.Contains(slot)) continue;
            ShowNetWindow(store.ForSlot(slot));
            return;
        }
        if (Panel is not null)
            Panel.StatusMessage = $"{NetSessionStore.MaxOpenNets} nets are already open. Close one before starting another.";
        _netControlWindows.Values.FirstOrDefault()?.Activate();
    }

    private Views.StationBookWindow? _stationBookWindow;

    /// The station address book (one window). A change saved there refreshes the fill-in of
    /// every open Net Control window, so the correction is used at the next check-in.
    [RelayCommand]
    private void OpenStationBook()
    {
        if (_stationBookWindow is not null) { _stationBookWindow.Activate(); return; }
        var vm = new StationBookViewModel(NetStore());
        vm.Changed += (_, _) =>
        {
            foreach (var w in _netControlWindows.Values)
                if (w.DataContext is NetControlViewModel net) net.ReloadStations();
        };
        _stationBookWindow = new Views.StationBookWindow { DataContext = vm };
        _stationBookWindow.Closed += (_, _) => _stationBookWindow = null;
        _stationBookWindow.Show();
    }

    private void ShowNetWindow(NetSessionStore store)
    {
        var vm = new NetControlViewModel(_transceiver, _settingsService, _qsoLogger, store);
        var window = new Views.NetControlWindow { DataContext = vm };
        _netControlWindows[store.Slot] = window;
        window.Closed += (_, _) => { vm.Detach(); _netControlWindows.Remove(store.Slot); };
        window.Show();
    }

    [RelayCommand]
    private void OpenRadiogram()
    {
        var vm = new RadiogramViewModel(_settingsService);
        new Views.RadiogramWindow { DataContext = vm }.Show();
    }

    [RelayCommand]
    private void OpenGoKit()
    {
        var vm = new GoKitViewModel(_transceiver, _settingsService);
        new Views.GoKitWindow { DataContext = vm }.Show();
    }

    /// Speak the current frequency, mode, and signal on demand (the "Announce" button).
    /// Temporarily honors the master switch via the announcer; if voice is off, this is
    /// a no-op, so it's safe to leave on the toolbar.
    [RelayCommand]
    private async Task AnnounceStatus()
    {
        if (!VoiceEnabled) return;
        await _voice.AnnounceStatusAsync();
    }

    [RelayCommand]
    private void OpenPropagation()
    {
        var propWindow = new Views.PropagationWindow { DataContext = new PropagationViewModel(_settingsService) };
        propWindow.Show();
    }

    [RelayCommand]
    private void OpenGreyLine()
    {
        var glWindow = new Views.GreyLineWindow { DataContext = new GreyLineViewModel(_settingsService) };
        glWindow.Show();
    }

    [RelayCommand]
    private void OpenNcdxfBeacons()
    {
        var s = _settingsService.Load();
        var vm = new NcdxfBeaconMonitorViewModel(_transceiver, s.AprsLatitude, s.AprsLongitude);
        new Views.NcdxfBeaconWindow { DataContext = vm }.Show();
    }

    [RelayCommand]
    private void OpenSatellite()
    {
        var vm = new SatelliteViewModel(_settingsService, _transceiver);
        new Views.SatelliteWindow { DataContext = vm }.Show();
    }

    [RelayCommand]
    private void OpenDStar()
    {
        var vm = new DStarViewModel(_settingsService, _transceiver);
        new Views.DStarWindow { DataContext = vm }.Show();
    }

    [RelayCommand]
    private void OpenGpsDPrs()
    {
        var vm = new GpsDPrsViewModel(_transceiver, _settingsService);
        new Views.GpsDPrsWindow { DataContext = vm }.Show();
    }

    [RelayCommand]
    private void OpenBattery()
    {
        var vm = new BatteryViewModel(_transceiver, _settingsService);
        new Views.BatteryWindow { DataContext = vm }.Show();
        // Ask the radio its power source straight away; voltage arrives from the meter poll.
        vm.RefreshCommand.Execute(null);
    }

    [RelayCommand]
    private void OpenBackupRestore()
    {
        var vm = new BackupRestoreViewModel(_dataFolder, AppPaths.SettingsFolder);
        new Views.BackupRestoreWindow { DataContext = vm }.Show();
    }

    [RelayCommand]
    private void OpenScheduler()
    {
        var vm = new SchedulerViewModel(_settingsService, () => _scheduler?.SetTasks(_settingsService.Load().ScheduledTasks));
        new Views.SchedulerWindow { DataContext = vm }.Show();
    }

    [RelayCommand]
    private void OpenOperatingProfiles()
    {
        var vm = new OperatingProfilesViewModel(_transceiver, _settingsService);
        new Views.OperatingProfilesWindow { DataContext = vm }.Show();
    }

    [RelayCommand]
    private void OpenMacros()
    {
        var vm = new MacrosViewModel(_transceiver, _settingsService);
        new Views.MacrosWindow { DataContext = vm }.Show();
    }

    private System.Threading.CancellationTokenSource? _macroCts;

    /// <summary>
    /// Quick-run the macro bound to a function key (F1–F12) from the main window.
    /// No-ops when no macro has that key or one is already running. Keying inside the
    /// macro still goes through the Transceiver, so TX-Inhibit + the SWR guard apply.
    /// </summary>
    public async Task RunMacroByFunctionKeyAsync(string functionKey)
    {
        if (_macroCts is not null) return; // one quick-run at a time
        var macro = _settingsService.Load().Macros
            .FirstOrDefault(m => string.Equals(m.FunctionKey, functionKey, System.StringComparison.OrdinalIgnoreCase));
        if (macro is null) return;

        var parsed = MacroScript.Parse(macro.Script);
        if (!parsed.Ok)
        {
            Panel.StatusMessage = $"Macro \"{macro.Name}\" ({functionKey}) has errors — open Macros & Scripts to fix it.";
            return;
        }

        _macroCts = new System.Threading.CancellationTokenSource();
        Panel.StatusMessage = $"▶ Running macro \"{macro.Name}\" ({functionKey})…";
        var actions = new TransceiverMacroActions(
            _transceiver,
            say: (text, ct) => Task.CompletedTask,
            log: _ => { });
        var runner = new MacroRunner(actions);
        try
        {
            var result = await Task.Run(() => runner.RunAsync(parsed.Program!, _macroCts.Token));
            Panel.StatusMessage = result switch
            {
                MacroRunResult.Completed => $"Macro \"{macro.Name}\" finished.",
                MacroRunResult.Stopped => $"Macro \"{macro.Name}\" stopped.",
                _ => $"Macro \"{macro.Name}\" ended with an error.",
            };
        }
        catch (System.Exception ex)
        {
            Panel.StatusMessage = $"Macro \"{macro.Name}\" error: {ex.Message}";
        }
        finally
        {
            _macroCts.Dispose();
            _macroCts = null;
        }
    }

    [RelayCommand]
    private void OpenAlerts()
    {
        // The engine is created in ApplySettings; ensure it exists before opening.
        if (_alertEngine is null) ApplySettings(_settingsService.Load());

        var vm = new AlertRulesViewModel(_settingsService, rules => _alertEngine?.SetRules(rules));
        var window = new Views.AlertRulesWindow { DataContext = vm };

        // Bridge live alerts into the window's log while it is open.
        void OnAlerted(Alert a) => Dispatcher.UIThread.Post(() => vm.OnAlertFired(a));
        if (_alertEngine is not null) _alertEngine.Alerted += OnAlerted;
        window.Closed += (_, _) => { if (_alertEngine is not null) _alertEngine.Alerted -= OnAlerted; };

        window.Show();
    }

    // Executes a scheduled task's action against the live services.
    private async Task RunScheduledTaskAsync(ScheduledTask t)
    {
        try
        {
            Panel.StatusMessage = $"Scheduled: {t.Action} {t.Parameter} ({t.TimeUtc} UTC)";
            switch (t.Action)
            {
                case "Frequency" when long.TryParse(t.Parameter, out long hz):
                    await _transceiver.SetFrequencyAsync(hz);
                    break;
                case "Mode":
                    await _transceiver.SetModeAsync(t.Parameter);
                    break;
                case "Beacon":
                    if (SendBeaconCommand.CanExecute(null)) SendBeaconCommand.Execute(null);
                    break;
                case "PowerOn":
                    await _transceiver.PowerOnAsync();
                    break;
                case "PowerOff":
                    await _transceiver.PowerOffAsync();
                    break;
                case "RecordStart":
                    if (!_bandRecorder.IsCapturing)
                    {
                        var rec = _settingsService.Load();
                        _bandRecorder.Start(AudioDevices.RadioAudioDevice(rec, rec.RemoteAudioCaptureDevice));
                    }
                    _bandRecorder.StartRecording(BandRecorder.RecordingsDir);
                    break;
                case "RecordStop":
                    _bandRecorder.StopRecording();
                    break;
            }
        }
        catch (Exception ex)
        {
            Panel.StatusMessage = $"Scheduled task '{t.Action}' failed: {ex.Message}";
        }
    }

    [RelayCommand]
    private void OpenBandDvr()
    {
        // Shares the app-wide recorder so per-QSO audio keeps working and monitoring
        // survives closing the window (the recorder is owned by this main VM).
        var dvrViewModel = new BandDvrViewModel(_settingsService, _bandRecorder, _scopeRecorder);
        var dvrWindow = new Views.BandDvrWindow
        {
            DataContext = dvrViewModel
        };
        dvrWindow.Closed += (_, _) => dvrViewModel.Dispose(); // release the window's player
        dvrWindow.Show();
    }

    [RelayCommand]
    private void OpenWebRemote()
    {
        var webViewModel = new WebRemoteViewModel(_transceiver, _settingsService);
        var webWindow = new Views.WebRemoteWindow
        {
            DataContext = webViewModel
        };
        webWindow.Closed += async (_, _) => await webViewModel.DisposeAsync();
        webWindow.Show();
    }

    [RelayCommand]
    private void OpenRigServer()
    {
        var rigServerViewModel = new RigServerViewModel(_transceiver, _transceiver.Model, _settingsService);
        var rigServerWindow = new Views.RigServerWindow
        {
            DataContext = rigServerViewModel
        };
        rigServerWindow.Closed += async (_, _) => await rigServerViewModel.DisposeAsync();
        rigServerWindow.Show();
    }

    [RelayCommand]
    private void OpenMqtt()
    {
        var vm = new MqttViewModel(_transceiver, _transceiver.Model, _settingsService);
        var window = new Views.MqttWindow { DataContext = vm };
        window.Closed += async (_, _) => await vm.DisposeAsync();
        window.Show();
    }

    [RelayCommand]
    private void OpenCompanionLauncher()
    {
        var vm = new CompanionLauncherViewModel(_settingsService);
        var window = new Views.CompanionLauncherWindow { DataContext = vm };
        window.Show();
    }

    [RelayCommand]
    private void OpenWinlink()
    {
        var vm = new WinlinkViewModel(_settingsService);
        var window = new Views.WinlinkWindow { DataContext = vm };
        window.Closed += (_, _) => vm.Dispose();
        window.Show();
    }

    [RelayCommand]
    private void OpenCwTrainer()
    {
        var vm = new CwTrainerViewModel(_settingsService, _audioPlayer);
        new Views.CwTrainerWindow { DataContext = vm }.Show();
    }

    [RelayCommand]
    private void OpenCwSendTrainer()
    {
        var vm = new CwSendTrainerViewModel(_settingsService, _audioPlayer);
        var window = new Views.CwSendTrainerWindow { DataContext = vm };
        window.Closed += async (_, _) => await vm.DisposeAsync();
        window.Show();
    }

    [RelayCommand]
    private void OpenCwDecode()
    {
        var cwViewModel = new CwDecodeViewModel(_transceiver, _settingsService);
        var cwWindow = new Views.CwDecodeWindow
        {
            DataContext = cwViewModel
        };
        cwWindow.Closed += async (_, _) => await cwViewModel.DisposeAsync();
        cwWindow.Show();
    }

    [RelayCommand]
    private void OpenRttyDecode()
    {
        var rttyViewModel = new RttyDecodeViewModel(_settingsService, _transceiver, _audioPlayer);
        var rttyWindow = new Views.RttyDecodeWindow
        {
            DataContext = rttyViewModel
        };
        rttyWindow.Closed += async (_, _) => await rttyViewModel.DisposeAsync();
        rttyWindow.Show();
    }

    [RelayCommand]
    private void OpenPskBand()
    {
        var vm = new PskBandViewModel(_settingsService, (hz, speed) => ShowPskDecode().Listen(hz, speed));
        var window = new Views.PskBandWindow { DataContext = vm };
        window.Closed += async (_, _) => await vm.DisposeAsync();
        window.Show();
    }

    [RelayCommand]
    private void OpenPskDecode() => ShowPskDecode();

    private PskDecodeViewModel ShowPskDecode()
    {
        var pskViewModel = new PskDecodeViewModel(_settingsService, _transceiver, _audioPlayer);
        var pskWindow = new Views.PskDecodeWindow
        {
            DataContext = pskViewModel
        };
        pskWindow.Closed += async (_, _) => await pskViewModel.DisposeAsync();
        pskWindow.Show();
        return pskViewModel;
    }

    [RelayCommand]
    private void OpenOlivia()
    {
        var oliviaViewModel = new OliviaViewModel(_settingsService, _transceiver, _audioPlayer);
        var oliviaWindow = new Views.OliviaWindow
        {
            DataContext = oliviaViewModel
        };
        oliviaWindow.Closed += async (_, _) => await oliviaViewModel.DisposeAsync();
        oliviaWindow.Show();
    }

    [RelayCommand]
    private void OpenVoiceKeyer()
    {
        var vm = new VoiceKeyerViewModel(_settingsService, _transceiver, _audioPlayer);
        var window = new Views.VoiceKeyerWindow { DataContext = vm };
        window.Closed += (_, _) => vm.Dispose();
        window.Show();
    }

    [RelayCommand]
    private void OpenMt63Transmit()
    {
        var mt63ViewModel = new Mt63TransmitViewModel(_settingsService, _transceiver, _audioPlayer);
        var mt63Window = new Views.Mt63TransmitWindow
        {
            DataContext = mt63ViewModel
        };
        mt63Window.Show();
    }

    [RelayCommand]
    private void OpenFeldHellTransmit()
    {
        var feldViewModel = new FeldHellTransmitViewModel(_settingsService, _transceiver, _audioPlayer);
        var feldWindow = new Views.FeldHellTransmitWindow
        {
            DataContext = feldViewModel
        };
        feldWindow.Show();
    }

    [RelayCommand]
    private void OpenWsprTransmit()
    {
        var vm = new WsprTransmitViewModel(_settingsService, _transceiver, _audioPlayer);
        var window = new Views.WsprTransmitWindow
        {
            DataContext = vm
        };
        window.Closed += (_, _) => vm.Dispose();
        window.Show();
    }

    [RelayCommand]
    private void OpenWsprReceive()
    {
        var vm = new WsprReceiveViewModel(_settingsService);
        var window = new Views.WsprReceiveWindow
        {
            DataContext = vm
        };
        window.Closed += async (_, _) => await vm.DisposeAsync();
        window.Show();
    }

    [RelayCommand]
    private void OpenSstvTransmit()
    {
        var sstvViewModel = new SstvTransmitViewModel(_settingsService, _transceiver, _audioPlayer);
        var sstvWindow = new Views.SstvTransmitWindow
        {
            DataContext = sstvViewModel
        };
        sstvWindow.Show();
    }

    [RelayCommand]
    private void OpenMt63Receive()
    {
        var mt63ViewModel = new Mt63ReceiveViewModel(_settingsService);
        var mt63Window = new Views.Mt63ReceiveWindow
        {
            DataContext = mt63ViewModel
        };
        mt63Window.Closed += async (_, _) => await mt63ViewModel.DisposeAsync();
        mt63Window.Show();
    }

    [RelayCommand]
    private void OpenFeldHellReceive()
    {
        var vm = new FeldHellReceiveViewModel(_settingsService);
        var window = new Views.FeldHellReceiveWindow
        {
            DataContext = vm
        };
        window.Closed += async (_, _) => await vm.DisposeAsync();
        window.Show();
    }

    [RelayCommand]
    private void OpenRxAudio()
    {
        var vm = new RxAudioViewModel(_settingsService);
        var window = new Views.RxAudioWindow
        {
            DataContext = vm
        };
        window.Closed += async (_, _) => await vm.DisposeAsync();
        window.Show();
    }

    [RelayCommand]
    private void OpenSstvReceive()
    {
        var sstvViewModel = new SstvReceiveViewModel(_settingsService);
        var sstvWindow = new Views.SstvReceiveWindow
        {
            DataContext = sstvViewModel
        };
        sstvWindow.Closed += async (_, _) => await sstvViewModel.DisposeAsync();
        sstvWindow.Show();
    }

    private Views.AntennaTuneWindow? _antennaTuneWindow;

    /// The Antenna Tuning (SWR) window — one at a time, since it owns the fast SWR poll.
    [RelayCommand]
    private void OpenAntennaTune()
    {
        if (_antennaTuneWindow is not null) { _antennaTuneWindow.Activate(); return; }
        // A separate player for the tuning tone (computer speakers), made through the
        // platform factory like every other player.
        var vm = new AntennaTuneViewModel(_transceiver, AudioDevices.CreatePlayer());
        _antennaTuneWindow = new Views.AntennaTuneWindow { DataContext = vm };
        _antennaTuneWindow.Closed += (_, _) => _antennaTuneWindow = null;
        _antennaTuneWindow.Show();
    }

    [RelayCommand]
    private void OpenAutoDrive()
    {
        var vm = new AutoDriveViewModel(_settingsService, _transceiver, _audioPlayer);
        new Views.AutoDriveWindow { DataContext = vm }.Show();
    }

    [RelayCommand]
    private void OpenSetClock()
    {
        var vm = new SetClockViewModel(_transceiver, _settingsService);
        new Views.SetClockWindow { DataContext = vm }.Show();
    }

    [RelayCommand]
    private void OpenBandEdges()
    {
        var vm = new BandEdgesViewModel(_transceiver);
        var window = new Views.BandEdgesWindow { DataContext = vm };
        window.Closed += (_, _) => vm.Dispose(); // stop listening for band-edge replies
        window.Show();
    }

    [RelayCommand]
    private void OpenRadioMenu()
    {
        var vm = new RadioMenuViewModel(_transceiver, _transceiver.Model);
        new Views.RadioMenuWindow { DataContext = vm }.Show();
    }

    [RelayCommand]
    private void OpenAprsReceive()
    {
        if (_aprsBeaconService == null) return;
        var aprsViewModel = new AprsReceiveViewModel(_transceiver, _settingsService, _aprsBeaconService);
        var aprsWindow = new Views.AprsReceiveWindow
        {
            DataContext = aprsViewModel
        };
        // Dispose the receive service (and release the capture device) when closed.
        aprsWindow.Closed += async (_, _) => await aprsViewModel.DisposeAsync();
        aprsWindow.Show();
    }

    [RelayCommand]
    private void OpenRemoteAudio()
    {
        var audioViewModel = new RemoteAudioViewModel(_transceiver, _settingsService);
        var audioWindow = new Views.RemoteAudioWindow
        {
            DataContext = audioViewModel
        };
        audioWindow.Show();
    }

    [RelayCommand]
    private void OpenQsoLogger()
    {
        var loggerViewModel = new QsoLoggerViewModel(_qsoLogger, _callsignLookupSource, _lotwBridge, _settingsService.Load(), _settingsService);
        var loggerWindow = new Views.QsoLoggerWindow
        {
            DataContext = loggerViewModel
        };
        loggerWindow.Show();
    }

    // ── HELP menu (KE4CON Engineering Standard 1.3.1) ──
    /// <summary>HELP → User Manual (online): the always-current web manual in the browser.</summary>
    [RelayCommand]
    private void OpenManual() => HelpLinks.Open(AppInfo.ManualUrl);

    /// <summary>HELP → What's new: the Change Log section of the web manual.</summary>
    [RelayCommand]
    private void OpenWhatsNew() => HelpLinks.Open(AppInfo.WhatsNewUrl);

    /// <summary>HELP → About IcomRigControl: version, copyright and license.</summary>
    [RelayCommand]
    private void OpenAbout() => new Views.AboutWindow().Show();

    [RelayCommand]
    private void OpenSettings()
    {
        var settingsViewModel = new SettingsViewModel(_settingsService);
        var settingsWindow = new Views.SettingsWindow
        {
            DataContext = settingsViewModel
        };
        settingsWindow.Closed += (_, _) =>
        {
            // Re-apply integration settings when the Settings window closes.
            // Note: connection mode (Demo/Serial/Remote) requires a full app
            // restart to take effect, since it determines the Transceiver's
            // transport at construction time.
            _contactListener?.Stop();
            _radioInfoBroadcaster?.Stop();
            _contactBroadcaster?.Stop();
            _cloudlogUploader?.Stop();
            _clubLogUploader?.Stop();
            _qrzUploader?.Stop();
            _eqslUploader?.Stop();
            _hrdLogWriter?.Stop();
            ApplySettings(_settingsService.Load());
        };
        settingsWindow.Show();
    }

    [RelayCommand]
    private void ToggleLogging()
    {
        try
        {
            if (IsLogging)
            {
                _logger.Stop();
                IsLogging = false;
                LoggingStatus = "Activity log off";
            }
            else
            {
                _logger.Start();
                IsLogging = true;
                LoggingStatus = $"Activity log: {System.IO.Path.GetFileName(_logger.CurrentFilePath)}";
            }
        }
        catch (Exception ex)
        {
            LoggingStatus = $"Logging error: {ex.Message}";
        }
    }

    public async ValueTask DisposeAsync()
    {
        _contactListener?.Stop();
        _radioInfoBroadcaster?.Stop();
        _contactBroadcaster?.Stop();
        _cloudlogUploader?.Stop();
        _clubLogUploader?.Stop();
        _qrzUploader?.Stop();
        _eqslUploader?.Stop();
        _hrdLogWriter?.Stop();
        // Dispose the app-lifetime helpers that own timers / Transceiver event
        // subscriptions BEFORE the Transceiver, so their callbacks stop firing first.
        _scheduler?.Dispose();
        _swrProtection?.Dispose();
        _alertEngine?.Dispose();
        _voice.Dispose();
        _scopeRecorder.Dispose();
        _bandRecorder.Dispose();
        await _transceiver.DisposeAsync();
    }
}

/// One frequency axis label for the waterfall display.
public record WaterfallAxisLabelViewModel(string Text);

/// A selectable spectrum-scope span: the full display width in Hz plus a display
/// label (e.g. 50000 -> "50 kHz").
public record ScopeSpanOption(long Hz, string Label);
