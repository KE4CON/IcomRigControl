namespace IcomRigControl.Services;

/// <summary>
/// All user-configurable settings for the external integrations built in
/// Phase 8, the remote connection mode built in Phase 9, and the APRS
/// beacon settings built in Phase 10. Saved by SettingsService in the per-user
/// app-data folder (<see cref="AppPaths.SettingsFolder"/>) — never committed to source
/// control. Properties marked <see cref="SecretAttribute"/> (passwords, API keys, tokens)
/// are kept in a separate secrets.json, readable only by the user on macOS/Linux.
/// </summary>
public class AppSettings
{
    // ── Receive-only / TX inhibit ────────────────────────────────────────
    /// When true the app will not key the radio for anything (e.g. while another
    /// program owns transmit). Persisted so the choice survives a restart — a
    /// bold on-screen banner makes the state impossible to miss.
    public bool TransmitInhibited { get; set; } = false;

    // ── Radio model ──────────────────────────────────────────────────────
    /// Which supported radio this station uses: "IC7300" (default), "IC7300MK2",
    /// or "IC705". Selects the CI-V address (0x94 / 0xB6 / 0xA4). Changing it
    /// takes effect on the next app start (the Transceiver is built at startup).
    public string RadioModel { get; set; } = "IC7300";

    // ── Appearance / theme ───────────────────────────────────────────────
    // The look of the whole app, chosen in Settings and applied live + on start.
    // ThemeStyle is one of: Modern, Sdr, Hardware, Retro, Minimal, Contrast,
    // Soft, Blueprint, Tactical, Nord, Night. ThemeMode is "Light" or "Dark"
    // (ignored by the Night style, which is always dark red). AccentColor is a
    // named highlight: Cyan, Blue, Teal, Green, Lime, Amber, Orange, Red, Pink,
    // Purple (ignored by the Night style). Defaults chosen by the owner:
    // Soft raised · Light · Amber.
    public string ThemeStyle { get; set; } = "Soft";
    public string ThemeMode { get; set; } = "Light";
    public string AccentColor { get; set; } = "Amber";
    // Optional custom page background for LIGHT mode, chosen from the color wheel
    // in Settings. Stored as a "#RRGGBB" hex string; empty means "use the chosen
    // style's own light background" (the warm sand default for Soft). Ignored in
    // Dark mode and by the Night style. When set, it overrides only the page
    // background — panels, text, and accents stay the style's values.
    public string CustomLightBackground { get; set; } = "";

    // Optional custom background color for the spectrum-scope TRACE area — the band
    // just above the waterfall where the green noise-floor/peaks are drawn. Chosen from
    // the color picker in the scope control strip. Stored as a "#RRGGBB" hex string;
    // empty means the default near-black scope backing. Independent of the theme and of
    // CustomLightBackground (which colors the page, not the scope).
    public string ScopeTraceBackground { get; set; } = "";

    // Main-window layout: "Classic" (the front panel with the collapsible drawer) or
    // "Console" (the station-console layout: big display, bar meters, main dial, band and mode
    // rows, level knobs). Chosen in Settings > Appearance; applied live when Settings closes.
    // Anything other than "Console" means Classic, so older settings files keep the Classic look.
    public string MainLayout { get; set; } = "Classic";

    // How the Console layout's SIGNAL box shows the S-meter: "Bar" (the segmented bar, the default) or
    // "Needle" (a needle meter on the same S1-S9 / +60 dB scale). See SignalMeterStyle.
    public string SignalMeterStyle { get; set; } = IcomRigControl.Services.SignalMeterStyle.Bar;

    // ── My Station (location / contest identity) ─────────────────────────
    // The operator's own location, used to pre-fill contest exchanges (sent
    // state/section) and for location-derived features. KE4CON's callsign is a
    // 4-land call but the station is in Illinois, so these are set explicitly
    // rather than inferred from the callsign. State is the 2-letter US state
    // (e.g. "IL"); Section is the ARRL/RAC section abbreviation (e.g. "IL");
    // Grid is the Maidenhead locator (e.g. "EN52").
    /// The operator's own callsign, used for the [MYCALL] contest-macro placeholder
    /// and anywhere the station call is wanted. Set explicitly (not inferred from any
    /// other field). Blank is fine — macros then expand [MYCALL] to nothing.
    public string MyCallsign { get; set; } = "";
    public string MyState { get; set; } = "";
    public string MySection { get; set; } = "";
    public string MyGrid { get; set; } = "";

    // ── Cabrillo export defaults (QSO Logger → Export Cabrillo) ──────────
    // The operator's usual entry class, pre-filled into the Cabrillo header and
    // editable at export time. Valid Cabrillo values per the WWROF spec.
    public string CabrilloCategoryOperator { get; set; } = "SINGLE-OP";
    public string CabrilloCategoryPower { get; set; } = "LOW";

    // ── ICS forms export defaults (ICS Forms window) ────────────────────
    // The incident-specific header values for the ICS 309 / 214 / 213 EMCOMM
    // forms, remembered between sessions so the operator doesn't retype them.
    // Editable on the form each time; operator-supplied, never guessed.
    public string IcsIncidentName { get; set; } = "";
    public string IcsOperatorName { get; set; } = "";
    public string IcsPosition { get; set; } = "";
    public string IcsHomeAgency { get; set; } = "";

    // Net Control (directed-net operating aid): the net name, net-control
    // operator (NCO) callsign, and the preamble/closing scripts the NCO reads,
    // remembered between sessions. Operator-supplied; the roster itself is live
    // (a net is a single sitting) and not persisted.
    public string NetName { get; set; } = "";
    public string NetControlCall { get; set; } = "";
    public string NetPreamble { get; set; } = "";
    public string NetClosing { get; set; } = "";

    // Radiogram (NTS) composer: the running message log, the next message
    // number to use, and the operator's default place of origin. The station
    // of origin comes from MyCallsign. Operator-supplied; remembered between
    // sessions.
    public List<Radiogram> Radiograms { get; set; } = new();
    public int NextRadiogramNumber { get; set; } = 1;
    public string RadiogramPlaceOfOrigin { get; set; } = "";

    // Go-Kit Banks: named, portable sets of channels for a deployment ("County
    // ARES", "SKYWARN", "Field Day"). Each bank carries its own channel list and
    // can be exported/imported as a file. Operator-supplied; remembered between
    // sessions.
    public List<GoKitBank> GoKitBanks { get; set; } = new();

    // ── Phase 9: Radio connection mode ──────────────────────────────────
    /// "Demo" (default, no hardware needed), "Serial" (local USB-connected
    /// radio), or "Remote" (connect over TCP to a CivTcpServer, e.g. a Pi
    /// running --headless-server, possibly over 44Net/AMPRNet).
    public string ConnectionMode { get; set; } = "Demo";
    public string SerialPortName { get; set; } = "";
    public string RemoteHost { get; set; } = "";
    public int RemotePort { get; set; } = 7300;
    [Secret] public string RemoteAuthToken { get; set; } = "";

    // ── Network (Icom LAN): the radio's own network port (decision F) ────
    // "Network" connection mode: reach an IC-7300MK2 (Ethernet jack) or IC-705
    // (Wi-Fi) directly with Icom's network protocol, the one RS-BA1 uses, with no
    // computer at the radio. The user name and password are the radio's own
    // "Network User1" entries (MENU › SET › Network). 50001 is the radio's default
    // control port. The original IC-7300 has no network port.
    public string IcomLanHost { get; set; } = "";
    public int IcomLanControlPort { get; set; } = 50001;
    public string IcomLanUser { get; set; } = "";
    [Secret] public string IcomLanPassword { get; set; } = "";

    // ── Second radio (two-radio simultaneous, Wave 6c) ───────────────────
    // Off by default, so single-radio stations and every existing behavior are
    // completely unchanged. When enabled, a second Transceiver is connected and
    // shown side-by-side; one radio is "focused" (owns the audio/mic/transmit
    // and the decode/keyer/web windows) and the other is held receive-only.
    // These mirror the primary-radio fields above.
    public bool SecondRadioEnabled { get; set; } = false;
    public string SecondRadioModel { get; set; } = "IC705";
    public string SecondRadioConnectionMode { get; set; } = "Demo";
    public string SecondRadioSerialPortName { get; set; } = "";
    public string SecondRadioRemoteHost { get; set; } = "";
    public int SecondRadioRemotePort { get; set; } = 7300;
    [Secret] public string SecondRadioRemoteAuthToken { get; set; } = "";

    // ── Web / phone-tablet remote (browser client) ───────────────────────
    // Serves a mobile web UI (tuning, meters, PTT, later scope + audio) that
    // any phone/tablet browser on the network can open. Token-gated; use over a
    // trusted LAN or VPN. Port 8080 is the conventional alternate-HTTP port.
    public int WebRemotePort { get; set; } = 8080;
    [Secret] public string WebRemoteToken { get; set; } = "";
    // Serve the web remote over HTTPS (self-signed). Required for browser microphone
    // access, so "Hold to Talk" works from a phone over the LAN (not just localhost).
    public bool WebRemoteUseHttps { get; set; } = false;

    // Phase 12 remote audio: the server's UDP audio port (the desktop client
    // reuses RemoteHost above as the server host) and the client's capture (mic)
    // device.
    public int RemoteAudioPort { get; set; } = 7301;
    public string RemoteAudioCaptureDevice { get; set; } = "";

    // ── Rig server (Hamlib NET rigctl) ───────────────────────────────────
    // Exposes the radio over the standard Hamlib rigctl TCP protocol so other
    // ham software (WSJT-X, N1MM+, JTDX, fldigi, …) can use IcomRigControl as
    // their "radio." The protocol has no authentication, so it binds to
    // localhost by default; only enable LAN on a trusted network. 4532 is the
    // conventional rigctld port.
    public bool RigServerEnabled { get; set; } = false;
    public int RigServerPort { get; set; } = 4532;
    public bool RigServerAllowLan { get; set; } = false;
    // The Ham Radio Deluxe link (HrdRadioServer): this computer only, always started by hand.
    public int HrdLinkPort { get; set; } = HrdProtocol.DefaultPort;

    // ── MQTT / Home Assistant bridge (Wave 6) ────────────────────────────
    // Publishes the radio's live state to an MQTT broker using Home Assistant's
    // MQTT Discovery, so HA auto-creates entities; a few controls (mode, PTT) are
    // accepted back over command topics (PTT still honors Receive-Only + SWR guard).
    public bool MqttEnabled { get; set; } = false;
    public string MqttBroker { get; set; } = "";       // broker host/IP (e.g. 192.168.1.10)
    public int MqttPort { get; set; } = 1883;
    public string MqttUsername { get; set; } = "";     // blank = anonymous
    [Secret] public string MqttPassword { get; set; } = "";
    public string MqttBaseTopic { get; set; } = "icomrigcontrol";
    public string MqttDiscoveryPrefix { get; set; } = "homeassistant";
    // Stable per-station id baked into unique_ids/topics so two stations on one broker
    // don't collide. Blank = derived from the machine name.
    public string MqttStationId { get; set; } = "";

    // ── FT8 / WSJT-X traffic monitor (Wave 2) ────────────────────────────
    // The UDP port WSJT-X broadcasts its decodes on (its "UDP Server port", default
    // 2237). Address is empty for a plain localhost/unicast listen, or a multicast
    // group (224.x–239.x) when WSJT-X is configured to multicast. Receive-only.
    public int WsjtxTrafficPort { get; set; } = 2237;
    public string WsjtxTrafficAddress { get; set; } = "";

    // ── Companion launcher (Phase 13) ────────────────────────────────────
    // Optional user-set paths to the companion programs' executables, used when
    // auto-detection does not find them (empty = auto-detect). WsjtxIniPath
    // overrides where we look for WSJT-X.ini when auto-pointing it at our rig server.
    public string WsjtxPath { get; set; } = "";
    public string N1mmPath { get; set; } = "";
    public string HrdPath { get; set; } = "";
    public string WsjtxIniPath { get; set; } = "";
    // Station Programs hub (2026-12-05): the user's own + other station apps.
    public string AprsCommandPath { get; set; } = "";
    public string ActivationPlannerPath { get; set; } = "";
    public string FldigiPath { get; set; } = "";
    public string PatPath { get; set; } = "";
    // WSJT-X companion tools that attach to its UDP decode stream (not the radio).
    public string GridTrackerPath { get; set; } = "";
    public string JtAlertPath { get; set; } = "";
    public string Js8CallPath { get; set; } = "";
    // com0com CAT-port-sharing helper (2026-12-05). Overrides for the two Windows-only
    // executables when auto-detection misses them, plus the last real radio CAT port and
    // baud the user planned a split for. Empty/zero = use defaults.
    public string Com0comSetupcPath { get; set; } = "";
    public string Com0comHub4comPath { get; set; } = "";
    public string Com0comRealPort { get; set; } = "";
    public int Com0comBaud { get; set; } = 115200;

    // ── Winlink (Pat engine) ─────────────────────────────────────────────
    // The operator-selected transport (stored by enum name: Pactor/VaraHf/VaraFm/Telnet),
    // Pat's own web-UI port, and the Pactor (SCS modem) serial settings. Identity (call +
    // grid) reuses MyCallsign/MyGrid; the pat executable reuses PatPath; CAT goes to the
    // Rig Server at localhost:<RigServerPort>. Empty/zero = Pat's own default.
    public string WinlinkTransport { get; set; } = "Pactor";
    public int WinlinkHttpPort { get; set; } = 8080;
    public string WinlinkPactorPort { get; set; } = "";   // e.g. COM3 or /dev/ttyUSB0
    public int WinlinkPactorBaud { get; set; } = 57600;
    public string WinlinkVaraAddr { get; set; } = "localhost:8300";
    public int WinlinkVaraBandwidth { get; set; } = 0;    // 0 = Pat default

    // ── CW decode / zero beat ────────────────────────────────────────────
    // The receiver's CW pitch (Hz) — the tone the reader decodes and the target
    // for zero-beat. Match this to the radio's own CW Pitch menu setting.
    public double CwPitchHz { get; set; } = 600;
    // Flip the zero-beat tuning direction for CW-Reverse. Default suits CW-Normal.
    public bool CwZeroBeatReverse { get; set; } = false;
    // "CW Auto" also narrows the IF filter (FIL1/2/3) when it zero-beats. Default
    // FIL2, the radio's normally-narrower factory filter slot for CW.
    public int CwAutoFilterNumber { get; set; } = 2;

    // CW copy trainer (LICW method) — practice settings, persisted so a session resumes
    // where the operator left off. Character speed (Farnsworth element speed) and the
    // slower effective copy speed; the practice tone; the last lesson; group shape.
    public double CwTrainerCharWpm { get; set; } = 18;
    public double CwTrainerEffectiveWpm { get; set; } = 9;
    public double CwTrainerPitchHz { get; set; } = 600;
    public string CwTrainerLastLesson { get; set; } = "BC1-1";
    public int CwTrainerGroupCount { get; set; } = 5;
    public int CwTrainerGroupLength { get; set; } = 5;

    // CW SENDING trainer (LICW method) — practice-key your own code and have the app's own
    // CW reader grade it strictly. The target speed the prompt is played at, the sidetone
    // the real-key/paddle path listens for, the last lesson, and whether the sound-card
    // (real key) input is used instead of the on-screen/keyboard straight key.
    public double CwSendTrainerCharWpm { get; set; } = 18;
    public double CwSendTrainerPitchHz { get; set; } = 600;
    public string CwSendTrainerLastLesson { get; set; } = "BC1-1";
    public bool CwSendTrainerUseSoundCard { get; set; } = false;

    // RTTY decode: swap mark/space (wrong-sideband / reversed signal).
    public bool RttyReverse { get; set; } = false;

    // PSK31 decode: the audio sub-carrier (Hz) the decoder centers on. Set this to
    // where the signal sits in the passband; the AFC fine-tracks ~+/-6 Hz around it.
    // 1000 Hz is a common PSK31 tone.
    public double PskCenterHz { get; set; } = 1000;

    // PSK speed (symbol rate, baud): 31.25 = PSK31, 62.5 = PSK63, 125 = PSK125. The
    // decoder and transmitter use the same engine at any of these.
    public double PskBaud { get; set; } = 31.25;

    // Use QPSK (convolutionally coded, Viterbi-decoded) instead of plain BPSK at the same
    // baud. true = QPSK31 (copies better in noise, but sideband-sensitive); false = BPSK.
    public bool PskQpsk { get; set; } = false;

    // Text Modes window (Olivia, MFSK, THOR...): the setting by its on-air name ("Olivia 8/500"), the audio center (Hz), and
    // whether to show text at the lowest usable signal, where noise prints a stray character now and then.
    public string OliviaModeName { get; set; } = "Olivia 8/500";
    public double OliviaCenterHz { get; set; } = 1500;
    public bool OliviaWeakSignals { get; set; } = false;

    // MT63 transmit: bandwidth (500/1000/2000 Hz) and interleave (false = short/32,
    // true = long/64). Wider + longer interleave is more robust but slower / less selective.
    // 1000 Hz short is the common HF keyboard-chat setting.
    public int Mt63BandwidthHz { get; set; } = 1000;
    public bool Mt63LongInterleave { get; set; } = false;

    // Feld-Hell transmit: the audio tone (Hz) the on-off-keyed carrier sits on. 1500 Hz is
    // fldigi's default Feld-Hell pitch; both stations just need to be roughly on the same tone.
    public double FeldHellCenterHz { get; set; } = 1500;
    // Which kind of Hell both windows use: a name from HellSetting.All.
    public string HellKind { get; set; } = "Feld-Hell";

    // SSTV transmit: which mode to send (the SstvModeId name — "MartinM1", "Pd120",
    // ...). Martin M1 is the most common HF color mode, so it's the default.
    public string SstvModeName { get; set; } = "MartinM1";

    // WSPR transmit (beacon): the fixed message is callsign + 4-char Maidenhead grid + power in
    // dBm. Blank callsign/grid fall back to MyCallsign / the first 4 chars of MyGrid at send time.
    // 37 dBm = 5 W. BaseTone is the audio tone (Hz) of WSPR symbol 0 inside USB — 1500 Hz centers
    // the signal in a receiver's conventional 1400-1600 Hz WSPR passband. AlignToEvenMinute waits
    // for the next even UTC minute (+1 s) before keying, as the WSPR protocol requires.
    public string WsprCallsign { get; set; } = "";
    public string WsprGrid { get; set; } = "";
    public int WsprPowerDbm { get; set; } = 37;
    public double WsprBaseToneHz { get; set; } = 1500;
    public bool WsprAlignToEvenMinute { get; set; } = true;

    // IC-705 battery monitor: the supply voltage (volts) at or below which the battery readout
    // warns, while the radio is on its battery pack. Only meaningful on battery (on an external
    // supply the voltage sits near 13.8 V and no warning shows). Default 6.5 V suits the stock
    // 2-cell Li-ion pack; set it to suit your battery. (For a push/voice alarm, use Alerts.)
    public double BatteryLowVoltage { get; set; } = 6.5;

    // Station-ID reminder (FCC §97.119 — identify at least every 10 minutes).
    public bool IdTimerEnabled { get; set; } = false;
    public int IdTimerMinutes { get; set; } = 10;

    // Set Radio Clock: push date/time/UTC-offset to the radio over CI-V (fixes a dead
    // backup-battery radio that forgets the clock each power-off). Source = Pc / Ntp / Gps.
    public bool ClockAutoSetOnConnect { get; set; } = false;
    public string ClockSource { get; set; } = "Pc";
    public string ClockNtpServer { get; set; } = "pool.ntp.org";

    // SWR protection: auto-unkey + TX-inhibit if SWR exceeds the threshold while transmitting.
    public bool SwrGuardEnabled { get; set; } = false;
    public double SwrGuardThreshold { get; set; } = 3.0;

    // Auto-drive / ALC calibration: the calibrated TX-audio drive gain (0.0-1.0) that scales
    // the generated audio for the in-app digital modes (RTTY/PSK/MT63/Feld-Hell), so the radio's
    // measured ALC sits at the digital target (near zero / just flickering). 1.0 = no reduction
    // (the pre-calibration default). Set by the auto-drive calibrator; applied by AudioTransmitter.
    // ALC itself is a READ-ONLY meter (15 13) — this tunes drive, it does not "set the ALC".
    public double TxDriveGain { get; set; } = 1.0;

    // Push notifications to a phone via ntfy.sh (install the ntfy app, subscribe to the topic).
    public bool PushEnabled { get; set; } = false;
    public string PushTopic { get; set; } = "";

    // Scheduled station actions (nets, unattended Pi operation).
    public List<ScheduledTask> ScheduledTasks { get; set; } = new();

    // Operating profiles — one-click named freq/mode(/filter) setups the operator recalls
    // instantly ("40m FT8", "20m SSB DX"). App-side favorites, not radio memory channels.
    public List<OperatingProfile> OperatingProfiles { get; set; } = new();

    // Alert rules — operator-defined meter watchers that notify on-screen / phone / voice
    // when a value (SWR, supply voltage, S-meter, etc.) crosses a threshold. Read-only:
    // the engine only reads meters and notifies, it never keys or tunes.
    public List<AlertRule> AlertRules { get; set; } = new();

    // Macros / scripts — named sequences of radio actions (freq/mode/PTT/CW/wait/repeat…)
    // the operator runs with one click or a function key. All keying inside a macro routes
    // through the Transceiver, so TX-Inhibit + the SWR guard still apply.
    public List<Macro> Macros { get; set; } = new();

    // Voice keyer — software voice memories recorded to WAV files on the PC and played
    // into the radio's transmit audio on one click (honoring TX-Inhibit + the SWR guard).
    public List<VoiceKeyerMessage> VoiceKeyerMessages { get; set; } = new();
    // The input (capture) device used to record voice-keyer messages ("" = system default).
    public string VoiceKeyerCaptureDevice { get; set; } = "";

    // ── Phase 10: APRS beacon settings ──────────────────────────────────
    public string AprsCallsign { get; set; } = "";
    public int AprsSsid { get; set; } = 9; // 9 is the conventional SSID for mobile/HF APRS
    public char AprsSymbolTable { get; set; } = '/';
    public char AprsSymbolCode { get; set; } = '>'; // car/mobile symbol
    public string AprsComment { get; set; } = "";
    public double AprsLatitude { get; set; } = 0;
    public double AprsLongitude { get; set; } = 0;
    public string AudioOutputDeviceName { get; set; } = ""; // empty = system default
    public int AprsBeaconIntervalMinutes { get; set; } = 10; // 0 = manual only, no auto-beacon
    // Auto-reply ":ackNN" when someone sends us a numbered APRS message.
    public bool AprsAutoAck { get; set; } = true;

    // ── Phase 8c: Callsign lookup ────────────────────────────────────────
    public string CallsignLookupSource { get; set; } = "Callook"; // "Callook", "QRZ", or "HamQTH"
    public string QrzUsername { get; set; } = "";
    [Secret] public string QrzPassword { get; set; } = "";
    public string HamQthUsername { get; set; } = "";
    [Secret] public string HamQthPassword { get; set; } = "";

    // ── Phase 8d: LoTW ────────────────────────────────────────────────────
    public string TqslExecutablePath { get; set; } = "";

    // ── Phase 8e: HRD Logbook ────────────────────────────────────────────
    public bool HrdBridgeEnabled { get; set; } = false;
    public string HrdDatabasePath { get; set; } = "";

    // ── Phase 8f: N1MM / WSJT-X UDP integration ─────────────────────────
    public bool N1mmSendEnabled { get; set; } = false;
    public bool N1mmReceiveEnabled { get; set; } = false;
    public List<(string Ip, int Port)> N1mmDestinations { get; set; } = new();
    public int ContactListenPort { get; set; } = 12070;
    // Broadcast each QSO logged live in THIS program as an N1MM-style contactinfo
    // packet to N1mmDestinations, so other loggers (Log4OM, N1MM+, DXKeeper, …)
    // record it automatically. Distinct from N1mmSendEnabled (which sends rig STATE).
    public bool ContactBroadcastEnabled { get; set; } = false;

    // ── Cloudlog / Wavelog web-logbook push ─────────────────────────────
    // Upload each QSO logged live here to a Cloudlog/Wavelog instance via its v1
    // HTTP API. The API key is a secret — it is kept in secrets.json, like the
    // QRZ/HamQTH passwords. Station profile id is a number from the Cloudlog UI.
    public bool CloudlogEnabled { get; set; } = false;
    public string CloudlogUrl { get; set; } = "";
    [Secret] public string CloudlogApiKey { get; set; } = "";
    public string CloudlogStationProfileId { get; set; } = "";

    // ── Club Log real-time upload (DXCC / award tracking) ────────────────
    // Upload each QSO logged live here to Club Log via realtime.php. Password and
    // API key are secrets — they are kept in secrets.json, like the QRZ/HamQTH
    // passwords. Email is the registered Club Log account e-mail (not a callsign);
    // callsign is the station call the log is filed under (falls back to MyCallsign).
    public bool ClubLogEnabled { get; set; } = false;
    public string ClubLogEmail { get; set; } = "";
    [Secret] public string ClubLogPassword { get; set; } = "";
    public string ClubLogCallsign { get; set; } = "";
    [Secret] public string ClubLogApiKey { get; set; } = "";

    // ── QRZ.com Logbook upload ───────────────────────────────────────────
    // Upload each QSO logged live here to the operator's QRZ.com logbook via its
    // Logbook API. The logbook ACCESS KEY is a per-logbook key found on the QRZ
    // website — DISTINCT from the QRZ XML-lookup subscription (QrzUsername/Password
    // above). It's a secret, so it lives only in secrets.json ([Secret]).
    public bool QrzLogbookEnabled { get; set; } = false;
    [Secret] public string QrzLogbookApiKey { get; set; } = "";

    // ── eQSL.cc upload ───────────────────────────────────────────────────
    // Upload each QSO logged live here to the operator's eQSL.cc account via its
    // real-time ADIF interface. The username is the eQSL account callsign; the
    // password is a secret, so it lives only in secrets.json ([Secret]).
    public bool EqslEnabled { get; set; } = false;
    public string EqslUsername { get; set; } = "";
    [Secret] public string EqslPassword { get; set; } = "";

    // ── Voice announcements (accessibility / hands-free) ─────────────────
    /// Master switch for spoken announcements (off by default). The sub-flags choose
    /// what gets spoken; all speak via the platform TTS (Windows SAPI, macOS say,
    /// Linux/Pi espeak).
    public bool VoiceEnabled { get; set; } = false;
    public bool VoiceAnnounceFrequency { get; set; } = true;   // speak freq+mode after tuning settles
    public bool VoiceAnnounceIdReminder { get; set; } = true;  // speak the FCC 10-minute ID reminder
    public bool VoiceAnnounceAlerts { get; set; } = true;      // speak SWR-trip / new-DXCC alerts

    // ── DXCC country file (cty.dat) ──────────────────────────────────────
    /// Set once a full cty.dat has been imported/downloaded, so it reloads on the
    /// next startup for full (~340-entity) DXCC resolution. Empty = use the built-in
    /// curated table. Normally the cache path under Documents/IcomRigControl.
    public string CtyDatPath { get; set; } = "";

    // ── DX Cluster ───────────────────────────────────────────────────────
    /// DX cluster telnet host (e.g. "dxc.nc7j.com"), port, and the callsign used
    /// to log in. Saved when you connect from the DX Cluster window.
    public string DxClusterHost { get; set; } = "";
    public int DxClusterPort { get; set; } = 7373;
    public string DxClusterLoginCall { get; set; } = "";

    // ── CW keyer message memories (sent via CI-V command 17) ────────────
    /// Up to 8 editable CW macros. "MYCALL" is a placeholder to replace with a
    /// real callsign. Each is capped at 30 characters when transmitted.
    public List<string> CwMessages { get; set; } = new()
    {
        "CQ CQ CQ DE MYCALL MYCALL K",
        "MYCALL",
        "R TU 73 GL",
        "QRZ? DE MYCALL",
        "", "", "", ""
    };

    // ── Contest ergonomics (RTTY/CW keyboard contesting) ───────────────
    /// Up to 8 editable contest "function-key" macros (F1-F8). Each is free text with
    /// bracketed placeholders expanded live by ContestMacroExpander: [MYCALL] [CALL]
    /// [RST] [SERIAL] [NR] [EXCH] [NAME]. Used from the QSO Logger's contest panel; the
    /// expanded text can be pasted into the RTTY transmit box to send the exchange.
    public List<string> ContestMacros { get; set; } = new()
    {
        "CQ TEST [MYCALL] [MYCALL] TEST",
        "[CALL] 599 [SERIAL] [EXCH]",
        "[CALL] TU [MYCALL]",
        "[CALL] AGN 599 [SERIAL] [EXCH] [SERIAL] [EXCH]",
        "QRZ? [MYCALL]",
        "[CALL] R 599 [SERIAL] [EXCH]",
        "", ""
    };

    /// Path to an optional MASTER.SCP master callsign list for super-check-partial.
    /// Empty = none imported (SCP then suggests from your own log only).
    public string MasterScpPath { get; set; } = "";

    // ── D-STAR / DV (IC-705) call-sign routing + message ────────────────
    /// Last-used DV call signs and TX message, so the D-STAR window restores your
    /// routing between sessions. UR defaults to CQCQCQ (a simplex/local DV call).
    public string DStarMyCall { get; set; } = "";
    public string DStarMyNote { get; set; } = "";
    public string DStarUrCall { get; set; } = "CQCQCQ";
    public string DStarRpt1 { get; set; } = "";
    public string DStarRpt2 { get; set; } = "";
    public string DStarTxMessage { get; set; } = "";

    /// Last-used D-PRS (GPS-over-D-STAR) transmit identity, restored in the GPS/D-PRS
    /// window. Symbol is the 2-character APRS symbol; SSID 0-15 (-1..-15, 0 = none shown);
    /// comment is a short free-text status up to 43 characters.
    public string DPrsSymbol { get; set; } = "/>";    // car (a sensible mobile default)
    public int DPrsSsid { get; set; } = 9;             // matches the HF-APRS mobile default
    public string DPrsComment { get; set; } = "";

    // ── Satellite tracking (V2) ─────────────────────────────────────────
    /// The satellite name last selected in the Satellite window (restored next session).
    public string SatelliteLastSelected { get; set; } = "";
    /// Observer antenna height above sea level, meters. Used for pass geometry; 0 is fine
    /// for casual use (a few meters of height barely moves LEO look angles).
    public double StationAltitudeMeters { get; set; } = 0;

    // --- RX audio equalizer / notch (the RX EQ window) ---------------------------
    // A software receive-audio tone shaper + heterodyne notch, applied to a monitored
    // audio path on the PC. Receive-only (plays processed RX audio; never transmits).
    public double RxEqLowDb { get; set; } = 0;        // low-band (~300 Hz) boost/cut, dB
    public double RxEqMidDb { get; set; } = 0;        // mid-band (~1 kHz) boost/cut, dB
    public double RxEqHighDb { get; set; } = 0;       // high-band (~2.4 kHz) boost/cut, dB
    public bool RxEqNotchEnabled { get; set; } = false;
    public double RxEqNotchHz { get; set; } = 1000;   // manual notch center frequency
    public bool RxEqNotchAuto { get; set; } = false;  // auto-park the notch on the loudest tone
    public string RxEqCaptureDevice { get; set; } = "";   // input (radio RX audio); "" = default
    public string RxEqOutputDevice { get; set; } = "";    // output (PC speakers); "" = default
}