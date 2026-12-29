using IcomRigControl.CivEngine;

namespace IcomRigControl.RigModel;

/// <summary>
/// The stored contents of one band-stacking register (command 1A 01): the frequency
/// and mode last used on that band in that register slot.
/// </summary>
public readonly record struct BandStackingRegister(byte Band, byte Register, long FrequencyHz, string Mode);

/// <summary>FM duplex (repeater) direction (command 0F 10/11/12).</summary>
public enum DuplexMode { Simplex, Minus, Plus }

/// <summary>
/// High-level radio model. Owns the transport and CI-V engine pieces,
/// exposes clean async methods and events. This is the only class that
/// Services and UI should ever talk to directly.
/// </summary>
public partial class Transceiver : IAsyncDisposable
{
    private readonly ICivTransport _transport;
    private readonly CivFrameBuilder _builder;
    private readonly CivFrameParser _parser;
    private readonly byte _radioAddress;
    private readonly MeterProfile _meterProfile;
    private readonly ClockItems _clockItems;

    /// The per-radio CI-V Time-Set item numbers (command 1A 05 &lt;Hi&gt; &lt;lo&gt;). The three
    /// supported radios use DIFFERENT item numbers — grounded on the IC-705 and
    /// IC-7300MK2 CI-V references and the long-used IC-7300 community tooling. The data
    /// formats are identical (BcdCodec.EncodeDate/EncodeTime/EncodeUtcOffset). Ntp is
    /// null on the plain IC-7300 (no NTP-function item). See the Set-Radio-Clock grounding.
    private readonly record struct ClockItems(byte Hi, byte DateLo, byte TimeLo, byte UtcLo, byte? NtpLo);

    private CancellationTokenSource? _pollCts;
    private Task? _pollTask;

    // Meter-cycle completion: set when the reply to the LAST meter read of a poll
    // cycle arrives, so the published MeterSnapshot carries THIS cycle's readings.
    // (Before 2026-12-19 the snapshot was built straight after the requests were
    // written, before any reply — so every reading on screen was one poll old.)
    private TaskCompletionSource<bool>? _meterCycle;
    private byte _meterCycleLastSub = CivCommands.MeterId;
    private TaskCompletionSource<SwrReading>? _pendingSwr;
    private TaskCompletionSource<OperatingModeState>? _pendingModeState;

    private TaskCompletionSource<long>? _pendingFreqResponse;
    private TaskCompletionSource<string>? _pendingModeResponse;

    private CancellationTokenSource? _scopeCts;
    private Task? _scopeTask;

    public bool IsConnected { get; private set; }
    public long FrequencyHz { get; private set; }
    public string Mode { get; private set; } = string.Empty;
    /// Width of the selected IF filter in Hz (command 1A 03), or 0 when not known yet or the mode
    /// (FM, WFM, DV) has no width.
    public int FilterWidthHz { get; private set; }
    public bool PttActive { get; private set; }

    /// Receive-only / TX inhibit. When true, this Transceiver refuses to KEY the
    /// radio through ANY path — PTT, CW keyer, voice memory (and therefore the
    /// beacon and remote-audio TX, which key via SetPttAsync). Un-keying and stop
    /// commands are always allowed. This is the central, provable "won't transmit"
    /// guarantee (e.g. while another program such as APRS-Command owns transmit).
    public bool TransmitInhibited { get; set; }

    public double SMeterDbm { get; private set; }
    public int SMeterS { get; private set; }
    public double RfPowerPercent { get; private set; }
    public double SwrRatio { get; private set; } = 1.0;
    public double AlcLevel { get; private set; }
    public double SupplyVoltage { get; private set; }
    public double CurrentDraw { get; private set; }

    /// Whether the radio is on external power or its battery pack (CI-V 1A 0B, chiefly the
    /// IC-705). Unknown until first read; stays Unknown on radios that don't report it.
    public PowerSource PowerSource { get; private set; } = PowerSource.Unknown;

    // ── Radio control state (command 14 levels, command 16 functions, attenuator) ──
    // Last-known value of each settable level (CI-V command 14 sub-command -> raw
    // 0-255) and function (command 16 sub-command -> value), updated both when we
    // set one and when a read reply arrives. The UI binds to these so a slider or
    // toggle reflects the radio's real state and stays in sync with front-panel
    // changes. Keyed by the verified CivCommands sub-command constants.
    private readonly Dictionary<byte, int> _levels = new();
    private readonly Dictionary<byte, int> _functions = new();
    // Raw value bytes of SET-menu items (command 1A 05), keyed by the (item hi, item lo)
    // number. Type-agnostic here — the RadioMenuCatalog (Services) coerces value⇄bytes by
    // the item's catalog type. Stays in sync as items are set here or read back.
    private readonly Dictionary<(byte Hi, byte Lo), byte[]> _setItems = new();

    public IReadOnlyDictionary<byte, int> Levels => _levels;
    public IReadOnlyDictionary<byte, int> Functions => _functions;
    public IReadOnlyDictionary<(byte Hi, byte Lo), byte[]> SetItems => _setItems;
    public bool AttenuatorOn { get; private set; }
    /// Whether split (transmit on a different VFO) is on. Set optimistically when
    /// SetSplitAsync is called (the IC-7300/705 have no plain split-read we poll).
    public bool SplitOn { get; private set; }
    /// The UNSELECTED VFO's frequency in Hz — the transmit frequency when split is on
    /// (command 25 01). Read on split-on and polled while split is on.
    public long UnselectedVfoFrequencyHz { get; private set; }

    /// The RIT / delta-TX offset frequency in Hz (±9999), shared by both. Updated
    /// from the radio (command 21 00 reply) and optimistically when set.
    public int RitOffsetHz { get; private set; }
    /// Whether RIT (receiver incremental tuning) is on (command 21 01).
    public bool RitOn { get; private set; }
    /// Whether delta-TX (transmit frequency offset) is on (command 21 02).
    public bool DeltaTxOn { get; private set; }

    /// Whether the internal antenna tuner is switched into line (command 1C 01).
    public bool TunerOn { get; private set; }
    /// Raised when the antenna-tuner on/off state changes.
    public event EventHandler<bool>? TunerChanged;

    /// Raised when the RIT / delta-TX offset frequency changes (Hz, signed).
    public event EventHandler<int>? RitOffsetChanged;
    /// Raised when the RIT on/off state changes.
    public event EventHandler<bool>? RitChanged;
    /// Raised when the delta-TX on/off state changes.
    public event EventHandler<bool>? DeltaTxChanged;

    /// Raised when a SET-menu item value changes (set or read back): (item hi, item lo,
    /// raw value bytes in the item's own format).
    public event EventHandler<(byte Hi, byte Lo, byte[] Value)>? SetItemChanged;
    /// Raised when a level value changes (set or read back): (sub-command, raw 0-255).
    public event EventHandler<(byte Sub, int Raw)>? LevelChanged;
    /// Raised when a function value changes (set or read back): (sub-command, value).
    public event EventHandler<(byte Sub, int Value)>? FunctionChanged;
    /// Raised when the attenuator on/off state changes.
    public event EventHandler<bool>? AttenuatorChanged;
    /// Raised when the split on/off state changes.
    public event EventHandler<bool>? SplitChanged;
    /// Raised when the unselected (split transmit) VFO frequency is read (command 25 01).
    public event EventHandler<long>? UnselectedVfoFrequencyChanged;

    public bool IsScopeRunning { get; private set; }

    /// The full width of the Center-mode scope display, in Hz (low edge to high
    /// edge). The radio's own span setting is the ± half-span, so this is twice
    /// that. Kept in sync with the radio by polling command 27 15 while the
    /// scope runs, so a span change made on the radio's own front panel is
    /// reflected in the app's axis labels and click-to-tune. See CLAUDE.md.
    public long CurrentSpanHz { get; private set; } = 50_000;
    public int[] LastWaveform { get; private set; } = Array.Empty<int>();

    /// Raised when the scope span read back from the radio changes (argument is
    /// the full display width in Hz, i.e. twice the radio's ± half-span).
    public event EventHandler<long>? SpanChanged;

    /// The current scope display mode (Center / Fixed / Scroll), read live from the
    /// command 27 00 waveform header and from 27 14 read-backs. Defaults to Center.
    public ScopeDisplayMode ScopeMode { get; private set; } = ScopeDisplayMode.Center;

    /// True when the scope is in a Fixed-type display mode (Fixed or Scroll-F). In
    /// these modes the display width is the span between the two edge frequencies
    /// carried by the 27 00 waveform header — NOT the Center-mode ± half-span set by
    /// command 27 15 — so the 27 15 span read-back must not be allowed to overwrite it.
    public bool IsScopeFixedMode =>
        ScopeMode is ScopeDisplayMode.Fixed or ScopeDisplayMode.ScrollFixed;

    /// The centre frequency of the scope display, in Hz. In Center mode this tracks
    /// the operating frequency; in Fixed mode it is the midpoint of the two edge
    /// frequencies. Driven live by the 27 00 waveform header so the axis is correct
    /// in BOTH modes. Falls back to the operating frequency until the first header
    /// arrives (so a freshly-started Center scope still labels correctly).
    public long ScopeCenterHz { get; private set; }

    /// The Fixed-mode lower and higher edge frequencies, in Hz (0 in Center mode).
    public long ScopeLowerEdgeHz { get; private set; }
    public long ScopeHigherEdgeHz { get; private set; }

    /// The scope reference level, in dB (-20.0 .. +20.0), last set or read back.
    public double ScopeRefLevelDb { get; private set; }

    /// Raised when the scope geometry (mode, centre, span or edges) read from the
    /// waveform header changes — the UI relabels the frequency axis in response.
    public event EventHandler? ScopeGeometryChanged;
    /// Raised when the scope display mode (Center/Fixed/Scroll) changes.
    public event EventHandler<ScopeDisplayMode>? ScopeModeChanged;
    /// Raised when the scope reference level is read back from the radio.
    public event EventHandler<double>? ScopeRefLevelChanged;

    // ── D-STAR / DV state (IC-705) ──────────────────────────────────────────────
    // Last call signs / message we sent to the radio (cached so the UI reflects what
    // was set), plus the most recently decoded received call signs and message.
    public string DvMyCall { get; private set; } = "";
    public string DvMyNote { get; private set; } = "";
    public string DvUrCall { get; private set; } = "";
    public string DvRpt1 { get; private set; } = "";
    public string DvRpt2 { get; private set; } = "";
    public string DvTxMessage { get; private set; } = "";
    public DvRxCall? LastDvRxCall { get; private set; }
    public DvRxMessage? LastDvRxMessage { get; private set; }
    // The radio's own GPS fix (last 23 00 reply) and the most recently received D-PRS station.
    public MyPosition? LastMyPosition { get; private set; }
    public DPrsStation? LastDPrsStation { get; private set; }

    /// Raised when the radio reports received DV call signs (polled or auto-output).
    public event EventHandler<DvRxCall>? DvRxCallReceived;
    /// Raised when the radio reports a received DV message.
    public event EventHandler<DvRxMessage>? DvRxMessageReceived;
    /// Raised when the radio reports its own GPS position (reply to 23 00).
    public event EventHandler<MyPosition>? MyPositionReceived;
    /// Raised when the radio reports a received D-PRS station (polled or auto-output).
    public event EventHandler<DPrsStation>? DPrsStationReceived;

    /// Raised when the power-source type is read back (reply to 1A 0B).
    public event EventHandler<PowerSource>? PowerSourceChanged;

    public event EventHandler<MeterSnapshot>? MeterUpdated;

    /// Raised for every SWR meter reply (15 12) the moment it arrives — from the
    /// background poll, the fast tune poll, or <see cref="ReadSwrNowAsync"/>.
    public event EventHandler<SwrReading>? SwrMeasured;

    /// The interval and meter set of the running background poll (meaningful
    /// while <see cref="IsPolling"/>).
    public TimeSpan PollInterval { get; private set; }
    public MeterPollSet PollSet { get; private set; } = MeterPollSet.All;
    public bool IsPolling => _pollCts is not null;

    /// Set (to the tune power cap, in percent) while the Tune window's low-power
    /// tune carrier or SWR sweep has the radio keyed; null otherwise. The SWR guard
    /// reads it: during a capped low-power tune the guard does not unkey on high SWR
    /// (an antenna that is being tuned is expected to be far off), and the tune
    /// controller itself unkeys if the power reading rises above the cap.
    public double? TuneCarrierPowerCapPercent { get; set; }
    public event EventHandler<long>? FrequencyChanged;
    public event EventHandler<string>? ModeChanged;
    /// Raised when the width of the selected IF filter is read back or set (Hz; 1A 03).
    public event EventHandler<int>? FilterWidthChanged;
    public event EventHandler<bool>? PttChanged;
    public event EventHandler<int[]>? WaveformUpdated;

    /// The radio model this Transceiver drives (set at construction). Lets the UI
    /// label a per-radio panel and lets RadioManager tell the two radios apart.
    public RadioModel Model { get; }

    /// The CI-V address this Transceiver talks to (from <see cref="Model"/>).
    public byte RadioAddress => _radioAddress;

    public Transceiver(ICivTransport transport, RadioModel model)
    {
        _transport = transport;
        Model = model;
        _radioAddress = model switch
        {
            RadioModel.IC7300MK2 => CivCommands.Addr7300Mk2,
            RadioModel.IC705 => CivCommands.Addr705,
            _ => CivCommands.Addr7300
        };
        // The Vd/Id meter scales differ between the battery/QRP IC-705 and the
        // desk/100 W IC-7300 family — see MeterProfile and the cross-model audit.
        _meterProfile = model == RadioModel.IC705
            ? MeterProfile.Ic705
            : MeterProfile.Ic7300Family;
        // Clock Time-Set item numbers differ per radio (CI-V 1A 05). Grounded:
        //   IC-7300    date 00 94 | time 00 95 | UTC 00 96 (no NTP item)
        //   IC-7300MK2 date 01 32 | time 01 33 | NTP 01 34 | UTC 01 36
        //   IC-705     date 01 65 | time 01 66 | NTP 01 67 | UTC 01 70
        _clockItems = model switch
        {
            RadioModel.IC7300MK2 => new ClockItems(0x01, 0x32, 0x33, 0x36, 0x34),
            RadioModel.IC705     => new ClockItems(0x01, 0x65, 0x66, 0x70, 0x67),
            _                    => new ClockItems(0x00, 0x94, 0x95, 0x96, null), // IC-7300
        };
        _builder = new CivFrameBuilder(_radioAddress);
        _parser = new CivFrameParser();

        _transport.DataReceived += OnDataReceived;
    }

    public async Task ConnectAsync(CancellationToken ct = default)
    {
        await _transport.OpenAsync(ct);
        IsConnected = _transport.IsOpen;
    }

    public async Task DisconnectAsync()
    {
        StopStateSync();
        StopPolling();
        StopScope();
        await _transport.CloseAsync();
        IsConnected = false;
    }

    public async Task SetFrequencyAsync(long hz, CancellationToken ct = default)
    {
        var frame = _builder.SetFrequency(hz);
        Hold(CivCommands.ReadFrequency);
        await _transport.WriteAsync(frame, ct);
        if (hz != FrequencyHz) ForgetFmSettingsRead();
        FrequencyHz = hz;
        FrequencyChanged?.Invoke(this, hz);
    }

    public async Task SetPttAsync(bool transmit, CancellationToken ct = default)
    {
        // Receive-only guard: refuse to KEY (always allow un-key, for safety).
        if (transmit && TransmitInhibited) return;

        var frame = _builder.SetPtt(transmit);
        await _transport.WriteAsync(frame, ct);
        PttActive = transmit;
        PttChanged?.Invoke(this, transmit);
    }

    /// Power the radio ON via CI-V (18 01), with a wake-up preamble. Only works
    /// if the radio is in CI-V standby (not fully shut down / USB-disconnected).
    /// See CLAUDE.md "Remote Power ON/OFF".
    public Task PowerOnAsync(CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.PowerOn(), ct);

    /// Power the radio OFF via CI-V (18 00).
    public Task PowerOffAsync(CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.PowerOff(), ct);

    /// True if this radio exposes an NTP-function Time-Set item (IC-705 / IC-7300MK2).
    /// The plain IC-7300 has no such item, so we only ever push date/time/offset to it.
    public bool HasNtpSetting => _clockItems.NtpLo.HasValue;

    /// Set the radio's internal clock over CI-V (Time-Set group 1A 05). Writes the DATE,
    /// the 24-hour LOCAL TIME, and the UTC OFFSET so the radio's clock AND its UTC readout
    /// are both correct. The item numbers are model-specific (see <see cref="ClockItems"/>);
    /// the byte formats are grounded in BcdCodec. Setting the clock never keys the radio, so
    /// it is allowed even under Receive-Only. This is the fix for a radio whose coin-cell
    /// backup battery is dead (it loses the clock at every power-off). localTime is the
    /// wall-clock LOCAL time to store; utcOffset is the operator's offset from UTC
    /// (e.g. −05:00 for US Eastern), stored so the radio's UTC readout is right too.
    public async Task SetClockAsync(DateTime localTime, TimeSpan utcOffset, CancellationToken ct = default)
    {
        await _transport.WriteAsync(
            _builder.SetTimeSetItem(_clockItems.Hi, _clockItems.DateLo,
                BcdCodec.EncodeDate(localTime.Year, localTime.Month, localTime.Day)), ct);
        await _transport.WriteAsync(
            _builder.SetTimeSetItem(_clockItems.Hi, _clockItems.TimeLo,
                BcdCodec.EncodeTime(localTime.Hour, localTime.Minute)), ct);
        await _transport.WriteAsync(
            _builder.SetTimeSetItem(_clockItems.Hi, _clockItems.UtcLo,
                BcdCodec.EncodeUtcOffset(utcOffset)), ct);
    }

    /// Transmit a CW message (command 17). The text is filtered to the radio's
    /// supported characters and capped at 30. No-op if nothing sendable remains.
    /// The radio must be in a CW mode for this to key.
    public Task SendCwMessageAsync(string text, CancellationToken ct = default)
    {
        if (TransmitInhibited) return Task.CompletedTask; // receive-only
        var frame = _builder.SendCwMessage(text);
        return frame is null ? Task.CompletedTask : _transport.WriteAsync(frame, ct);
    }

    /// Stop/abort an in-progress CW message transmission (command 17, FFh).
    public Task AbortCwAsync(CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.AbortCw(), ct);

    /// Transmit a recorded voice memory T1-T8 (command 28 00 01-08).
    public Task SendVoiceMemoryAsync(int slot, CancellationToken ct = default) =>
        TransmitInhibited ? Task.CompletedTask // receive-only
                          : _transport.WriteAsync(_builder.SendVoiceMemory(slot), ct);

    /// Stop voice TX memory transmission (command 28 00 00).
    public Task StopVoiceMemoryAsync(CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.StopVoiceMemory(), ct);

    /// Configure the radio for FT8 the way the front-panel "FT8 preset" does:
    /// USB-D (USB data mode) with the wide filter (FIL1), via CI-V command 26.
    /// The FT8 preset itself is not CI-V-accessible, so this replicates it. Like
    /// Icom's own preset it does NOT touch NB/NR/AGC — set those manually. WSJT-X
    /// still does the actual FT8 decode/encode.
    public async Task SetFt8ModeAsync(CancellationToken ct = default)
    {
        await _transport.WriteAsync(_builder.SetModeWithData(0x01 /* USB */, dataMode: true, filter: 0x01), ct);
        Mode = "USB-D";
        ModeChanged?.Invoke(this, Mode);
    }

    /// Read a single memory channel's frequency and mode by selecting it,
    /// then requesting frequency and mode reads while it's active.
    /// Returns null if no response arrives within the timeout (empty channel).
    public async Task<MemoryChannel?> ReadMemoryChannelAsync(int channelNumber, CancellationToken ct = default)
    {
        await _transport.WriteAsync(_builder.SelectMemoryChannel(channelNumber), ct);
        await Task.Delay(50, ct);

        _pendingFreqResponse = new TaskCompletionSource<long>();
        await _transport.WriteAsync(_builder.ReadFrequency(), ct);
        var (freqOk, capturedFreq) = await WaitWithTimeout(_pendingFreqResponse.Task, 500, ct);
        _pendingFreqResponse = null;

        if (!freqOk)
        {
            return null;
        }

        _pendingModeResponse = new TaskCompletionSource<string>();
        await _transport.WriteAsync(_builder.ReadMode(), ct);
        var (modeOk, capturedMode) = await WaitWithTimeout(_pendingModeResponse.Task, 500, ct);
        _pendingModeResponse = null;

        return new MemoryChannel(channelNumber, capturedFreq, modeOk ? capturedMode : "USB", string.Empty);
    }

    private static async Task<(bool success, T value)> WaitWithTimeout<T>(Task<T> task, int timeoutMs, CancellationToken ct)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var delayTask = Task.Delay(timeoutMs, timeoutCts.Token);
        var completed = await Task.WhenAny(task, delayTask);

        if (completed == task)
        {
            timeoutCts.Cancel();
            return (true, await task);
        }

        return (false, default!);
    }

    /// Read all channels 1-99, skipping any that don't respond (empty channels).
    /// Reports progress via the optional callback (channel number just completed, total).
    public async Task<List<MemoryChannel>> ReadAllMemoriesAsync(
        IProgress<(int current, int total)>? progress = null,
        CancellationToken ct = default)
    {
        var results = new List<MemoryChannel>();
        const int totalChannels = 99;

        for (int ch = 1; ch <= totalChannels; ch++)
        {
            ct.ThrowIfCancellationRequested();
            var channel = await ReadMemoryChannelAsync(ch, ct);
            if (channel != null)
            {
                results.Add(channel);
            }
            progress?.Report((ch, totalChannels));
        }

        return results;
    }

    /// Write a single memory channel: select it, then set frequency and mode.
    public async Task WriteMemoryChannelAsync(MemoryChannel channel, CancellationToken ct = default)
    {
        await _transport.WriteAsync(_builder.SelectMemoryChannel(channel.ChannelNumber), ct);
        await Task.Delay(50, ct);

        await SetFrequencyAsync(channel.FrequencyHz, ct);
        await Task.Delay(50, ct);

        await SetModeAsync(channel.Mode, ct);
        await Task.Delay(50, ct);

        // Repeater tone / tone squelch and split (FM repeater channels — e.g. an
        // ICS-205 import). The plan's TX tone is the repeater (PL) tone sent to
        // open the repeater (1B 00 / 16 42); its RX tone is tone squelch on
        // receive (1B 01 / 16 43). Each is written and enabled only when the
        // channel actually carries it, so plain simplex/HF channels (no tone, no
        // split) send nothing extra and the radio's FM-only tone functions are
        // never poked on an SSB/CW channel. Behavior on real hardware (that these
        // live edits persist into the selected memory) is pending confirmation on
        // a real IC-705 — the same verification gate as the frequency/mode write
        // above; see CLAUDE.md "ICS-205 IMPORT".
        if (channel.TxToneHz is > 0)
        {
            await _transport.WriteAsync(_builder.SetRepeaterToneFrequency(channel.TxToneHz.Value), ct);
            await Task.Delay(50, ct);
            await _transport.WriteAsync(_builder.SetRepeaterTone(true), ct);
            await Task.Delay(50, ct);
        }

        if (channel.RxToneHz is > 0)
        {
            await _transport.WriteAsync(_builder.SetToneSquelchFrequency(channel.RxToneHz.Value), ct);
            await Task.Delay(50, ct);
            await _transport.WriteAsync(_builder.SetToneSquelch(true), ct);
            await Task.Delay(50, ct);
        }

        // Split (repeater offset). The ICS-205 plan carries an explicit transmit
        // frequency, so a split with an independent TX frequency is the general
        // representation — it covers standard ± offsets and odd splits alike.
        if (channel.HasSplit)
        {
            await _transport.WriteAsync(_builder.SetSplit(true), ct);
            await Task.Delay(50, ct);
            await _transport.WriteAsync(_builder.SetUnselectedVfoFrequency(channel.TxFrequencyHz!.Value), ct);
            await Task.Delay(50, ct);
        }
    }

    public async Task SetModeAsync(string mode, CancellationToken ct = default)
    {
        byte modeCode = StringToModeCode(mode);
        var frame = _builder.SetMode(modeCode);
        Hold(CivCommands.ReadMode);
        await _transport.WriteAsync(frame, ct);
        Mode = mode;
        ModeChanged?.Invoke(this, mode);
    }

    /// Switches the IF filter (FIL1/FIL2/FIL3) without changing mode. The 7300's
    /// CI-V has no filter-only command — command 06 ("set mode") always carries
    /// mode + filter together — so this just resends the CURRENT mode with a
    /// different filter number, the same frame SetModeAsync/SetFt8ModeAsync build.
    /// filterNumber is 1, 2, or 3, matching the radio's own FIL1/FIL2/FIL3 menu
    /// widths (whatever the operator configured each one to there).
    public async Task SetFilterAsync(byte filterNumber, CancellationToken ct = default)
    {
        byte modeCode = StringToModeCode(Mode);
        var frame = _builder.SetMode(modeCode, filterNumber);
        Hold(CivCommands.ReadMode);
        await _transport.WriteAsync(frame, ct);
        ApplyFilterNumber(filterNumber);
    }

    /// Which 1A 03 width table a mode uses ("USB-D" and other data modes are SSB).
    public static FilterWidthKind FilterWidthKindFor(string? mode)
    {
        var m = (mode ?? "").Trim().ToUpperInvariant();
        if (m.EndsWith("-D")) m = m[..^2];
        return m switch
        {
            "LSB" or "USB" or "CW" or "CW-R" => FilterWidthKind.SsbCw,
            "RTTY" or "RTTY-R" => FilterWidthKind.Rtty,
            "AM" => FilterWidthKind.Am,
            _ => FilterWidthKind.None,
        };
    }

    /// The width table for the current mode.
    public FilterWidthKind CurrentFilterWidthKind => FilterWidthKindFor(Mode);

    /// Set the width of the selected IF filter (FIL1/2/3) to the nearest width the current mode
    /// offers (command 1A 03). Does nothing in FM, WFM or DV, which have no width. Receive-side
    /// only: it never keys the radio.
    public async Task SetFilterWidthAsync(int widthHz, CancellationToken ct = default)
    {
        var kind = CurrentFilterWidthKind;
        int index = FilterWidth.HzToIndex(widthHz, kind);
        if (index < 0) return;
        Hold(CivCommands.MemorySetMenu, CivCommands.FilterWidthSub);
        await _transport.WriteAsync(_builder.SetFilterWidth(index), ct);
        FilterWidthHz = FilterWidth.IndexToHz(index, kind);
        FilterWidthChanged?.Invoke(this, FilterWidthHz);
    }

    /// Ask the radio for the selected filter's width; the reply arrives through ApplyFrame
    /// and raises <see cref="FilterWidthChanged"/>. Skipped in modes without a width.
    public Task ReadFilterWidthAsync(CancellationToken ct = default) =>
        CurrentFilterWidthKind == FilterWidthKind.None
            ? Task.CompletedTask
            : _transport.WriteAsync(_builder.ReadFilterWidth(), ct);

    // ── D-STAR / DV (IC-705) ────────────────────────────────────────────────────
    // Writing a call sign / message updates the cached state optimistically (the UI
    // reflects what was set); reads of received data arrive through ApplyFrame and
    // raise the DvRx* events. None of these KEY the radio.

    /// Set the DV MY call sign and 4-char note (command 1F 00).
    public async Task SetDvMyCallAsync(string call, string note, CancellationToken ct = default)
    {
        await _transport.WriteAsync(_builder.SetDvMyCall(call, note), ct);
        DvMyCall = call ?? "";
        DvMyNote = note ?? "";
    }

    /// Set the DV TX call signs UR / R1 / R2 (command 1F 01). For a simplex DV call,
    /// use UR="CQCQCQ" with R1/R2 blank.
    public async Task SetDvTxCallsAsync(string ur, string rpt1, string rpt2, CancellationToken ct = default)
    {
        await _transport.WriteAsync(_builder.SetDvTxCalls(ur, rpt1, rpt2), ct);
        DvUrCall = ur ?? "";
        DvRpt1 = rpt1 ?? "";
        DvRpt2 = rpt2 ?? "";
    }

    /// Set the DV TX message, up to 20 characters (command 1F 02).
    public async Task SetDvTxMessageAsync(string message, CancellationToken ct = default)
    {
        await _transport.WriteAsync(_builder.SetDvTxMessage(message), ct);
        DvTxMessage = message ?? "";
    }

    /// Ask the radio for the last received DV call signs (command 20 00 01). The reply
    /// arrives via ApplyFrame and raises DvRxCallReceived.
    public Task ReadDvRxCallAsync(CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.ReadDvRxCall(), ct);

    /// Ask the radio for the last received DV message (command 20 01 01).
    public Task ReadDvRxMessageAsync(CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.ReadDvRxMessage(), ct);

    /// Turn the radio's automatic DV-RX-call output on or off (command 20 00 00). When
    /// on, received call signs/messages push to us without polling.
    public Task SetAutoDvRxCallAsync(bool on, CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.SetAutoDvRxCall(on), ct);

    /// Ask the radio for its own GPS position (command 23 00). The reply arrives via
    /// ApplyFrame and raises MyPositionReceived.
    public Task ReadMyPositionAsync(CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.ReadMyPosition(), ct);

    /// Ask the radio for the last received D-PRS Position record (command 20 03 01 00).
    /// The reply arrives via ApplyFrame and raises DPrsStationReceived.
    public Task ReadDvRxPositionAsync(CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.ReadDvRxPosition(), ct);

    /// Ask the radio whether it is on external power or its battery pack (command 1A 0B,
    /// chiefly the IC-705). The reply arrives via ApplyFrame and raises PowerSourceChanged.
    public Task ReadPowerSourceAsync(CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.ReadPowerSource(), ct);

    // ── D-PRS transmit setup (command 1A 05 02 xx, IC-705) ───────────────────────
    // These configure D-PRS beaconing; they do not key the radio themselves. The one
    // exception is enabling GPS TX Mode, which lets the radio beacon on its own
    // schedule — that is gated by TransmitInhibited so Receive-Only genuinely means it.

    /// Set GPS Select (00=OFF, 01=ON/internal GPS, 02=Manual). Use CivCommands.GpsSelect*.
    public Task SetGpsSelectAsync(byte value, CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.SetGpsSelect(value), ct);

    /// Set GPS TX Mode (00=OFF, 01=D-PRS, 02=NMEA). Enabling a non-OFF mode means the
    /// radio will transmit position beacons on its own schedule, so it is refused while
    /// TransmitInhibited is set; turning it OFF is always allowed. Returns false if refused.
    public async Task<bool> SetGpsTxModeAsync(byte value, CancellationToken ct = default)
    {
        if (value != CivCommands.GpsTxOff && TransmitInhibited) return false; // receive-only
        await _transport.WriteAsync(_builder.SetGpsTxMode(value), ct);
        return true;
    }

    /// Write the radio's manually-entered position (1A 05 0286). Does not key the radio;
    /// it only beacons this when GPS Select is set to Manual and GPS TX Mode is on.
    public Task SetManualPositionAsync(double latitude, double longitude, double? altitudeMeters = null,
                                       CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.SetManualPosition(latitude, longitude, altitudeMeters), ct);

    /// Set the D-PRS symbol (writes Symbol No.1 and selects it). A symbol is 2 ASCII
    /// characters, e.g. "/>" (car), "/-" (house), "/[" (person).
    public async Task SetDPrsSymbolAsync(string symbol, CancellationToken ct = default)
    {
        await _transport.WriteAsync(_builder.SetDPrsSymbolNo1(symbol), ct);
        await _transport.WriteAsync(_builder.SelectDPrsSymbol(0x00), ct);
    }

    /// Set the D-PRS SSID code (1A 05 0295). Use CivCommands or the UI mapping.
    public Task SetDPrsSsidAsync(byte code, CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.SetDPrsSsid(code), ct);

    /// Set the D-PRS comment (writes Comment No.1 and selects it), up to 43 characters.
    public async Task SetDPrsCommentAsync(string comment, CancellationToken ct = default)
    {
        await _transport.WriteAsync(_builder.SetDPrsCommentNo1(comment), ct);
        await _transport.WriteAsync(_builder.SelectDPrsComment(0x00), ct);
    }

    // ── Radio controls: levels (command 14), functions (command 16), attenuator ──
    // Setting a value updates the cached state optimistically and raises the change
    // event (same pattern as SetFrequencyAsync); a later read reply reconfirms it.
    // None of these KEY the radio, so no TransmitInhibited guard is needed.

    /// Set a level (AF/RF/SQL/power/mic/NR/NB/comp/CW pitch/etc.) to a raw 0-255
    /// value. Use the CivCommands.* level sub-command constants (AfGain, RfGain …).
    public async Task SetLevelAsync(byte sub, int raw, CancellationToken ct = default)
    {
        if (raw < 0) raw = 0;
        if (raw > 255) raw = 255;
        Hold(CivCommands.SetReadLevel, sub);
        await _transport.WriteAsync(_builder.SetLevel(sub, raw), ct);
        _levels[sub] = raw;
        LevelChanged?.Invoke(this, (sub, raw));
    }

    /// Request the current value of a level; the reply updates Levels and raises
    /// LevelChanged through the normal parse path.
    public Task ReadLevelAsync(byte sub, CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.ReadLevel(sub), ct);

    /// Write a SET-menu item (command 1A 05) by its (item hi, item lo) number. The value
    /// bytes are already in the item's own format (the RadioMenuCatalog encodes them);
    /// caches the value and raises SetItemChanged. None of the SET items key the radio.
    public async Task SetSetItemAsync(byte hi, byte lo, byte[] value, CancellationToken ct = default)
    {
        await _transport.WriteAsync(_builder.SetMenuItem(hi, lo, value), ct);
        _setItems[(hi, lo)] = value;
        SetItemChanged?.Invoke(this, (hi, lo, value));
    }

    /// Request a SET-menu item's current value; the reply updates SetItems and raises
    /// SetItemChanged through the normal parse path.
    public Task ReadSetItemAsync(byte hi, byte lo, CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.ReadMenuItem(hi, lo), ct);

    /// Set a stepped function (preamp 0/1/2, AGC 1/2/3, break-in 0/1/2).
    public async Task SetFunctionAsync(byte sub, byte value, CancellationToken ct = default)
    {
        Hold(CivCommands.SetReadFunction, sub);
        await _transport.WriteAsync(_builder.SetFunction(sub, value), ct);
        _functions[sub] = value;
        FunctionChanged?.Invoke(this, (sub, value));
    }

    /// Set a simple on/off function (NB, NR, auto-notch, comp, VOX, TPF, dial lock …).
    public Task SetFunctionAsync(byte sub, bool on, CancellationToken ct = default) =>
        SetFunctionAsync(sub, on ? CivCommands.FuncOn : CivCommands.FuncOff, ct);

    /// Request the current value of a function; the reply updates Functions and
    /// raises FunctionChanged.
    public Task ReadFunctionAsync(byte sub, CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.ReadFunction(sub), ct);

    /// Turn the attenuator on (20 dB) or off.
    public async Task SetAttenuatorAsync(bool on, CancellationToken ct = default)
    {
        Hold(CivCommands.Attenuator);
        await _transport.WriteAsync(_builder.SetAttenuator(on), ct);
        AttenuatorOn = on;
        AttenuatorChanged?.Invoke(this, on);
    }

    /// Request the current attenuator setting; the reply updates AttenuatorOn.
    public Task ReadAttenuatorAsync(CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.ReadAttenuator(), ct);

    /// Turn split on or off (command 0F): transmit on the unselected VFO. State is
    /// set at once, then confirmed by the state sync's split read (0F).
    public async Task SetSplitAsync(bool on, CancellationToken ct = default)
    {
        Hold(CivCommands.SplitControl);
        await _transport.WriteAsync(_builder.SetSplit(on), ct);
        SplitOn = on;
        SplitChanged?.Invoke(this, on);
        // When split turns on, read the transmit (unselected) VFO frequency right away so
        // the split readout appears without waiting for the next poll; the poll keeps it live.
        if (on) await _transport.WriteAsync(_builder.ReadUnselectedVfoFrequency(), ct);
    }

    /// Read the UNSELECTED VFO's frequency (command 25 01) — the split transmit frequency.
    public Task ReadUnselectedVfoFrequencyAsync(CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.ReadUnselectedVfoFrequency(), ct);

    /// Set the UNSELECTED VFO's frequency (command 25 01) — the split TRANSMIT frequency —
    /// directly, so the operator can type a transmit frequency without hopping VFOs. After
    /// writing, read it back so the split readout reflects what the radio actually stored.
    /// Never keys the radio (this only sets a frequency; split must be enabled separately).
    public async Task SetUnselectedVfoFrequencyAsync(long hz, CancellationToken ct = default)
    {
        await _transport.WriteAsync(_builder.SetUnselectedVfoFrequency(hz), ct);
        await _transport.WriteAsync(_builder.ReadUnselectedVfoFrequency(), ct);
    }

    /// Set the FM duplex (repeater) direction: simplex, DUP- or DUP+ (command 0F 10/11/12).
    /// Fire-and-forget (no plain duplex-read is polled); the radio applies the offset amount
    /// from its own per-band repeater-offset setting. Never keys the radio.
    /// IC-705 only: the IC-7300 and IC-7300MK2 have no duplex (their 0F knows only split
    /// OFF/ON), so on those radios this sends nothing (see <see cref="HasDuplex"/>).
    public Task SetDuplexAsync(DuplexMode mode, CancellationToken ct = default) =>
        !HasDuplex ? Task.CompletedTask : _transport.WriteAsync(_builder.SetDuplex(mode switch
        {
            DuplexMode.Minus => CivCommands.DuplexMinus,
            DuplexMode.Plus => CivCommands.DuplexPlus,
            _ => CivCommands.DuplexSimplex,
        }), ct);

    // ── RIT / delta-TX (command 21) ──────────────────────────────────────────

    /// Set the RIT / delta-TX offset frequency in Hz (±9999; command 21 00). The
    /// one offset serves both RIT and delta-TX. State is updated optimistically and
    /// also confirmed by the radio's reply through ApplyFrame.
    public async Task SetRitOffsetAsync(int offsetHz, CancellationToken ct = default)
    {
        int clamped = Math.Clamp(offsetHz, -9999, 9999);
        Hold(CivCommands.RitDeltaTx);
        await _transport.WriteAsync(_builder.SetRitFrequency(clamped), ct);
        RitOffsetHz = clamped;
        RitOffsetChanged?.Invoke(this, clamped);
    }

    /// Turn RIT (receiver incremental tuning) on or off (command 21 01).
    public async Task SetRitAsync(bool on, CancellationToken ct = default)
    {
        Hold(CivCommands.RitDeltaTx);
        await _transport.WriteAsync(_builder.SetRit(on), ct);
        RitOn = on;
        RitChanged?.Invoke(this, on);
    }

    /// Turn delta-TX (transmit frequency offset) on or off (command 21 02).
    public async Task SetDeltaTxAsync(bool on, CancellationToken ct = default)
    {
        Hold(CivCommands.RitDeltaTx);
        await _transport.WriteAsync(_builder.SetDeltaTx(on), ct);
        DeltaTxOn = on;
        DeltaTxChanged?.Invoke(this, on);
    }

    /// Request the current RIT offset, RIT on/off and delta-TX on/off; the replies
    /// update the state and raise the change events through ApplyFrame.
    public async Task RefreshRitAsync(CancellationToken ct = default)
    {
        await _transport.WriteAsync(_builder.ReadRitFrequency(), ct);
        await _transport.WriteAsync(_builder.ReadRit(), ct);
        await _transport.WriteAsync(_builder.ReadDeltaTx(), ct);
    }

    // ── VFO A/B (command 07) ─────────────────────────────────────────────────
    // Write-only on all three radios: none has a "which VFO is active" read, so the
    // program remembers only its own choice (SelectedVfo; see TransceiverStateSync.cs).

    /// Switch to VFO mode and select VFO A (command 07 00).
    public async Task SelectVfoAAsync(CancellationToken ct = default)
    {
        await _transport.WriteAsync(_builder.SelectVfoA(), ct);
        ForgetFmSettingsRead();
        NoteVfoChangedByProgram();
        SetSelectedVfo(SelectedVfo.A);
    }

    /// Switch to VFO mode and select VFO B (command 07 01).
    public async Task SelectVfoBAsync(CancellationToken ct = default)
    {
        await _transport.WriteAsync(_builder.SelectVfoB(), ct);
        ForgetFmSettingsRead();
        NoteVfoChangedByProgram();
        SetSelectedVfo(SelectedVfo.B);
    }

    /// Equalize the VFOs: copy the selected VFO to the other (A=B; command 07 A0).
    public Task EqualizeVfosAsync(CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.CopyVfoAToB(), ct);

    /// Exchange VFO A and VFO B (command 07 B0).
    public async Task SwapVfosAsync(CancellationToken ct = default)
    {
        await _transport.WriteAsync(_builder.SwapVfo(), ct);
        NoteVfoChangedByProgram();
        ForgetFmSettingsRead();   // the VFO in use now holds the other one's settings
    }

    // ── Antenna tuner (command 1C 01) ────────────────────────────────────────

    /// Switch the internal antenna tuner into or out of line (command 1C 01 00/01).
    /// This does not transmit, so it is allowed even in Receive-Only.
    public async Task SetTunerAsync(bool on, CancellationToken ct = default)
    {
        Hold(CivCommands.PttTunerStatus);
        await _transport.WriteAsync(_builder.SetTuner(on), ct);
        TunerOn = on;
        TunerChanged?.Invoke(this, on);
    }

    /// Start a tuning cycle (command 1C 01 02). The radio emits brief RF to match,
    /// so this is gated by the Receive-Only guard: it returns false and does nothing
    /// when TransmitInhibited is set. On success the tuner is switched on.
    public async Task<bool> StartTuningAsync(CancellationToken ct = default)
    {
        if (TransmitInhibited) return false; // tuning keys the radio
        await _transport.WriteAsync(_builder.StartTuning(), ct);
        TunerOn = true;
        TunerChanged?.Invoke(this, true);
        return true;
    }

    /// Request the antenna-tuner status; the reply updates TunerOn via ApplyFrame.
    public Task ReadTunerAsync(CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.ReadTuner(), ct);

    // ── Scan (command 0E) ────────────────────────────────────────────────────
    // Receive-only tuning across frequencies/memories; these never key the radio.

    /// Start a scan (command 0E 01): a programmed scan in VFO mode, a memory scan in
    /// Memory mode.
    public Task StartScanAsync(CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.StartScan(), ct);

    /// Stop the current scan (command 0E 00).
    public Task StopScanAsync(CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.StopScan(), ct);

    /// Select the ∂F scan span then start a ∂F scan (command 0E Ax then 0E 03): sweeps
    /// ±span around the current operating frequency. Receive-only; never keys.
    public async Task StartDeltaFScanAsync(int spanIndex, CancellationToken ct = default)
    {
        await _transport.WriteAsync(_builder.SetDeltaFScanSpan(spanIndex), ct);
        await _transport.WriteAsync(_builder.StartDeltaFScan(), ct);
    }

    // ── Band-stacking registers (command 1A 01) ──────────────────────────────

    /// Raised when a band-stacking register's contents arrive (after ReadBandStackingAsync).
    public event EventHandler<BandStackingRegister>? BandStackingReceived;

    /// Request a band-stacking register's stored frequency/mode (command 1A 01 &lt;band&gt;
    /// &lt;register&gt;). The reply is parsed in ApplyFrame and delivered via BandStackingReceived.
    public Task ReadBandStackingAsync(byte band, byte register, CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.ReadBandStacking(band, register), ct);

    // ── Scope Fixed-mode edges (command 27 1E) ───────────────────────────────

    /// Set one Fixed-mode scope edge pair (lower/higher), then make that edge the active
    /// one (command 27 1E to store, 27 16 to select). The range code is derived from the
    /// lower edge frequency for this radio model. Scope config only — never keys.
    /// Returns false if the lower frequency is outside every scope range for this radio.
    public async Task<bool> SetScopeFixedEdgesAsync(byte edge, long lowerHz, long higherHz, CancellationToken ct = default)
    {
        if (edge < 1) edge = 1;
        if (edge > 4) edge = 4;
        byte range = CivFrameBuilder.ScopeEdgeRangeCode(lowerHz, Model == RadioModel.IC705);
        if (range == 0) return false;
        await _transport.WriteAsync(_builder.SetScopeFixedEdges(range, edge, lowerHz, higherHz), ct);
        await _transport.WriteAsync(_builder.SetFixedEdgeNumber(edge), ct);
        return true;
    }

    /// Set the repeater (TX) CTCSS tone frequency in Hz, e.g. 88.5 (command 1B 00).
    /// FM repeater work; pair with the Tone function toggle (16 42) to use it.
    public async Task SetRepeaterToneFrequencyAsync(double toneHz, CancellationToken ct = default)
    {
        await _transport.WriteAsync(_builder.SetRepeaterToneFrequency(toneHz), ct);
        NoteToneSent(repeater: true, toneHz);
    }

    /// Set the tone-squelch (RX) CTCSS frequency in Hz (command 1B 01). Pair with the
    /// TSQL function toggle (16 43) to use it.
    public async Task SetToneSquelchFrequencyAsync(double toneHz, CancellationToken ct = default)
    {
        await _transport.WriteAsync(_builder.SetToneSquelchFrequency(toneHz), ct);
        NoteToneSent(repeater: false, toneHz);
    }

    /// Set the DTCS (digital tone squelch) code and TX/RX polarity (command 1B 02). Pair
    /// with the DTCS function toggle (16 4B) to use it. Code is 3 octal digits (each 0..7).
    public Task SetDtcsCodeAsync(string code, bool txReverse, bool rxReverse, CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.SetDtcsCode(code, txReverse, rxReverse), ct);

    /// The levels (command 14) the panel shows; read at connect and by the state sync.
    internal static readonly byte[] ControlLevelSubs =
        {
            CivCommands.AfGain, CivCommands.RfGain, CivCommands.SqlLevel, CivCommands.NrLevel,
            CivCommands.CwPitch, CivCommands.RfPower, CivCommands.MicGain, CivCommands.CwSpeed,
            CivCommands.CompLevel, CivCommands.BreakInDelay, CivCommands.NbLevel,
            CivCommands.MonitorLevel, CivCommands.VoxGain, CivCommands.AntiVoxGain,
            CivCommands.NotchPosition, CivCommands.PbtInner, CivCommands.PbtOuter,
            CivCommands.BacklightLevel,
        };

    /// The functions (command 16) the panel shows; read at connect and by the state sync.
    internal static readonly byte[] ControlFunctionSubs =
        {
            CivCommands.FuncPreamp, CivCommands.FuncAgc, CivCommands.FuncNoiseBlanker,
            CivCommands.FuncNoiseReduct, CivCommands.FuncAutoNotch, CivCommands.FuncCompressor,
            CivCommands.FuncMonitor, CivCommands.FuncVox, CivCommands.FuncBreakIn,
            CivCommands.FuncManualNotch, CivCommands.FuncTwinPeak, CivCommands.FuncDialLock,
            CivCommands.FuncRepeaterTone, CivCommands.FuncToneSquelch, CivCommands.FuncDtcs,
            CivCommands.FuncFilterShape, CivCommands.FuncManualNotchWidth,
            CivCommands.FuncSsbTxBandwidth,
        };

    /// Read the common control set (the levels and functions the panel shows) so the
    /// UI can populate on connect and reflect the radio's real state. Reads are spaced
    /// slightly so the CI-V bus isn't flooded; replies arrive asynchronously and fill
    /// Levels/Functions via the parse path. Errors are swallowed (never crash a caller).
    public async Task RefreshControlsAsync(CancellationToken ct = default)
    {
        var levelSubs = ControlLevelSubs;
        var funcSubs = ControlFunctionSubs;

        try
        {
            foreach (var s in levelSubs) { await ReadLevelAsync(s, ct); await Task.Delay(20, ct); }
            foreach (var s in funcSubs) { await ReadFunctionAsync(s, ct); await Task.Delay(20, ct); }
            await ReadAttenuatorAsync(ct);
            await Task.Delay(20, ct);
            await RefreshRitAsync(ct);
            await Task.Delay(20, ct);
            await ReadTunerAsync(ct);
            await Task.Delay(20, ct);
            await RefreshExtraControlsAsync(ct);
            await ReadFilterWidthAsync(ct);
        }
        catch (OperationCanceledException) { throw; }
        catch { /* never crash the caller on a transient control-read error */ }
    }

    private static byte StringToModeCode(string mode) => mode switch
    {
        "LSB" => 0x00,
        "USB" => 0x01,
        "AM" => 0x02,
        "CW" => 0x03,
        "RTTY" => 0x04,
        "FM" => 0x05,
        "CW-R" => 0x07,
        "RTTY-R" => 0x08,
        "DV" => 0x17,
        _ => 0x01
    };

    private static string ModeCodeToString(byte code) => code switch
    {
        0x00 => "LSB",
        0x01 => "USB",
        0x02 => "AM",
        0x03 => "CW",
        0x04 => "RTTY",
        0x05 => "FM",
        0x07 => "CW-R",
        0x08 => "RTTY-R",
        0x17 => "DV",
        _ => "UNKNOWN"
    };

    /// Start a background loop that polls the meters at the given interval —
    /// all six by default, or just Po + SWR (<see cref="MeterPollSet.Tune"/>).
    public void StartPolling(TimeSpan interval, MeterPollSet set = MeterPollSet.All)
    {
        StopPolling();
        PollInterval = interval;
        PollSet = set;
        _pollCts = new CancellationTokenSource();
        var token = _pollCts.Token;
        _pollTask = Task.Run(() => PollLoopAsync(interval, set, token));
    }

    /// Switch the background poll to the fast Po + SWR set at the given interval
    /// (the Tune window uses 100 ms — about ten SWR readings a second). Disposing
    /// the result puts the previous poll back (or stops polling if none was
    /// running) — unless something else restarted the poll meanwhile (for example
    /// a reconnect), in which case it is left alone.
    public IDisposable BeginTunePolling(TimeSpan interval)
    {
        bool wasPolling = IsPolling;
        var previousInterval = PollInterval;
        var previousSet = PollSet;
        StartPolling(interval, MeterPollSet.Tune);
        var mine = _pollCts;
        return new RestoreAction(() =>
        {
            if (!ReferenceEquals(_pollCts, mine)) return; // someone else owns the poll now
            if (wasPolling) StartPolling(previousInterval, previousSet);
            else StopPolling();
        });
    }

    private sealed class RestoreAction(Action restore) : IDisposable
    {
        private Action? _restore = restore;
        public void Dispose() => Interlocked.Exchange(ref _restore, null)?.Invoke();
    }

    /// Ask the radio for Po and SWR right now and wait for the SWR reply. Returns
    /// null if no reply arrives within the timeout. Used by the SWR sweep, which
    /// needs a reading taken AFTER it keys at each step.
    public async Task<SwrReading?> ReadSwrNowAsync(int timeoutMs = 500, CancellationToken ct = default)
    {
        var tcs = new TaskCompletionSource<SwrReading>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pendingSwr = tcs;
        try
        {
            await _transport.WriteAsync(_builder.ReadPower(), ct);
            await _transport.WriteAsync(_builder.ReadSwr(), ct);
            var (ok, reading) = await WaitWithTimeout(tcs.Task, timeoutMs, ct);
            return ok ? reading : null;
        }
        finally
        {
            Interlocked.CompareExchange(ref _pendingSwr, null, tcs);
        }
    }

    /// Read a level (14 xx) and wait for the reply. Returns the raw 0-255 value,
    /// or null if the radio did not answer within the timeout.
    public async Task<int?> QueryLevelAsync(byte sub, int timeoutMs = 500, CancellationToken ct = default)
    {
        var tcs = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnLevel(object? _, (byte Sub, int Raw) e)
        {
            if (e.Sub == sub) tcs.TrySetResult(e.Raw);
        }
        LevelChanged += OnLevel;
        try
        {
            await ReadLevelAsync(sub, ct);
            var (ok, raw) = await WaitWithTimeout(tcs.Task, timeoutMs, ct);
            return ok ? raw : null;
        }
        finally
        {
            LevelChanged -= OnLevel;
        }
    }

    /// Read the selected VFO's mode, data-mode flag and filter (CI-V 26 00 — the
    /// same command <see cref="SetFt8ModeAsync"/> writes). If the radio does not
    /// answer 26 00, falls back to the plain mode read (04), reporting DataMode
    /// false and filter 1. Returns null if neither answers.
    public async Task<OperatingModeState?> QueryModeStateAsync(int timeoutMs = 500, CancellationToken ct = default)
    {
        var tcs = new TaskCompletionSource<OperatingModeState>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pendingModeState = tcs;
        try
        {
            await _transport.WriteAsync(_builder.ReadSelectedModeWithData(), ct);
            var (ok, state) = await WaitWithTimeout(tcs.Task, timeoutMs, ct);
            if (ok) return state;
        }
        finally
        {
            Interlocked.CompareExchange(ref _pendingModeState, null, tcs);
        }

        var modeTcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pendingModeResponse = modeTcs;
        try
        {
            await _transport.WriteAsync(_builder.ReadMode(), ct);
            var (modeOk, mode) = await WaitWithTimeout(modeTcs.Task, timeoutMs, ct);
            return modeOk ? new OperatingModeState(StringToModeCode(mode), false, 0x01, false) : null;
        }
        finally
        {
            Interlocked.CompareExchange(ref _pendingModeResponse, null, modeTcs);
        }
    }

    /// Put back a mode captured by <see cref="QueryModeStateAsync"/>: through 26 00
    /// (mode + data + filter) when that is how it was read, else the plain mode set.
    public async Task RestoreModeStateAsync(OperatingModeState state, CancellationToken ct = default)
    {
        if (state.FromCommand26)
        {
            await _transport.WriteAsync(_builder.SetModeWithData(state.ModeCode, state.DataMode, state.Filter), ct);
            Mode = ModeCodeToString(state.ModeCode) + (state.DataMode ? "-D" : "");
            ModeChanged?.Invoke(this, Mode);
        }
        else
        {
            await SetModeAsync(ModeCodeToString(state.ModeCode), ct);
        }
    }

    public void StopPolling()
    {
        _pollCts?.Cancel();
        _pollCts?.Dispose();
        _pollCts = null;
    }

    /// Requests the radio's current frequency and mode; the replies update
    /// FrequencyHz / Mode through the normal parse path (and raise the change
    /// events). The meter poll intentionally does NOT read these, so a consumer
    /// that isn't otherwise driving frequency/mode reads — notably the headless
    /// web remote — calls this to keep the display current (and to reflect tuning
    /// done on the radio's own front panel).
    public async Task RefreshFrequencyAndModeAsync(CancellationToken ct = default)
    {
        await _transport.WriteAsync(_builder.ReadFrequency(), ct);
        await _transport.WriteAsync(_builder.ReadMode(), ct);
    }

    private async Task PollLoopAsync(TimeSpan interval, MeterPollSet set, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await PollOnceAsync(interval, set, ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                // Swallow transient poll errors (per CLAUDE.md: log, don't crash the loop).
            }

            try
            {
                await Task.Delay(interval, ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task PollOnceAsync(TimeSpan interval, MeterPollSet set, CancellationToken ct)
    {
        var cycle = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _meterCycleLastSub = set == MeterPollSet.Tune ? CivCommands.MeterSwr : CivCommands.MeterId;
        _meterCycle = cycle;

        if (set == MeterPollSet.Tune)
        {
            // Fast tune poll: Po first so it is fresh when the SWR reply arrives.
            await _transport.WriteAsync(_builder.ReadPower(), ct);
            await _transport.WriteAsync(_builder.ReadSwr(), ct);
        }
        else
        {
            await _transport.WriteAsync(_builder.ReadSMeter(), ct);
            await _transport.WriteAsync(_builder.ReadPower(), ct);
            await _transport.WriteAsync(_builder.ReadSwr(), ct);
            await _transport.WriteAsync(_builder.ReadAlc(), ct);
            await _transport.WriteAsync(_builder.ReadVoltage(), ct);
            await _transport.WriteAsync(_builder.ReadCurrent(), ct);
            // While split is on, keep the transmit (unselected) VFO frequency live for the
            // split readout. Costs one extra frame per poll only during split operation.
            if (SplitOn) await _transport.WriteAsync(_builder.ReadUnselectedVfoFrequency(), ct);
            // Squelch-open / tone-squelch-open / OVF lights, every other cycle.
            await WriteIndicatorReadsAsync(ct);
        }

        // Wait (briefly) for the cycle's last meter reply so the snapshot carries
        // THIS cycle's values, not the previous one's. Bounded so a radio that
        // stops answering never stalls the loop; a late reply still lands in the
        // properties and shows on the next cycle, as before.
        int waitMs = (int)Math.Clamp(interval.TotalMilliseconds, 50, 300);
        await WaitWithTimeout(cycle.Task, waitMs, ct);
        Interlocked.CompareExchange(ref _meterCycle, null, cycle);

        var snapshot = new MeterSnapshot(
            DateTimeOffset.UtcNow,
            FrequencyHz,
            Mode,
            SMeterDbm,
            SMeterS,
            RfPowerPercent,
            SwrRatio,
            AlcLevel,
            SupplyVoltage,
            CurrentDraw
        );
        MeterUpdated?.Invoke(this, snapshot);
    }
    /// Start the spectrum scope: turns it on, enables waveform output, sets
    /// the requested span, and begins a background loop requesting a new
    /// sweep at the given interval. CurrentSpanHz is updated so the UI can
    /// compute accurate frequency axis labels and click-to-tune positions.
    public async Task StartScopeAsync(TimeSpan sweepInterval, long spanHz = 50_000, CancellationToken ct = default)
    {
        StopScope();

        await _transport.WriteAsync(_builder.SetScopeOn(true), ct);
        await Task.Delay(50, ct);
        await _transport.WriteAsync(_builder.SetWaveformOutput(true), ct);
        await Task.Delay(50, ct);
        // spanHz is the full display width; the radio's 27 15 value is the ± half-span.
        await _transport.WriteAsync(_builder.SetScopeSpan(spanHz / 2), ct);
        await Task.Delay(50, ct);

        CurrentSpanHz = spanHz;
        // Seed the scope centre from the operating frequency so the Center-mode axis
        // is correct immediately; the first 27 00 header will confirm/replace it.
        ScopeCenterHz = FrequencyHz;
        // Read the current mode and reference level once so the UI reflects them.
        await _transport.WriteAsync(_builder.ReadScopeMode(), ct);
        await _transport.WriteAsync(_builder.ReadScopeRefLevel(), ct);
        IsScopeRunning = true;
        _scopeCts = new CancellationTokenSource();
        _scopeTask = Task.Run(() => ScopeLoopAsync(sweepInterval, _scopeCts.Token));
    }
    

    

    public void StopScope()
    {
        _scopeCts?.Cancel();
        _scopeCts?.Dispose();
        _scopeCts = null;
        IsScopeRunning = false;
    }

    /// Apply a scope geometry read from the 27 00 waveform header, updating the
    /// mode / centre / span / edge state and raising the relevant events only when
    /// something actually changed (so the UI relabels the axis without churn).
    private void ApplyScopeGeometry(ScopeGeometry geo)
    {
        bool modeChanged = geo.Mode != ScopeMode;
        bool geometryChanged = modeChanged
            || geo.CenterHz != ScopeCenterHz
            || geo.SpanHz != CurrentSpanHz
            || geo.LowerEdgeHz != ScopeLowerEdgeHz
            || geo.HigherEdgeHz != ScopeHigherEdgeHz;

        ScopeMode = geo.Mode;
        ScopeCenterHz = geo.CenterHz;
        ScopeLowerEdgeHz = geo.LowerEdgeHz;
        ScopeHigherEdgeHz = geo.HigherEdgeHz;
        if (geo.SpanHz > 0) CurrentSpanHz = geo.SpanHz;

        if (modeChanged) ScopeModeChanged?.Invoke(this, geo.Mode);
        if (geometryChanged) ScopeGeometryChanged?.Invoke(this, EventArgs.Empty);
    }

    /// Set the Center-mode scope span to a full display width in Hz (the radio's
    /// 27 15 value is the ± half-span, so this sends half). The value is snapped to
    /// the nearest supported step by the frame builder. Updates CurrentSpanHz.
    public async Task SetScopeSpanAsync(long fullWidthHz, CancellationToken ct = default)
    {
        await _transport.WriteAsync(_builder.SetScopeSpan(fullWidthHz / 2), ct);
        long snappedHalf = CivFrameBuilder.SnapScopeSpan(fullWidthHz / 2);
        long newFull = snappedHalf * 2;
        if (newFull > 0 && newFull != CurrentSpanHz)
        {
            CurrentSpanHz = newFull;
            SpanChanged?.Invoke(this, newFull);
            ScopeGeometryChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// Set the scope Center/Fixed display mode (command 27 14). Optimistic: updates
    /// ScopeMode immediately; the next waveform header confirms it.
    public async Task SetScopeModeAsync(ScopeDisplayMode mode, CancellationToken ct = default)
    {
        // SCROLL-C / SCROLL-F are IC-7300MK2 only (MK2 reference p.25): elsewhere fall back
        // to the plain Center / Fixed mode they scroll from.
        if (!HasScopeScroll && mode is ScopeDisplayMode.ScrollCenter or ScopeDisplayMode.ScrollFixed)
            mode = mode == ScopeDisplayMode.ScrollCenter ? ScopeDisplayMode.Center : ScopeDisplayMode.Fixed;
        await _transport.WriteAsync(_builder.SetScopeMode(mode), ct);
        if (mode != ScopeMode)
        {
            ScopeMode = mode;
            ScopeModeChanged?.Invoke(this, mode);
            ScopeGeometryChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// Read the scope Center/Fixed display mode (reply handled in ApplyFrame).
    public Task ReadScopeModeAsync(CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.ReadScopeMode(), ct);

    /// Set the scope reference level, in dB (-20.0 .. +20.0, 0.5 dB steps;
    /// command 27 19). Optimistic: updates ScopeRefLevelDb immediately.
    public async Task SetScopeRefLevelAsync(double db, CancellationToken ct = default)
    {
        await _transport.WriteAsync(_builder.SetScopeRefLevel(db), ct);
        double snapped = Math.Round(Math.Clamp(db, -20.0, 20.0) * 2.0, MidpointRounding.AwayFromZero) / 2.0;
        if (Math.Abs(snapped - ScopeRefLevelDb) > 0.001)
        {
            ScopeRefLevelDb = snapped;
            ScopeRefLevelChanged?.Invoke(this, snapped);
        }
    }

    /// Read the scope reference level (reply handled in ApplyFrame).
    public Task ReadScopeRefLevelAsync(CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.ReadScopeRefLevel(), ct);

    private async Task ScopeLoopAsync(TimeSpan interval, CancellationToken ct)
    {
        // Re-read the radio's span roughly once a second (not every sweep — it
        // changes rarely) so a front-panel span change stays reflected in the
        // app's axis labels. The reply is handled in ApplyFrame (27 15).
        double sweepSeconds = interval.TotalSeconds <= 0 ? 0.3 : interval.TotalSeconds;
        int spanEvery = Math.Max(1, (int)Math.Round(1.0 / sweepSeconds));
        int sweep = 0;

        while (!ct.IsCancellationRequested)
        {
            try
            {
                await _transport.WriteAsync(_builder.ReadWaveformData(), ct);
                if (sweep % spanEvery == 0)
                {
                    // Poll the Center/Fixed mode roughly once a second so a change made on
                    // the radio's own front panel stays reflected. Poll the Center-mode span
                    // only when actually in a Center mode — in Fixed mode the 27 15 value is
                    // meaningless for the display width (that comes from the 27 00 edges), so
                    // reading it back would only risk clobbering the correct Fixed-mode axis.
                    await _transport.WriteAsync(_builder.ReadScopeMode(), ct);
                    if (!IsScopeFixedMode)
                        await _transport.WriteAsync(_builder.ReadScopeSpan(), ct);
                }
                sweep++;
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                // Swallow transient scope read errors — same pattern as meter polling.
            }

            try
            {
                await Task.Delay(interval, ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    // Serializes access to the stateful frame parser. A transport may raise
    // DataReceived from more than one thread at once (the demo transport delivers
    // each reply on its own Task.Run; a future transport could too). The parser
    // keeps a running byte buffer across calls, so concurrent Feed() calls would
    // corrupt it — losing frames (the large ~500-byte scope waveform frames first,
    // since they are most likely to be split across an interleaved call), which
    // showed up as the spectrum scope freezing after a few seconds while the small
    // meter frames still got through. Collect frames under the lock, then apply
    // them outside it so event handlers never run while the lock is held.
    private readonly object _parserLock = new();

    private void OnDataReceived(object? sender, byte[] data)
    {
        List<CivFrame> frames;
        lock (_parserLock)
        {
            frames = _parser.Feed(data);
        }
        foreach (var frame in frames)
        {
            ApplyFrame(frame);
        }
    }

    private void ApplyFrame(CivFrame frame)
    {
        // Ignore frames the radio echoes back to us. On the IC-7300's CI-V bus
        // (including over USB) every byte the controller transmits is echoed;
        // an echoed *request* — e.g. our own ReadFrequency — carries the
        // controller address in the From field and has no data payload. Acting
        // on it re-applies stale state at best and, for an echoed ReadFrequency
        // (empty data), used to crash BcdCodec.DecodeFrequency with an
        // IndexOutOfRangeException that escaped the read loop and killed all
        // further reception. Genuine radio replies always come From the radio.
        if (frame.From == CivCommands.AddrController)
            return;

        // Split read reply (0F <data>; TransceiverStateSync.cs).
        if (ApplySplitReadFrame(frame))
            return;

        // Replies for the group-1 controls (TransceiverExtras.cs) are handled there.
        if (ApplyExtraFrame(frame))
            return;

        switch (frame.Command)
        {
            case CivCommands.ReadFrequency:
            case CivCommands.SetOutputFreq:
                // A frequency payload is 5 BCD bytes; guard against a short/
                // truncated frame so a malformed reply can never crash the loop.
                if (frame.Data.Length >= 5)
                {
                    var hz = BcdCodec.DecodeFrequency(frame.Data);
                    // A read reply (03) that crosses a frequency the program just set is old
                    // news; the radio's own report of a change (00) is always taken.
                    if (frame.Command == CivCommands.SetOutputFreq || !IsHeld(CivCommands.ReadFrequency))
                    {
                        if (hz != FrequencyHz) ForgetFmSettingsRead();
                        FrequencyHz = hz;
                        FrequencyChanged?.Invoke(this, FrequencyHz);
                    }
                    _pendingFreqResponse?.TrySetResult(hz);
                }
                break;

            // Unselected (split transmit) VFO frequency reply: 25 01 <freq×5>. 0x25 is not
            // in the parser's sub-command set, so the sub byte is Data[0] and freq is Data[1..6].
            case CivCommands.UnselVfoFreq
                 when frame.Data.Length >= 6 && frame.Data[0] == CivCommands.VfoUnselected:
                UnselectedVfoFrequencyHz = BcdCodec.DecodeFrequency(frame.Data.AsSpan(1, 5));
                UnselectedVfoFrequencyChanged?.Invoke(this, UnselectedVfoFrequencyHz);
                CheckVfoExchange();
                break;

            case CivCommands.ReadMode:
            case CivCommands.SetOutputMode:
                if (frame.Data.Length > 0)
                {
                    var mode = ModeCodeToString(frame.Data[0]);
                    if (frame.Command == CivCommands.SetOutputMode || !IsHeld(CivCommands.ReadMode))
                    {
                        Mode = mode;
                        ModeChanged?.Invoke(this, Mode);
                        // 04 / 01 carry the filter (1-3) after the mode byte.
                        if (frame.Data.Length > 1) ApplyFilterNumber(frame.Data[1]);
                    }
                    _pendingModeResponse?.TrySetResult(mode);
                }
                break;

            case CivCommands.ReadMeter when frame.SubCommand == CivCommands.MeterSMeter:
                (SMeterS, SMeterDbm) = MeterDecoder.DecodeSMeter(frame.Data);
                break;

            case CivCommands.ReadMeter when frame.SubCommand == CivCommands.MeterPower:
                RfPowerPercent = MeterDecoder.DecodePower(frame.Data);
                break;

            case CivCommands.ReadMeter when frame.SubCommand == CivCommands.MeterSwr:
            {
                SwrRatio = MeterDecoder.DecodeSwr(frame.Data);
                var reading = new SwrReading(DateTimeOffset.UtcNow, FrequencyHz, SwrRatio, RfPowerPercent, PttActive);
                SwrMeasured?.Invoke(this, reading);
                _pendingSwr?.TrySetResult(reading);
                if (_meterCycleLastSub == CivCommands.MeterSwr) _meterCycle?.TrySetResult(true);
                break;
            }

            case CivCommands.ReadMeter when frame.SubCommand == CivCommands.MeterAlc:
                AlcLevel = MeterDecoder.DecodeAlc(frame.Data);
                break;

            case CivCommands.ReadMeter when frame.SubCommand == CivCommands.MeterVd:
                SupplyVoltage = MeterDecoder.DecodeVoltage(frame.Data, _meterProfile);
                break;

            case CivCommands.ReadMeter when frame.SubCommand == CivCommands.MeterId:
                CurrentDraw = MeterDecoder.DecodeCurrent(frame.Data, _meterProfile);
                if (_meterCycleLastSub == CivCommands.MeterId) _meterCycle?.TrySetResult(true);
                break;

            // Selected-VFO mode + data + filter reply: 26 00 <mode> <data> <filter>.
            // 0x26 is not in the parser's sub-command set, so the 00 selector is Data[0].
            case CivCommands.UnselVfoMode
                 when frame.Data.Length >= 4 && frame.Data[0] == CivCommands.VfoSelected:
                _pendingModeState?.TrySetResult(
                    new OperatingModeState(frame.Data[1], frame.Data[2] == 0x01, frame.Data[3], true));
                break;

            // Selected IF filter width: 1A 03 <index BCD>. The index means a width only for the
            // current mode's table, so a reply in FM/WFM/DV (no width) is ignored.
            case CivCommands.MemorySetMenu when frame.SubCommand == CivCommands.FilterWidthSub
                                                && frame.Data.Length >= 1:
                {
                    var kind = CurrentFilterWidthKind;
                    if (kind != FilterWidthKind.None && !IsHeld(CivCommands.MemorySetMenu, CivCommands.FilterWidthSub))
                    {
                        FilterWidthHz = FilterWidth.IndexToHz(FilterWidth.DecodeIndex(frame.Data[0]), kind);
                        FilterWidthChanged?.Invoke(this, FilterWidthHz);
                    }
                }
                break;

            case CivCommands.MemorySetMenu when frame.SubCommand == CivCommands.PowerSourceSub:
                if (frame.Data.Length > 0)
                {
                    PowerSource = frame.Data[0] == CivCommands.PowerSourceBattery
                        ? PowerSource.Battery
                        : PowerSource.External;
                    PowerSourceChanged?.Invoke(this, PowerSource);
                }
                break;

            // Band-stacking register contents: 1A 01 <band> <register> <freq×5> <mode> …
            // (fields 6-52 of "Memory content" — freq at offset 2, mode at offset 7).
            case CivCommands.MemorySetMenu when frame.SubCommand == CivCommands.BandStackingSub
                                                && frame.Data.Length >= 8:
                {
                    var band = frame.Data[0];
                    var register = frame.Data[1];
                    var freq = BcdCodec.DecodeFrequency(frame.Data.AsSpan(2, 5));
                    var mode = ModeCodeToString(frame.Data[7]);
                    BandStackingReceived?.Invoke(this, new BandStackingRegister(band, register, freq, mode));
                }
                break;

            // A SET-menu item read-back / echo: 1A 05 <item hi> <item lo> <value…>.
            // (PowerSourceSub above is a specific 1A 0B case and is matched first.)
            case CivCommands.MemorySetMenu when frame.SubCommand == CivCommands.GpsSetSub
                                                && frame.Data.Length >= 3:
                {
                    var hi = frame.Data[0];
                    var lo = frame.Data[1];
                    var value = frame.Data[2..];
                    _setItems[(hi, lo)] = value;
                    SetItemChanged?.Invoke(this, (hi, lo, value));
                }
                break;

            case CivCommands.PttTunerStatus when frame.SubCommand == CivCommands.PttRx:
                if (frame.Data.Length > 0)
                {
                    PttActive = frame.Data[0] == CivCommands.PttTx;
                    PttChanged?.Invoke(this, PttActive);
                }
                break;

            // Antenna-tuner status reply (command 1C 01 <00/01/02>): 00 = off,
            // non-zero (on, or mid-tune) = in line.
            case CivCommands.PttTunerStatus when frame.SubCommand == CivCommands.TunerStatusSub && frame.Data.Length > 0:
                TunerOn = frame.Data[0] != CivCommands.TunerOff;
                TunerChanged?.Invoke(this, TunerOn);
                break;

            case CivCommands.ScopeControl when frame.SubCommand == 0x00:
                {
                    // Parse the 27 00 waveform frame: a structured division-01 frame
                    // carries the live geometry (mode + centre/span or edges); any
                    // other frame is treated as raw data points. Grounded on the
                    // CI-V reference p.26 (see ScopeWaveform).
                    int[] points = ScopeWaveform.Parse(frame.Data, out var geometry);
                    if (geometry != null)
                        ApplyScopeGeometry(geometry);
                    // A header-only (USB division-01) frame carries no points; keep
                    // the previous waveform so the display doesn't blank between the
                    // header and the data segments.
                    if (points.Length > 0)
                    {
                        LastWaveform = points;
                        WaveformUpdated?.Invoke(this, LastWaveform);
                    }
                }
                break;

            // Scope span read-back (command 27 15): the radio reports its ±
            // half-span as a 6-byte field (a fixed 0x00 pad byte + the standard
            // 5-byte little-endian frequency BCD — grounded on the IC-705 CI-V
            // reference p.28). Store twice that as the full display width and
            // announce it only when it actually changed, so the UI relabels the
            // axis after a span change made on the radio itself.
            case CivCommands.ScopeControl when frame.SubCommand == 0x15 && frame.Data.Length >= 6:
                {
                    // In Fixed/Scroll-F mode the 27 15 value is the (now irrelevant)
                    // Center-mode ± half-span; the real display width is the edge-to-edge
                    // span from the 27 00 header. Ignoring it here keeps the Fixed-mode
                    // axis from being clobbered by the stale Center-mode span setting.
                    if (IsScopeFixedMode)
                        break;
                    long halfSpan = BcdCodec.DecodeScopeSpanHz(frame.Data);
                    long fullWidth = halfSpan * 2;
                    if (fullWidth > 0 && fullWidth != CurrentSpanHz)
                    {
                        CurrentSpanHz = fullWidth;
                        SpanChanged?.Invoke(this, fullWidth);
                    }
                }
                break;

            // Scope Center/Fixed mode read-back (command 27 14, 2-byte field
            // 0000=CENTER / 0001=FIX, grounded on the CI-V command table).
            case CivCommands.ScopeControl when frame.SubCommand == 0x14 && frame.Data.Length >= 2:
                {
                    byte modeByte = frame.Data[1];
                    if (modeByte <= 0x03)
                    {
                        var mode = (ScopeDisplayMode)modeByte;
                        if (mode != ScopeMode)
                        {
                            ScopeMode = mode;
                            ScopeModeChanged?.Invoke(this, mode);
                            ScopeGeometryChanged?.Invoke(this, EventArgs.Empty);
                        }
                    }
                }
                break;

            // Scope reference-level read-back (command 27 19, 4-byte field).
            case CivCommands.ScopeControl when frame.SubCommand == 0x19 && frame.Data.Length >= 4:
                {
                    double db = BcdCodec.DecodeScopeRefLevel(frame.Data);
                    if (Math.Abs(db - ScopeRefLevelDb) > 0.001)
                    {
                        ScopeRefLevelDb = db;
                        ScopeRefLevelChanged?.Invoke(this, db);
                    }
                }
                break;

            // D-STAR received data (command 20). The parser leaves 0x20 with no
            // sub-command, so the two sub bytes are Data[0] (category) and Data[1]
            // (read/auto form); the decoded block follows at Data[2..].
            case CivCommands.DvRxData when frame.Data.Length >= 2:
                {
                    byte category = frame.Data[0];
                    var block = frame.Data.AsSpan(2);
                    if (category == CivCommands.DvRxCategoryCall)
                    {
                        var rx = DStarRxDecoder.DecodeCall(block);
                        LastDvRxCall = rx;
                        if (rx.HasData) DvRxCallReceived?.Invoke(this, rx);
                    }
                    else if (category == CivCommands.DvRxCategoryMsg)
                    {
                        var rx = DStarRxDecoder.DecodeMessage(block);
                        LastDvRxMessage = rx;
                        if (rx.HasData) DvRxMessageReceived?.Invoke(this, rx);
                    }
                    else if (category == CivCommands.DvRxCategoryGps && block.Length >= 1)
                    {
                        // block[0] is the data number (00=position, 01=object, 02=item,
                        // 03=weather); the record follows. Position/Object/Item share the
                        // same leading call sign + symbol + position layout.
                        byte dataNumber = block[0];
                        if (dataNumber is CivCommands.DvGpsPosition
                                        or CivCommands.DvGpsObject
                                        or CivCommands.DvGpsItem)
                        {
                            var st = DPrsPositionCodec.DecodeDPrsStation(block.Slice(1));
                            LastDPrsStation = st;
                            if (st.HasData) DPrsStationReceived?.Invoke(this, st);
                        }
                    }
                }
                break;

            // The radio's own GPS fix (command 23 00). The parser leaves 0x23 with no
            // sub-command, so Data[0] is the 00 sub and the packed position follows.
            case CivCommands.MyPositionData
                    when frame.Data.Length >= 1 && frame.Data[0] == CivCommands.MyPositionSub:
                {
                    var pos = DPrsPositionCodec.DecodeMyPosition(frame.Data.AsSpan(1));
                    LastMyPosition = pos;
                    MyPositionReceived?.Invoke(this, pos);
                }
                break;

            // Level reply (command 14 <sub> <2-byte BCD>): update the cached level.
            case CivCommands.SetReadLevel when frame.SubCommand.HasValue && frame.Data.Length >= 2:
                {
                    byte sub = frame.SubCommand.Value;
                    int raw = BcdCodec.DecodeLevel(frame.Data);
                    if (IsHeld(CivCommands.SetReadLevel, sub)) break; // a knob being turned here wins
                    _levels[sub] = raw;
                    LevelChanged?.Invoke(this, (sub, raw));
                }
                break;

            // Function reply (command 16 <sub> <value>): update the cached function.
            case CivCommands.SetReadFunction when frame.SubCommand.HasValue && frame.Data.Length >= 1:
                {
                    byte sub = frame.SubCommand.Value;
                    int val = frame.Data[0];
                    if (IsHeld(CivCommands.SetReadFunction, sub)) break;
                    _functions[sub] = val;
                    FunctionChanged?.Invoke(this, (sub, val));
                    MarkFmFunctionRead(sub);
                }
                break;

            // Attenuator reply (command 11 <dB>): 00 = off, non-zero = on.
            case CivCommands.Attenuator when frame.Data.Length >= 1:
                if (IsHeld(CivCommands.Attenuator)) break;
                AttenuatorOn = frame.Data[0] != CivCommands.AttOff;
                AttenuatorChanged?.Invoke(this, AttenuatorOn);
                break;

            // RIT / delta-TX offset frequency reply (command 21 00 <2-byte BCD> <sign>).
            case CivCommands.RitDeltaTx when frame.SubCommand == CivCommands.RitFrequencySub && frame.Data.Length >= 3:
                RitOffsetHz = BcdCodec.DecodeRitOffset(frame.Data);
                RitOffsetChanged?.Invoke(this, RitOffsetHz);
                break;

            // RIT on/off reply (command 21 01 <00/01>).
            case CivCommands.RitDeltaTx when frame.SubCommand == CivCommands.RitOnOffSub && frame.Data.Length >= 1:
                RitOn = frame.Data[0] != 0x00;
                RitChanged?.Invoke(this, RitOn);
                break;

            // Delta-TX on/off reply (command 21 02 <00/01>).
            case CivCommands.RitDeltaTx when frame.SubCommand == CivCommands.DeltaTxOnOffSub && frame.Data.Length >= 1:
                DeltaTxOn = frame.Data[0] != 0x00;
                DeltaTxChanged?.Invoke(this, DeltaTxOn);
                break;
        }
    }

    public async ValueTask DisposeAsync()
    {
        StopStateSync();
        StopPolling();
        StopScope();

        // Await the background loops so shutdown is clean rather than leaving
        // fire-and-forget tasks running against a disposed transport. They exit
        // promptly on the cancellation requested above; a cancellation exception
        // here is expected, not an error.
        try { if (_pollTask != null) await _pollTask; } catch (OperationCanceledException) { }
        try { if (_scopeTask != null) await _scopeTask; } catch (OperationCanceledException) { }
        try { if (_syncTask != null) await _syncTask; } catch (OperationCanceledException) { }

        _transport.DataReceived -= OnDataReceived;
        await _transport.DisposeAsync();
    }
}