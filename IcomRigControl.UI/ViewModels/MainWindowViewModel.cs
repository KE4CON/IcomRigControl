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
    private HrdSqliteBridge? _hrdBridge;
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

    [ObservableProperty]
    private string _frequencyDisplay = "---.---.---";

    [ObservableProperty]
    private string _mode = "---";

    [ObservableProperty]
    private bool _pttActive;

    [ObservableProperty]
    private bool _isConnected;

    [ObservableProperty]
    private string _sMeterDisplay = "S0";

    [ObservableProperty]
    private double _rfPowerPercent;

    [ObservableProperty]
    private double _swrRatio = 1.0;

    [ObservableProperty]
    private double _alcLevel;

    [ObservableProperty]
    private double _supplyVoltage;

    [ObservableProperty]
    private double _currentDraw;

    [ObservableProperty]
    private string _statusMessage = "Not connected";

    public List<string> AvailableModes { get; } = new() { "LSB", "USB", "AM", "CW", "FM" };

    /// The amateur bands the selected radio covers (built once at startup from the
    /// radio model chosen in Settings — the IC-705 adds 2 m / 70 cm). Each band
    /// button tunes to the center of that band. See BandPlan.
    public ObservableCollection<Band> Bands { get; } = new();

    /// Header above the band buttons, naming the radio whose bands these are
    /// (e.g. "Bands — IC-705"), so the display reflects the selected radio.
    public string BandsHeader { get; private set; } = "Bands";

    /// The display name of the radio model in use (e.g. "IC-705"), shown at the top
    /// of the main window so the operator can see at a glance they are running the
    /// program for the correct radio. Set at startup from the model chosen in
    /// Settings (like BandsHeader); changing the model takes effect on restart.
    public string RadioModelName { get; private set; } = "IC-7300";
    /// True only for the IC-705 — gates the D-STAR panel (a 705-only feature).
    public bool IsIc705 { get; private set; }

    // The selected radio and its tuning coverage — used to interpret a typed
    // frequency (MHz / kHz / Hz) so trailing zeros can't make a bad frequency.
    private RadioModel _radioModel = RadioModel.IC7300;
    private (long MinHz, long MaxHz) _coverage = BandPlan.CoverageHz(RadioModel.IC7300);

    // Empty by default so the box shows its "14.074 (MHz)" placeholder hint (which
    // disappears as you type) instead of a pre-filled value you'd have to delete.
    [ObservableProperty]
    private string _frequencyInput = "";

    [ObservableProperty]
    private string _aprsBeaconStatus = "APRS: not configured (see Settings)";

    [ObservableProperty]
    private bool _isSendingBeacon;

    [ObservableProperty]
    private bool _transmitInhibited;

    /// Waterfall frequency axis labels (Phase 7). Each entry has a formatted
    /// frequency string and a 0.0-1.0 fraction the UI multiplies by the
    /// waterfall's actual rendered width to position it.
    public ObservableCollection<WaterfallAxisLabelViewModel> AxisLabels { get; } = new();

    // ── Front-panel radio controls (bound to the Transceiver control API) ──
    public ObservableCollection<LevelControlViewModel> RxLevels { get; } = new();
    public ObservableCollection<LevelControlViewModel> TxLevels { get; } = new();
    public ObservableCollection<ToggleControlViewModel> FunctionToggles { get; } = new();
    public ObservableCollection<SteppedControlViewModel> SteppedControls { get; } = new();
    private readonly Dictionary<byte, LevelControlViewModel> _levelBySub = new();
    private readonly Dictionary<byte, ToggleControlViewModel> _toggleBySub = new();
    private readonly Dictionary<byte, SteppedControlViewModel> _steppedBySub = new();
    private ToggleControlViewModel? _attenuatorToggle;
    private ToggleControlViewModel? _splitToggle;

    /// FM CTCSS tone-frequency pickers (repeater TX tone and RX tone squelch).
    public ToneFrequencyViewModel? RepeaterToneVm { get; private set; }
    public ToneFrequencyViewModel? ToneSquelchVm { get; private set; }

    /// Whether the collapsible radio-controls drawer is shown. Collapsed by default
    /// so the waterfall is the hero on open; the user opens the drawer when they
    /// want the mode/band/level/function controls.
    [ObservableProperty]
    private bool _controlsExpanded;

    /// Frequency step (Hz) the tuning dial and the step buttons use.
    [ObservableProperty]
    private long _tuningStepHz = 10;

    // ── Scope controls: span, reference level, Center/Fixed mode ──────────────
    // The axis centre: the live scope centre from the waveform header (correct in
    // both Center and Fixed mode); falls back to the operating frequency before the
    // first header arrives.
    public long ScopeAxisCenterHz =>
        _transceiver.ScopeCenterHz > 0 ? _transceiver.ScopeCenterHz : _transceiver.FrequencyHz;

    // Set true while applying a value read back from the radio, so the property
    // setters below don't echo it straight back as a new command.
    private bool _applyingScopeFromRadio;

    /// Center (false) vs Fixed (true) scope display mode. Bound to a toggle in the
    /// panel; setting it sends command 27 14.
    [ObservableProperty]
    private bool _scopeFixedMode;

    partial void OnScopeFixedModeChanged(bool value)
    {
        OnPropertyChanged(nameof(ScopeModeLabel));
        if (_applyingScopeFromRadio) return;
        _ = _transceiver.SetScopeModeAsync(value ? ScopeDisplayMode.Fixed : ScopeDisplayMode.Center);
    }

    public string ScopeModeLabel => ScopeFixedMode ? "Fixed" : "Center";

    /// Scope reference level in dB (-20.0 .. +20.0, 0.5 dB steps). Bound to a slider;
    /// setting it sends command 27 19.
    [ObservableProperty]
    private double _scopeRefLevelDb;

    partial void OnScopeRefLevelDbChanged(double value)
    {
        if (_applyingScopeFromRadio) return;
        _ = _transceiver.SetScopeRefLevelAsync(value);
    }

    /// The current full-width span, formatted for display (e.g. "50 kHz").
    [ObservableProperty]
    private string _scopeSpanLabel = "50 kHz";

    /// Selectable full-width spans (twice the radio's ± half-span steps), with
    /// display labels, for the span ComboBox.
    public IReadOnlyList<ScopeSpanOption> ScopeSpanOptions { get; } = new long[]
    {
        5_000, 10_000, 20_000, 50_000, 100_000, 200_000, 500_000, 1_000_000
    }.Select(h => new ScopeSpanOption(h, FormatSpan(h))).ToList();

    /// The span the user picked in the ComboBox; setting it sends command 27 15.
    [ObservableProperty]
    private ScopeSpanOption? _selectedScopeSpan;

    partial void OnSelectedScopeSpanChanged(ScopeSpanOption? value)
    {
        if (value == null || _applyingScopeFromRadio || !IsConnected) return;
        _ = SetScopeSpanAsync(value.Hz);
    }

    private async Task SetScopeSpanAsync(long full)
    {
        await _transceiver.SetScopeSpanAsync(full);
        ScopeSpanLabel = FormatSpan(_transceiver.CurrentSpanHz);
        UpdateAxisLabels();
    }

    /// Set the span ComboBox selection to match the radio's current span, without
    /// re-sending a set command (guarded).
    private void SyncScopeSpanSelection()
    {
        var match = ScopeSpanOptions.FirstOrDefault(o => o.Hz == _transceiver.CurrentSpanHz);
        if (match == null || match == SelectedScopeSpan) return;
        _applyingScopeFromRadio = true;
        SelectedScopeSpan = match;
        _applyingScopeFromRadio = false;
    }

    private void SetScopeModeFromRadio(bool fixedMode)
    {
        _applyingScopeFromRadio = true;
        ScopeFixedMode = fixedMode;
        _applyingScopeFromRadio = false;
    }

    private void SetScopeRefLevelFromRadio(double db)
    {
        _applyingScopeFromRadio = true;
        ScopeRefLevelDb = db;
        _applyingScopeFromRadio = false;
    }

    private static string FormatSpan(long fullWidthHz)
    {
        if (fullWidthHz >= 1_000_000)
            return (fullWidthHz / 1_000_000.0).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + " MHz";
        return (fullWidthHz / 1_000.0).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + " kHz";
    }

    public MainWindowViewModel()
    {
        var docsFolder = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "IcomRigControl");
        _dataFolder = docsFolder;

        _settingsService = new SettingsService(System.IO.Path.Combine(docsFolder, "settings.json"));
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

        // Build the radio-aware band buttons + the typed-frequency coverage from
        // the selected model (set at startup; the Transceiver is built here too).
        _radioModel = radioModel;
        IsIc705 = radioModel == RadioModel.IC705;
        _coverage = BandPlan.CoverageHz(radioModel);
        RadioModelName = BandPlan.DisplayName(radioModel);
        BandsHeader = $"Bands — {BandPlan.DisplayName(radioModel)}";
        foreach (var band in BandPlan.ForModel(radioModel))
            Bands.Add(band);

        // These events fire on the serial/TCP read thread and the meter-poll
        // thread — NOT the UI thread. Every handler below writes bound
        // properties and (for frequency) mutates the AxisLabels
        // ObservableCollection, so each MUST be marshaled onto the UI thread via
        // Dispatcher.UIThread.Post or Avalonia throws "Call from invalid thread"
        // (and can leave the UI in the documented "invisible until interaction"
        // corrupted state). See CLAUDE.md: "Events fired on the UI thread via
        // Dispatcher.UIThread". This matches MainWindow.axaml.cs's WaveformUpdated.
        _transceiver.FrequencyChanged += (_, hz) =>
            Dispatcher.UIThread.Post(() =>
            {
                FrequencyDisplay = FormatFrequency(hz);
                UpdateAxisLabels();
            });

        _transceiver.ModeChanged += (_, mode) =>
            Dispatcher.UIThread.Post(() => Mode = mode);

        _transceiver.PttChanged += (_, active) =>
            Dispatcher.UIThread.Post(() => PttActive = active);

        _transceiver.MeterUpdated += (_, snapshot) =>
            Dispatcher.UIThread.Post(() =>
            {
                SMeterDisplay = snapshot.SMeterS >= 9 ? $"S9+{(int)(snapshot.SMeterDbm + 73)}dB" : $"S{snapshot.SMeterS}";
                RfPowerPercent = snapshot.RfPowerPercent;
                SwrRatio = snapshot.SwrRatio;
                AlcLevel = snapshot.AlcLevel;
                SupplyVoltage = snapshot.SupplyVoltage;
                CurrentDraw = snapshot.CurrentDraw;
            });

        // Front-panel control read-backs (and front-panel changes the radio
        // reports) update the bound slider/toggle without echoing a set back.
        _transceiver.LevelChanged += (_, e) =>
            Dispatcher.UIThread.Post(() =>
            {
                if (_levelBySub.TryGetValue(e.Sub, out var lvl)) lvl.SetFromRaw(e.Raw);
            });
        _transceiver.FunctionChanged += (_, e) =>
            Dispatcher.UIThread.Post(() =>
            {
                if (_toggleBySub.TryGetValue(e.Sub, out var tog)) tog.SetFromValue(e.Value != 0);
                if (_steppedBySub.TryGetValue(e.Sub, out var step)) step.SetFromValue((byte)e.Value);
            });
        _transceiver.AttenuatorChanged += (_, on) =>
            Dispatcher.UIThread.Post(() => _attenuatorToggle?.SetFromValue(on));
        _transceiver.SplitChanged += (_, on) =>
            Dispatcher.UIThread.Post(() => _splitToggle?.SetFromValue(on));

        // The radio's scope span is polled while the scope runs; when it changes
        // (including a change made on the radio's own front panel) redraw the
        // frequency axis labels so they stay honest against the waterfall.
        _transceiver.SpanChanged += (_, _) =>
            Dispatcher.UIThread.Post(UpdateAxisLabels);
        // Scope geometry (Center/Fixed mode, centre, edges) arrives live from the
        // waveform header; relabel the axis in BOTH modes and keep the mode toggle
        // and reference-level readout honest.
        _transceiver.ScopeGeometryChanged += (_, _) =>
            Dispatcher.UIThread.Post(() =>
            {
                UpdateAxisLabels();
                ScopeSpanLabel = FormatSpan(_transceiver.CurrentSpanHz);
                SyncScopeSpanSelection();
            });
        _transceiver.SpanChanged += (_, _) =>
            Dispatcher.UIThread.Post(SyncScopeSpanSelection);
        _transceiver.ScopeModeChanged += (_, mode) =>
            Dispatcher.UIThread.Post(() =>
                SetScopeModeFromRadio(mode is ScopeDisplayMode.Fixed or ScopeDisplayMode.ScrollFixed));
        _transceiver.ScopeRefLevelChanged += (_, db) =>
            Dispatcher.UIThread.Post(() => SetScopeRefLevelFromRadio(db));

        BuildControls();

        // Seed the span selector to the default 50 kHz full width (guarded so it
        // doesn't send a command before the radio is connected).
        _applyingScopeFromRadio = true;
        SelectedScopeSpan = ScopeSpanOptions.FirstOrDefault(o => o.Hz == 50_000);
        _applyingScopeFromRadio = false;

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

        _ = ConnectAsync();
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

    /// Recomputes the waterfall's frequency axis labels based on the
    /// Transceiver's current frequency and span. Called whenever frequency
    /// changes, and once after the scope starts.
    private void UpdateAxisLabels()
    {
        var labels = WaterfallFrequencyMapper.GenerateAxisLabels(
            ScopeAxisCenterHz, _transceiver.CurrentSpanHz, labelCount: 5);

        AxisLabels.Clear();
        foreach (var label in labels)
        {
            AxisLabels.Add(new WaterfallAxisLabelViewModel(
                WaterfallFrequencyMapper.FormatFrequencyLabel(label.FrequencyHz)));
        }
    }

    /// Called by the waterfall control when the user clicks a point on it.
    /// clickFraction is 0.0 (left edge) to 1.0 (right edge) of the rendered
    /// waterfall width. Computes the corresponding frequency and tunes there.
    [RelayCommand]
    private async Task TuneToWaterfallPosition(double clickFraction)
    {
        if (!IsConnected) return;

        int pixelX = (int)(clickFraction * 474); // 475 data points, 0-474
        long targetFreq = WaterfallFrequencyMapper.PixelToFrequency(
            pixelX, dataPointCount: 475, ScopeAxisCenterHz, _transceiver.CurrentSpanHz);

        await _transceiver.SetFrequencyAsync(targetFreq);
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

        if (!IsConnected)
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
            string freqModeSuffix = AprsPositionFormatter.FormatFrequencyBeaconComment(_transceiver.FrequencyHz, Mode);
            string comment = string.IsNullOrWhiteSpace(_currentSettings.AprsComment)
                ? freqModeSuffix
                : $"{_currentSettings.AprsComment} {freqModeSuffix}";

            string? deviceName = string.IsNullOrWhiteSpace(_currentSettings.AudioOutputDeviceName)
                ? null
                : _currentSettings.AudioOutputDeviceName;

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
                StatusMessage = $"⚠ SWR guard tripped at {swr:F1}:1 — transmit inhibited. Fix the antenna/tuner, then clear Receive-Only.";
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
                if (a.NotifyOnScreen) StatusMessage = $"🔔 {a.Text}";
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

            // HRD Logbook direct-write bridge (Phase 8e, Layer 3) — only if enabled
            if (settings.HrdBridgeEnabled && !string.IsNullOrWhiteSpace(settings.HrdDatabasePath))
            {
                _hrdBridge = new HrdSqliteBridge(settings.HrdDatabasePath);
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
            if (settings.N1mmSendEnabled) activeIntegrations.Add("N1MM send");
            if (settings.N1mmReceiveEnabled) activeIntegrations.Add("N1MM receive");
            if (settings.ContactBroadcastEnabled) activeIntegrations.Add("QSO broadcast");
            if (settings.CloudlogEnabled && !string.IsNullOrWhiteSpace(settings.CloudlogUrl)) activeIntegrations.Add("Cloudlog/Wavelog");
            if (settings.ClubLogEnabled && !string.IsNullOrWhiteSpace(settings.ClubLogEmail)) activeIntegrations.Add("Club Log");
            if (settings.QrzLogbookEnabled && !string.IsNullOrWhiteSpace(settings.QrzLogbookApiKey)) activeIntegrations.Add("QRZ logbook");
            if (settings.EqslEnabled && !string.IsNullOrWhiteSpace(settings.EqslUsername)) activeIntegrations.Add("eQSL.cc");
            if (_hrdBridge != null) activeIntegrations.Add("HRD bridge");
            if (_lotwBridge != null) activeIntegrations.Add("LoTW ready");

            IntegrationsStatus = activeIntegrations.Count > 0
                ? $"Integrations: {string.Join(", ", activeIntegrations)}"
                : "Integrations: none enabled (see Settings)";
        }
        catch (Exception ex)
        {
            // Never let a settings misconfiguration prevent the app from starting —
            // per the never-crash pattern used throughout this project.
            IntegrationsStatus = $"Integrations: error applying settings ({ex.Message})";
        }
    }

    /// Builds the front-panel control view-models (level sliders, function toggles,
    /// stepped preamp/AGC, attenuator) and indexes them by CI-V sub-command so radio
    /// read-backs can be routed to the right control. Friendly display ranges map to
    /// the radio's raw 0-255 inside LevelControlViewModel.
    private void BuildControls()
    {
        LevelControlViewModel Level(ObservableCollection<LevelControlViewModel> into,
                                    byte sub, string label, double min, double max, string unit)
        {
            var vm = new LevelControlViewModel(_transceiver, sub, label, min, max, unit);
            into.Add(vm);
            _levelBySub[sub] = vm;
            return vm;
        }

        Level(RxLevels, CivCommands.AfGain, "AF / volume", 0, 100, "%");
        Level(RxLevels, CivCommands.RfGain, "RF gain", 0, 100, "%");
        Level(RxLevels, CivCommands.SqlLevel, "Squelch", 0, 100, "%");
        Level(RxLevels, CivCommands.NrLevel, "NR level", 0, 100, "%");
        Level(RxLevels, CivCommands.NbLevel, "NB level", 0, 100, "%");
        // Passband/notch position controls read 0=CCW..128=center..255=CW, so show them
        // centered on 0 (−50 full-left … +50 full-right).
        Level(RxLevels, CivCommands.PbtInner, "PBT 1", -50, 50, "");
        Level(RxLevels, CivCommands.PbtOuter, "PBT 2", -50, 50, "");
        Level(RxLevels, CivCommands.NotchPosition, "Notch pos", -50, 50, "");

        Level(TxLevels, CivCommands.RfPower, "RF power", 0, 100, "%");
        Level(TxLevels, CivCommands.MicGain, "Mic gain", 0, 100, "%");
        Level(TxLevels, CivCommands.CompLevel, "Comp", 0, 10, "");
        Level(TxLevels, CivCommands.MonitorLevel, "Monitor", 0, 100, "%");
        Level(TxLevels, CivCommands.CwSpeed, "CW speed", 6, 48, "wpm");
        Level(TxLevels, CivCommands.CwPitch, "CW pitch", 300, 900, "Hz");
        // CW break-in delay maps raw 0..255 to 2.0..13.0 dot-lengths (IC-705 reference).
        Level(TxLevels, CivCommands.BreakInDelay, "BK-IN delay", 2, 13, "");
        Level(TxLevels, CivCommands.VoxGain, "VOX gain", 0, 100, "%");
        Level(TxLevels, CivCommands.AntiVoxGain, "Anti-VOX", 0, 100, "%");
        Level(TxLevels, CivCommands.BacklightLevel, "Backlight", 0, 100, "%");

        void Toggle(string label, byte sub)
        {
            var vm = new ToggleControlViewModel(label, sub, on => _transceiver.SetFunctionAsync(sub, on));
            FunctionToggles.Add(vm);
            _toggleBySub[sub] = vm;
        }

        Toggle("NB", CivCommands.FuncNoiseBlanker);
        Toggle("NR", CivCommands.FuncNoiseReduct);
        Toggle("ANF", CivCommands.FuncAutoNotch);
        Toggle("Notch", CivCommands.FuncManualNotch);
        Toggle("COMP", CivCommands.FuncCompressor);
        Toggle("MONI", CivCommands.FuncMonitor);
        Toggle("VOX", CivCommands.FuncVox);
        Toggle("TPF", CivCommands.FuncTwinPeak);
        Toggle("Dial lock", CivCommands.FuncDialLock);
        Toggle("Tone", CivCommands.FuncRepeaterTone);   // repeater (TX) CTCSS tone on/off
        Toggle("TSQL", CivCommands.FuncToneSquelch);    // tone squelch (RX) on/off

        // Attenuator is command 11, not a command-16 function, so it gets its own setter.
        _attenuatorToggle = new ToggleControlViewModel("ATT 20dB", null,
            on => _transceiver.SetAttenuatorAsync(on));
        FunctionToggles.Add(_attenuatorToggle);

        // Split is command 0F (not a command-16 function); own setter + optimistic state.
        _splitToggle = new ToggleControlViewModel("Split", null,
            on => _transceiver.SetSplitAsync(on));
        FunctionToggles.Add(_splitToggle);

        var preamp = new SteppedControlViewModel("Preamp", CivCommands.FuncPreamp,
            new (byte, string)[]
            {
                (CivCommands.PreampOff, "OFF"),
                (CivCommands.PreampAmp1, "AMP1"),
                (CivCommands.PreampAmp2, "AMP2"),
            },
            v => _transceiver.SetFunctionAsync(CivCommands.FuncPreamp, v));
        SteppedControls.Add(preamp);
        _steppedBySub[CivCommands.FuncPreamp] = preamp;

        var agc = new SteppedControlViewModel("AGC", CivCommands.FuncAgc,
            new (byte, string)[]
            {
                (CivCommands.AgcFast, "FAST"),
                (CivCommands.AgcMid, "MID"),
                (CivCommands.AgcSlow, "SLOW"),
            },
            v => _transceiver.SetFunctionAsync(CivCommands.FuncAgc, v));
        SteppedControls.Add(agc);
        _steppedBySub[CivCommands.FuncAgc] = agc;

        // IF filter select (FIL1/2/3). SetFilterAsync re-sends the current mode with the
        // chosen filter byte (command 06 carries mode+filter together). Read-back comes via
        // the mode reply, not a function read, so this is NOT registered in _steppedBySub.
        var filter = new SteppedControlViewModel("Filter", 0xFF,
            new (byte, string)[] { (1, "FIL1"), (2, "FIL2"), (3, "FIL3") },
            v => _transceiver.SetFilterAsync(v));
        SteppedControls.Add(filter);

        // CW break-in (16 47): OFF / Semi / Full.
        var breakIn = new SteppedControlViewModel("BK-IN", CivCommands.FuncBreakIn,
            new (byte, string)[]
            {
                (CivCommands.BreakInOff, "OFF"),
                (CivCommands.BreakInSemi, "SEMI"),
                (CivCommands.BreakInFull, "FULL"),
            },
            v => _transceiver.SetFunctionAsync(CivCommands.FuncBreakIn, v));
        SteppedControls.Add(breakIn);
        _steppedBySub[CivCommands.FuncBreakIn] = breakIn;

        // FM CTCSS tone frequencies (1B 00 repeater / 1B 01 tone squelch) — pickers.
        RepeaterToneVm = new ToneFrequencyViewModel("Repeater tone",
            hz => _transceiver.SetRepeaterToneFrequencyAsync(hz));
        ToneSquelchVm = new ToneFrequencyViewModel("TSQL tone",
            hz => _transceiver.SetToneSquelchFrequencyAsync(hz));
    }

    /// Nudge the frequency by a number of tuning steps (the tuning dial calls this
    /// with +/- as it's dragged; the step size is TuningStepHz). Clamped to the
    /// radio's coverage.
    [RelayCommand]
    private async Task NudgeFrequency(int steps)
    {
        if (!IsConnected || steps == 0) return;
        long target = Math.Clamp(_transceiver.FrequencyHz + steps * TuningStepHz,
                                 _coverage.MinHz, _coverage.MaxHz);
        await _transceiver.SetFrequencyAsync(target);
    }

    /// Set the tuning-dial step size (bound to the 10 Hz / 100 Hz / 1 kHz buttons).
    [RelayCommand]
    private void SetTuningStep(string hz)
    {
        if (long.TryParse(hz, out long v)) TuningStepHz = v;
    }

    /// Show/hide the collapsible radio-controls drawer (collapsing enlarges the waterfall).
    [RelayCommand]
    private void ToggleControlsExpanded() => ControlsExpanded = !ControlsExpanded;

    [RelayCommand]
    private async Task SetMode(string mode)
    {
        if (!IsConnected) return;
        await _transceiver.SetModeAsync(mode);
    }

    [RelayCommand]
    private async Task SetFrequency()
    {
        if (!IsConnected) return;

        // Forgiving parse: "14.074" (MHz) is the easy way, but a full Hz number
        // (14074000) or kHz (14074) also work — trailing zeros no longer matter.
        long? hz = FrequencyEntry.ParseToHz(FrequencyInput, _coverage.MinHz, _coverage.MaxHz);
        if (hz is long value)
        {
            await _transceiver.SetFrequencyAsync(value);
            // Clear the box so it returns to the placeholder, ready for the next
            // entry (the big readout already shows where you landed).
            FrequencyInput = "";
        }
        else
        {
            StatusMessage = $"Couldn't read that frequency. Try MHz, e.g. 14.074 (this radio covers "
                + $"{_coverage.MinHz / 1_000_000.0:0.###}–{_coverage.MaxHz / 1_000_000.0:0.#} MHz).";
        }
    }

    /// Tune to the center of a band button the user clicked (radio-aware list,
    /// see Bands / BandPlan).
    [RelayCommand]
    private async Task TuneToBand(Band? band)
    {
        if (!IsConnected || band is null) return;
        await _transceiver.SetFrequencyAsync(band.CenterHz);
    }

    [RelayCommand]
    private async Task TogglePtt()
    {
        if (!IsConnected) return;
        await _transceiver.SetPttAsync(!PttActive);
    }

    /// One-touch FT8 setup: puts the radio in USB-D with a wide filter (what the
    /// radio's own FT8 preset does, replicated over CI-V since the preset itself
    /// isn't CI-V-accessible). WSJT-X still does the decoding. NB/NR/AGC are left
    /// for you to set manually, exactly as Icom's preset does.
    [RelayCommand]
    private async Task SetFt8Mode()
    {
        if (!IsConnected) return;
        try
        {
            await _transceiver.SetFt8ModeAsync();
            StatusMessage = "FT8 setup: USB-D + wide filter (set NB/NR/AGC off manually).";
        }
        catch (Exception ex)
        {
            StatusMessage = $"FT8 setup error: {ex.Message}";
        }
    }

    /// Powers the radio ON via CI-V. Only works if the radio is in standby with
    /// its CI-V still alive (see the radio's remote power-off setting) — it can't
    /// wake a fully shut-down or USB-disconnected radio.
    [RelayCommand]
    private async Task PowerOnRadio()
    {
        if (!IsConnected) return;
        try
        {
            await _transceiver.PowerOnAsync();
            StatusMessage = "Sent power-ON (only works if the radio is in CI-V standby).";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Power-ON error: {ex.Message}";
        }
    }

    /// Powers the radio OFF via CI-V.
    [RelayCommand]
    private async Task PowerOffRadio()
    {
        if (!IsConnected) return;
        try
        {
            await _transceiver.PowerOffAsync();
            StatusMessage = "Sent power-OFF to the radio.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Power-OFF error: {ex.Message}";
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

    [RelayCommand]
    private void OpenNetControl()
    {
        var vm = new NetControlViewModel(_transceiver, _settingsService, _qsoLogger);
        new Views.NetControlWindow { DataContext = vm }.Show();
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
        var vm = new BackupRestoreViewModel(_dataFolder);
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
            StatusMessage = $"Macro \"{macro.Name}\" ({functionKey}) has errors — open Macros & Scripts to fix it.";
            return;
        }

        _macroCts = new System.Threading.CancellationTokenSource();
        StatusMessage = $"▶ Running macro \"{macro.Name}\" ({functionKey})…";
        var actions = new TransceiverMacroActions(
            _transceiver,
            say: (text, ct) => Task.CompletedTask,
            log: _ => { });
        var runner = new MacroRunner(actions);
        try
        {
            var result = await Task.Run(() => runner.RunAsync(parsed.Program!, _macroCts.Token));
            StatusMessage = result switch
            {
                MacroRunResult.Completed => $"Macro \"{macro.Name}\" finished.",
                MacroRunResult.Stopped => $"Macro \"{macro.Name}\" stopped.",
                _ => $"Macro \"{macro.Name}\" ended with an error.",
            };
        }
        catch (System.Exception ex)
        {
            StatusMessage = $"Macro \"{macro.Name}\" error: {ex.Message}";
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
            StatusMessage = $"Scheduled: {t.Action} {t.Parameter} ({t.TimeUtc} UTC)";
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
                    if (!_bandRecorder.IsCapturing) _bandRecorder.Start();
                    _bandRecorder.StartRecording(BandRecorder.RecordingsDir);
                    break;
                case "RecordStop":
                    _bandRecorder.StopRecording();
                    break;
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Scheduled task '{t.Action}' failed: {ex.Message}";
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
        var rigServerViewModel = new RigServerViewModel(_transceiver, _radioModel, _settingsService);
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
        var vm = new MqttViewModel(_transceiver, _radioModel, _settingsService);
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
    private void OpenPskDecode()
    {
        var pskViewModel = new PskDecodeViewModel(_settingsService, _transceiver, _audioPlayer);
        var pskWindow = new Views.PskDecodeWindow
        {
            DataContext = pskViewModel
        };
        pskWindow.Closed += async (_, _) => await pskViewModel.DisposeAsync();
        pskWindow.Show();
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

    [RelayCommand]
    private void OpenAutoDrive()
    {
        var vm = new AutoDriveViewModel(_settingsService, _transceiver, _audioPlayer);
        new Views.AutoDriveWindow { DataContext = vm }.Show();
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

    private async Task ConnectAsync()
    {
        try
        {
            await _transceiver.ConnectAsync();
            IsConnected = _transceiver.IsConnected;
            StatusMessage = IsConnected ? "Connected" : "Connection failed";

            if (IsConnected)
            {
                await _transceiver.SetFrequencyAsync(14_074_000);
                _transceiver.StartPolling(TimeSpan.FromMilliseconds(500));
                await _transceiver.StartScopeAsync(TimeSpan.FromMilliseconds(300));
                UpdateAxisLabels();
                // Read the radio's current control state so the panel sliders/toggles
                // show where the rig actually is, not their defaults.
                await _transceiver.RefreshControlsAsync();
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
    }

    private static string FormatFrequency(long hz)
    {
        // 14074000 -> "14.074.000"
        var s = hz.ToString("D9");
        return $"{s[0..3]}.{s[3..6]}.{s[6..9]}".TrimStart('0', '.');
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