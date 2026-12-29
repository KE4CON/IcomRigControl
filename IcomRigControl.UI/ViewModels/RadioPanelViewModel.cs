using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using IcomRigControl.UI.Views;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// The view-model for ONE radio's front panel — the VFO head, the spectrum/waterfall
/// hero, the meter strip, and the collapsible radio-control drawer (modes, bands,
/// levels, function toggles, scope controls, tuning dial). It consumes a single
/// <see cref="Transceiver"/> and holds all the live state and commands for that one
/// radio.
///
/// This was extracted out of MainWindowViewModel (Wave 6c, two-radio support) so the
/// same panel can be shown twice, once per radio, side-by-side. MainWindowViewModel
/// keeps the station-wide chrome (menu, clock, voice, the feature-window Open* commands,
/// the activity log / APRS / integrations) and hosts one (later two) of these panels.
///
/// Station-level events that belong on the focused radio's status line (the SWR-guard
/// trip, the alert engine) write to this panel's <see cref="StatusMessage"/>.
/// </summary>
public partial class RadioPanelViewModel : ViewModelBase
{
    private readonly Transceiver _transceiver;
    /// The radio this panel drives — exposed so the view's code-behind can subscribe to
    /// WaveformUpdated and read frequency/span for click-to-tune and markers.
    public Transceiver Transceiver => _transceiver;

    // The selected radio and its tuning coverage — used to interpret a typed
    // frequency (MHz / kHz / Hz) so trailing zeros can't make a bad frequency.
    private readonly RadioModel _radioModel;
    private readonly (long MinHz, long MaxHz) _coverage;

    // Optional, for persisting the operator's scope background-color choice (load-then-
    // modify, the house pattern). Null in tests / when no settings store is provided.
    private readonly SettingsService? _settings;

    public RadioPanelViewModel(Transceiver transceiver, RadioModel model, SettingsService? settings = null)
    {
        _transceiver = transceiver;
        _radioModel = model;
        _settings = settings;
        _coverage = BandPlan.CoverageHz(model);
        IsIc705 = model == RadioModel.IC705;

        // Restore the operator's saved scope background color (empty = the default).
        if (settings is not null &&
            !string.IsNullOrWhiteSpace(settings.Load().ScopeTraceBackground) &&
            Color.TryParse(settings.Load().ScopeTraceBackground, out var saved))
        {
            _scopeBackgroundColor = saved;
        }
        RadioModelName = BandPlan.DisplayName(model);
        BandsHeader = $"Bands — {BandPlan.DisplayName(model)}";
        foreach (var band in BandPlan.ForModel(model))
            Bands.Add(band);

        // Band-stacking register bands. Codes are model-specific (grounded): the HF+6m
        // codes 01-10 are shared, but GENE is 11 on the 7300/MK2 and 15 on the 705, which
        // also adds 2m (13) and 70cm (14). Register codes 01/02/03 are shared.
        foreach (var o in BuildBandStackOptions(IsIc705))
            BandStackOptions.Add(o);
        SelectedBandStack = BandStackOptions.FirstOrDefault(o => o.Code == 0x05) // default 20m
                            ?? BandStackOptions.FirstOrDefault();
        SelectedScanSpan = ScanSpanOptions[1];   // default ±10 kHz

        // These events fire on the serial/TCP read thread and the meter-poll thread —
        // NOT the UI thread. Every handler writes bound properties (and frequency
        // mutates AxisLabels), so each MUST be marshaled onto the UI thread via
        // Dispatcher.UIThread.Post or Avalonia throws "Call from invalid thread" (and
        // can leave the UI in the "invisible until interaction" corrupted state). See
        // CLAUDE.md: "Events fired on the UI thread via Dispatcher.UIThread".
        _transceiver.FrequencyChanged += (_, hz) =>
            Dispatcher.UIThread.Post(() =>
            {
                FrequencyDisplay = FormatFrequency(hz);
                UpdateAxisLabels();
            });

        _transceiver.ModeChanged += (_, mode) =>
            Dispatcher.UIThread.Post(() => { Mode = mode; UpdatePassband(); });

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

        // Front-panel control read-backs (and front-panel changes the radio reports)
        // update the bound slider/toggle without echoing a set back.
        _transceiver.LevelChanged += (_, e) =>
            Dispatcher.UIThread.Post(() =>
            {
                if (_levelBySub.TryGetValue(e.Sub, out var lvl)) lvl.SetFromRaw(e.Raw);
                // PBT 1 / PBT 2 / notch position feed the live passband graphic.
                if (e.Sub is CivCommands.PbtInner or CivCommands.PbtOuter or CivCommands.NotchPosition)
                    UpdatePassband();
            });
        _transceiver.FunctionChanged += (_, e) =>
            Dispatcher.UIThread.Post(() =>
            {
                if (_toggleBySub.TryGetValue(e.Sub, out var tog)) tog.SetFromValue(e.Value != 0);
                if (_steppedBySub.TryGetValue(e.Sub, out var step)) step.SetFromValue((byte)e.Value);
                // Manual-notch on/off, filter shape, notch width all change the passband shape.
                if (e.Sub is CivCommands.FuncManualNotch or CivCommands.FuncFilterShape or CivCommands.FuncManualNotchWidth)
                    UpdatePassband();
            });
        _transceiver.AttenuatorChanged += (_, on) =>
            Dispatcher.UIThread.Post(() => _attenuatorToggle?.SetFromValue(on));
        _transceiver.SplitChanged += (_, on) =>
            Dispatcher.UIThread.Post(() =>
            {
                _splitToggle?.SetFromValue(on);
                SplitActive = on;          // drives the Split button in the VFO head
                ShowSplitFrequency = on;   // show the transmit (split) readout only when split is on
                MainVfoRole = on ? "RECEIVE" : "RECEIVE + TRANSMIT";
                OtherVfoRole = on ? "TRANSMIT (SPLIT)" : "OTHER VFO";
            });
        _transceiver.UnselectedVfoFrequencyChanged += (_, hz) =>
            Dispatcher.UIThread.Post(() => SplitFrequencyDisplay = FormatFrequency(hz));

        // RIT / delta-TX (command 21): mirror the radio's state. _suppressRit stops a
        // read-back from re-sending the value we just set.
        _transceiver.RitChanged += (_, on) =>
            Dispatcher.UIThread.Post(() => RitEnabled = on);
        _transceiver.DeltaTxChanged += (_, on) =>
            Dispatcher.UIThread.Post(() => DeltaTxEnabled = on);
        _transceiver.RitOffsetChanged += (_, hz) =>
            Dispatcher.UIThread.Post(() => { _ritHz = hz; RitOffsetText = FormatRitOffset(hz); });
        _transceiver.TunerChanged += (_, on) =>
            Dispatcher.UIThread.Post(() => TunerOn = on);
        _transceiver.BandStackingReceived += (_, r) =>
            Dispatcher.UIThread.Post(() => _ = ApplyBandStacking(r));

        // The radio's scope span is polled while the scope runs; when it changes
        // (including a change made on the radio's own front panel) redraw the frequency
        // axis labels so they stay honest against the waterfall.
        _transceiver.SpanChanged += (_, _) =>
            Dispatcher.UIThread.Post(UpdateAxisLabels);
        // Scope geometry (Center/Fixed mode, centre, edges) arrives live from the
        // waveform header; relabel the axis in BOTH modes and keep the mode toggle and
        // reference-level readout honest.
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
            {
                SetScopeModeFromRadio(mode is ScopeDisplayMode.Fixed or ScopeDisplayMode.ScrollFixed);
                SetScopeScrollFromRadio(mode is ScopeDisplayMode.ScrollCenter or ScopeDisplayMode.ScrollFixed);
            });
        _transceiver.ScopeRefLevelChanged += (_, db) =>
            Dispatcher.UIThread.Post(() => SetScopeRefLevelFromRadio(db));

        BuildControls();
        BuildExtraControls();
        BuildScopeSettings();
        BuildMemoryScan();
        InitConsole();
        InitFilterWidth();
        InitSections();
        InitIc705Vfo();

        // Seed the span selector to the default 50 kHz full width (guarded so it
        // doesn't send a command before the radio is connected).
        _applyingScopeFromRadio = true;
        SelectedScopeSpan = ScopeSpanOptions.FirstOrDefault(o => o.Hz == 50_000);
        _applyingScopeFromRadio = false;
    }

    // ── Live state ────────────────────────────────────────────────────────────
    [ObservableProperty]
    private string _frequencyDisplay = "---.---.---";

    /// The other (unselected) VFO's frequency, read with 25 01. The Console shows it all the time
    /// beside the main readout; the Classic panel shows it only while split is on (ShowSplitFrequency),
    /// when it is the transmit frequency.
    [ObservableProperty]
    private string _splitFrequencyDisplay = "---.---.---";

    [ObservableProperty]
    private bool _showSplitFrequency;

    /// What the big readout is used for: both receive and transmit, or receive only while split is on.
    /// The app cannot tell whether VFO A or B is selected: command 07 (07 00 / 07 01) has no read
    /// form in the IC-705 CI-V reference (2020-07-21, command table), and the readouts must not guess,
    /// so they name the role, never a letter. (The IC-7300 / MK2 tables were not re-read for this.)
    [ObservableProperty]
    private string _mainVfoRole = "RECEIVE + TRANSMIT";

    /// The small readout's caption: the other VFO, which becomes the transmit frequency in split.
    [ObservableProperty]
    private string _otherVfoRole = "OTHER VFO";

    /// Split on/off, for the Split button in the VFO head (mirrors the drawer's Split
    /// toggle; both drive Transceiver.SetSplitAsync and reflect SplitChanged).
    [ObservableProperty]
    private bool _splitActive;

    /// Toggle split transmit on/off from the VFO head's Split button.
    [RelayCommand]
    private Task ToggleSplit() => _transceiver.SetSplitAsync(!SplitActive);

    /// What the operator typed into the split TRANSMIT-frequency box, to set the transmit
    /// (unselected VFO) frequency directly without hopping VFOs.
    [ObservableProperty]
    private string _splitTxInput = "";

    /// Set the split TRANSMIT frequency (the unselected VFO) from the typed box, so the
    /// operator can enter a transmit frequency directly. Parsed the same forgiving way as the
    /// main frequency box (MHz like 14.079, or full Hz/kHz). Writes command 25 01 and reads it
    /// back; never keys the radio. (Split itself is turned on with the Split button.)
    [RelayCommand]
    private async Task SetSplitTxFrequency()
    {
        if (!IsConnected) return;
        long? hz = FrequencyEntry.ParseToHz(SplitTxInput, _coverage.MinHz, _coverage.MaxHz);
        if (hz is long value)
        {
            await _transceiver.SetUnselectedVfoFrequencyAsync(value);
            SplitTxInput = "";   // clear the box, ready for the next entry
        }
        else
        {
            StatusMessage = $"Couldn't read that transmit frequency. Try MHz, e.g. 14.079 (this radio covers "
                + $"{_coverage.MinHz / 1_000_000.0:0.###}–{_coverage.MaxHz / 1_000_000.0:0.#} MHz).";
        }
    }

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

    // SWR visual alert: amber at/above WARN, pulsing red at/above DANGER. These are
    // the standard HF thresholds — ~2:1 is "start paying attention", ~3:1 is where
    // many rigs fold back power / you risk the finals. The separate SWR guard (which
    // auto-unkeys and trips Receive-Only) is the hard protection; this is the eye-catch.
    private const double SwrWarnThreshold = 2.0;
    private const double SwrDangerThreshold = 3.0;

    /// True when SWR is in the caution band (amber tile).
    [ObservableProperty]
    private bool _swrWarn;

    /// True when SWR is dangerously high (pulsing red tile).
    [ObservableProperty]
    private bool _swrDanger;

    partial void OnSwrRatioChanged(double value)
    {
        SwrDanger = value >= SwrDangerThreshold;
        SwrWarn = value >= SwrWarnThreshold && value < SwrDangerThreshold;
    }

    [ObservableProperty]
    private double _alcLevel;

    [ObservableProperty]
    private double _supplyVoltage;

    [ObservableProperty]
    private double _currentDraw;

    [ObservableProperty]
    private string _statusMessage = "Not connected";

    // RIT / delta-TX (command 21). The on/off toggles are bound OneWay (their Command
    // drives the real state); the offset text mirrors the shared offset register.
    [ObservableProperty]
    private bool _ritEnabled;

    [ObservableProperty]
    private bool _deltaTxEnabled;

    [ObservableProperty]
    private string _ritOffsetText = "0 Hz";

    // Antenna tuner (command 1C 01). The toggle is bound OneWay (its Command drives
    // the real state); Tune is a momentary action.
    [ObservableProperty]
    private bool _tunerOn;

    private int _ritHz;

    private static string FormatRitOffset(int hz) =>
        hz == 0 ? "0 Hz" : (hz > 0 ? $"+{hz} Hz" : $"{hz} Hz");

    // Empty by default so the box shows its "14.074 (MHz)" placeholder hint (which
    // disappears as you type) instead of a pre-filled value you'd have to delete.
    [ObservableProperty]
    private string _frequencyInput = "";

    public List<string> AvailableModes { get; } = new() { "LSB", "USB", "AM", "CW", "FM" };

    /// The amateur bands the selected radio covers (built once from the radio model —
    /// the IC-705 adds 2 m / 70 cm). Each band button tunes to the center of that band.
    public ObservableCollection<Band> Bands { get; } = new();

    /// Header above the band buttons, naming the radio whose bands these are.
    public string BandsHeader { get; }

    /// The display name of the radio model this panel drives (e.g. "IC-705").
    public string RadioModelName { get; }

    /// True only for the IC-705 — gates the D-STAR / GPS panels (705-only features).
    public bool IsIc705 { get; }

    /// Waterfall frequency axis labels. Each entry has a formatted frequency string.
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

    /// Whether the collapsible radio-controls drawer is shown. Collapsed by default so
    /// the waterfall is the hero on open.
    [ObservableProperty]
    private bool _controlsExpanded;

    /// Frequency step (Hz) the tuning dial and the step buttons use.
    [ObservableProperty]
    private long _tuningStepHz = 10;

    // ── Scope controls: span, reference level, Center/Fixed mode ──────────────
    // The axis centre: the live scope centre from the waveform header (correct in both
    // Center and Fixed mode); falls back to the operating frequency before the first
    // header arrives.
    public long ScopeAxisCenterHz =>
        _transceiver.ScopeCenterHz > 0 ? _transceiver.ScopeCenterHz : _transceiver.FrequencyHz;

    // Set true while applying a value read back from the radio, so the property setters
    // below don't echo it straight back as a new command.
    private bool _applyingScopeFromRadio;

    /// Center (false) vs Fixed (true) scope display mode. Setting it sends command 27 14.
    [ObservableProperty]
    private bool _scopeFixedMode;

    partial void OnScopeFixedModeChanged(bool value)
    {
        OnPropertyChanged(nameof(ScopeModeLabel));
        OnPropertyChanged(nameof(ScopeSpanEnabled));
        if (_applyingScopeFromRadio) return;
        _ = _transceiver.SetScopeModeAsync(SelectedScopeMode());
    }

    public string ScopeModeLabel => ScopeFixedMode ? "Fixed" : "Center";

    /// The Center-mode span picker is only meaningful in Center mode. In Fixed mode the
    /// displayed width is the fixed band's edge-to-edge span (read live from the radio),
    /// which the span selector can't change — so it is disabled, and the current fixed
    /// width is shown in the span label instead.
    public bool ScopeSpanEnabled => !ScopeFixedMode;

    /// Scope reference level in dB (-20.0 .. +20.0, 0.5 dB steps). Setting it sends 27 19.
    [ObservableProperty]
    private double _scopeRefLevelDb;

    partial void OnScopeRefLevelDbChanged(double value)
    {
        if (_applyingScopeFromRadio) return;
        _ = _transceiver.SetScopeRefLevelAsync(value);
    }

    // ── Scope background color (operator preference, persisted) ───────────────

    /// The background color of the spectrum-trace area (the band above the waterfall).
    /// Bound two-way to the scope color picker AND to SpectrumScopeControl.TraceBackground,
    /// so the operator can tint the scope backing to taste. Default = the near-black backing.
    [ObservableProperty]
    private Color _scopeBackgroundColor = SpectrumScopeControl.DefaultBackground;

    partial void OnScopeBackgroundColorChanged(Color value)
    {
        if (_settings is null) return;
        // Load-then-modify (house pattern) so we never clobber other windows' settings.
        var s = _settings.Load();
        s.ScopeTraceBackground = value == SpectrumScopeControl.DefaultBackground
            ? ""   // empty = "use the default"
            : $"#{value.R:X2}{value.G:X2}{value.B:X2}";
        _settings.Save(s);
    }

    /// Restore the scope background to the default near-black backing.
    [RelayCommand]
    private void ResetScopeBackground() => ScopeBackgroundColor = SpectrumScopeControl.DefaultBackground;

    // ── Fixed-mode scope edges (command 27 1E), shown only in Fixed mode ──────

    /// The four Fixed-mode edge slots (1-4) the radio stores per band range.
    public IReadOnlyList<int> FixedEdgeNumbers { get; } = new[] { 1, 2, 3, 4 };

    /// Which edge slot to program/activate.
    [ObservableProperty]
    private int _fixedEdgeNumber = 1;

    /// Lower edge frequency to set, in MHz (free text, e.g. "14.000").
    [ObservableProperty]
    private string _fixedEdgeLowMhz = "";

    /// Higher edge frequency to set, in MHz (e.g. "14.350").
    [ObservableProperty]
    private string _fixedEdgeHighMhz = "";

    /// Store the typed lower/higher edges into the chosen Fixed-mode edge slot and make it
    /// active (command 27 1E + 27 16). Only meaningful in Fixed mode.
    [RelayCommand]
    private async Task SetScopeEdges()
    {
        if (!IsConnected) return;
        if (!TryParseMhz(FixedEdgeLowMhz, out long lowHz) || !TryParseMhz(FixedEdgeHighMhz, out long highHz))
        {
            StatusMessage = "Enter both edges in MHz, e.g. 14.000 and 14.350.";
            return;
        }
        if (highHz <= lowHz)
        {
            StatusMessage = "The higher edge must be above the lower edge.";
            return;
        }
        var ok = await _transceiver.SetScopeFixedEdgesAsync((byte)FixedEdgeNumber, lowHz, highHz);
        StatusMessage = ok
            ? $"Fixed edge {FixedEdgeNumber} set: {lowHz / 1_000_000.0:0.000}–{highHz / 1_000_000.0:0.000} MHz"
            : "That frequency is outside the scope's ranges for this radio.";
    }

    private static bool TryParseMhz(string text, out long hz)
    {
        hz = 0;
        if (double.TryParse(text?.Trim(), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out double mhz) && mhz > 0)
        {
            hz = (long)Math.Round(mhz * 1_000_000.0);
            return true;
        }
        return false;
    }

    // ── Live passband graphic (a schematic of the RX filter, like the radio's FILTER screen) ──

    /// The current receive-passband shape, rebuilt whenever PBT 1/2, the notch, the filter
    /// shape, the notch width, or the mode changes. Drives the embedded PassbandControl.
    [ObservableProperty]
    private Views.PassbandModel? _passband;

    // Map a raw 0..255 twin-PBT / notch level to -1..+1 (128 = center), as the radio reports it.
    private static double Bipolar(int raw) => Math.Clamp((raw - 128) / 127.0, -1, 1);

    // A nominal schematic passband width (fraction of the display) per mode — NOT a real Hz
    // bandwidth; it just gives the drawing a sensible base shape to tune from.
    private double NominalWidth(string mode) => mode switch
    {
        "CW" or "CW-R" => 0.22,
        "RTTY" or "RTTY-R" => 0.30,
        "LSB" or "USB" => 0.55,
        "AM" => 0.90,
        "FM" => 1.00,
        "DV" => 0.50,
        _ => 0.55,
    };

    private void UpdatePassband()
    {
        var levels = _transceiver.Levels;
        var funcs = _transceiver.Functions;
        double pbt1 = levels.TryGetValue(CivCommands.PbtInner, out var p1) ? Bipolar(p1) : 0;
        double pbt2 = levels.TryGetValue(CivCommands.PbtOuter, out var p2) ? Bipolar(p2) : 0;
        double notch = levels.TryGetValue(CivCommands.NotchPosition, out var np) ? Bipolar(np) : 0;
        bool notchOn = funcs.TryGetValue(CivCommands.FuncManualNotch, out var nf) && nf != 0;
        bool soft = funcs.TryGetValue(CivCommands.FuncFilterShape, out var fs) && fs != 0;   // 1 = SOFT
        int notchWidth = funcs.TryGetValue(CivCommands.FuncManualNotchWidth, out var nw) ? nw : 0; // 0=WIDE
        // The real filter width when known (so a wider filter looks wider), else a nominal shape per mode.
        double width = ControlReadouts.PassbandFraction(Mode, CurrentWidthHz()) ?? NominalWidth(Mode);
        Passband = new Views.PassbandModel(pbt1, pbt2, notch, notchOn, notchWidth, soft, width);
        UpdatePassbandCaption();   // the "getting through" width follows PBT too
    }

    // ── DTCS (digital tone squelch) code + polarity (command 1B 02) ──────────

    /// The standard DTCS/DCS codes (3-digit octal), as used by every radio and logging
    /// program. The radio accepts any 3 octal digits; this is the conventional usable set.
    public IReadOnlyList<string> DtcsCodes { get; } = new[]
    {
        "023","025","026","031","032","036","043","047","051","053","054","065","071","072",
        "073","074","114","115","116","122","125","131","132","134","143","145","152","155",
        "156","162","165","172","174","205","212","223","225","226","243","244","245","246",
        "251","252","255","261","263","265","266","271","274","306","311","315","325","331",
        "332","343","346","351","356","364","365","371","411","412","413","423","431","432",
        "445","446","452","454","455","462","464","465","466","503","506","516","523","526",
        "532","546","565","606","612","624","627","631","632","654","662","664","703","712",
        "723","731","732","734","743","754",
    };

    [ObservableProperty]
    private string _selectedDtcsCode = "023";

    /// Transmit DTCS polarity reversed (false = Normal).
    [ObservableProperty]
    private bool _dtcsTxReverse;

    /// Receive DTCS polarity reversed (false = Normal).
    [ObservableProperty]
    private bool _dtcsRxReverse;

    /// Send the selected DTCS code and polarity to the radio (command 1B 02). Turn on the
    /// DTCS function toggle to actually use it.
    [RelayCommand]
    private async Task ApplyDtcs()
    {
        if (!IsConnected || string.IsNullOrWhiteSpace(SelectedDtcsCode)) return;
        await _transceiver.SetDtcsCodeAsync(SelectedDtcsCode, DtcsTxReverse, DtcsRxReverse);
        StatusMessage = $"DTCS {SelectedDtcsCode} " +
            $"(TX {(DtcsTxReverse ? "Rev" : "Norm")}, RX {(DtcsRxReverse ? "Rev" : "Norm")})";
    }

    /// The current full-width span, formatted for display (e.g. "50 kHz").
    [ObservableProperty]
    private string _scopeSpanLabel = "50 kHz";

    /// Selectable full-width spans (twice the radio's ± half-span steps).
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

    /// Recomputes the waterfall's frequency axis labels from the current frequency and
    /// span. Called whenever frequency changes, and once after the scope starts.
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

    private static string FormatFrequency(long hz)
    {
        // 14074000 -> "14.074.000"
        var s = hz.ToString("D9");
        return $"{s[0..3]}.{s[3..6]}.{s[6..9]}".TrimStart('0', '.');
    }

    /// Connects this panel's radio, then starts polling and the scope. Each radio
    /// connects independently.
    public async Task ConnectAsync()
    {
        try
        {
            await _transceiver.ConnectAsync();
            IsConnected = _transceiver.IsConnected;
            StatusMessage = IsConnected ? "Connected" : "Connection failed";

            if (IsConnected)
            {
                // Pick up where the radio already is; never retune it on connect.
                await _transceiver.RefreshFrequencyAndModeAsync();
                _transceiver.StartPolling(TimeSpan.FromMilliseconds(500));
                await _transceiver.StartScopeAsync(TimeSpan.FromMilliseconds(300));
                UpdateAxisLabels();
                // Read the radio's current control state so the panel sliders/toggles
                // show where the rig actually is, not their defaults.
                await _transceiver.RefreshControlsAsync();
                // Keep reading the radio's settings so changes made on the radio show here.
                _transceiver.StartStateSync();
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
    }

    /// Builds the front-panel control view-models (level sliders, function toggles,
    /// stepped preamp/AGC, attenuator) and indexes them by CI-V sub-command so radio
    /// read-backs can be routed to the right control.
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
        Toggle("DTCS", CivCommands.FuncDtcs);            // digital tone squelch on/off (16 4B)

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
        // chosen filter byte (command 06 carries mode+filter together). Read-back comes
        // via the mode reply, not a function read, so this is NOT in _steppedBySub.
        var filter = new SteppedControlViewModel("Filter", 0xFF,
            new (byte, string)[] { (1, "FIL1"), (2, "FIL2"), (3, "FIL3") },
            async v =>
            {
                await _transceiver.SetFilterAsync(v);
                // Each of FIL1/2/3 has its own width: show the newly selected filter's width.
                await _transceiver.ReadFilterWidthAsync();
            });
        SteppedControls.Add(filter);
        // FIL1/2/3 chosen on the radio arrives with the mode reply.
        _transceiver.FilterNumberChanged += (_, n) =>
            Dispatcher.UIThread.Post(() => filter.SetFromValue((byte)n));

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

        // DSP IF filter shape (16 56): SHARP / SOFT — RX-quality refinement.
        var filterShape = new SteppedControlViewModel("Filter shape", CivCommands.FuncFilterShape,
            new (byte, string)[]
            {
                (CivCommands.FilterShapeSharp, "SHARP"),
                (CivCommands.FilterShapeSoft, "SOFT"),
            },
            v => _transceiver.SetFunctionAsync(CivCommands.FuncFilterShape, v));
        SteppedControls.Add(filterShape);
        _steppedBySub[CivCommands.FuncFilterShape] = filterShape;

        // Manual notch width (16 57): WIDE / MID / NAR — how tight the manual notch is.
        var notchWidth = new SteppedControlViewModel("Notch width", CivCommands.FuncManualNotchWidth,
            new (byte, string)[]
            {
                (CivCommands.NotchWidthWide, "WIDE"),
                (CivCommands.NotchWidthMid, "MID"),
                (CivCommands.NotchWidthNarrow, "NAR"),
            },
            v => _transceiver.SetFunctionAsync(CivCommands.FuncManualNotchWidth, v));
        SteppedControls.Add(notchWidth);
        _steppedBySub[CivCommands.FuncManualNotchWidth] = notchWidth;

        // FM CTCSS tone frequencies (1B 00 repeater / 1B 01 tone squelch) — pickers.
        RepeaterToneVm = new ToneFrequencyViewModel("Repeater tone",
            hz => _transceiver.SetRepeaterToneFrequencyAsync(hz));
        ToneSquelchVm = new ToneFrequencyViewModel("TSQL tone",
            hz => _transceiver.SetToneSquelchFrequencyAsync(hz));
    }

    // ── Commands ────────────────────────────────────────────────────────────

    /// Called by the waterfall control when the user clicks a point on it.
    /// clickFraction is 0.0 (left edge) to 1.0 (right edge) of the rendered waterfall.
    [RelayCommand]
    private async Task TuneToWaterfallPosition(double clickFraction)
    {
        if (!IsConnected) return;

        int pixelX = (int)(clickFraction * 474); // 475 data points, 0-474
        long targetFreq = WaterfallFrequencyMapper.PixelToFrequency(
            pixelX, dataPointCount: 475, ScopeAxisCenterHz, _transceiver.CurrentSpanHz);

        await _transceiver.SetFrequencyAsync(targetFreq);
    }

    /// Nudge the frequency by a number of tuning steps (the tuning dial calls this with
    /// +/- as it's dragged; the step size is TuningStepHz). Clamped to the radio's coverage.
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

    /// Toggle RIT (receiver incremental tuning) on/off (command 21 01).
    [RelayCommand]
    private async Task ToggleRit()
    {
        if (!IsConnected) return;
        await _transceiver.SetRitAsync(!RitEnabled);
    }

    /// Toggle delta-TX (transmit frequency offset) on/off (command 21 02).
    [RelayCommand]
    private async Task ToggleDeltaTx()
    {
        if (!IsConnected) return;
        await _transceiver.SetDeltaTxAsync(!DeltaTxEnabled);
    }

    /// Nudge the shared RIT / delta-TX offset by the given number of Hz (the +/- buttons
    /// pass +10 / -10). Clamped to ±9999 Hz.
    [RelayCommand]
    private async Task NudgeRit(string hz)
    {
        if (!IsConnected || !int.TryParse(hz, out int delta)) return;
        await _transceiver.SetRitOffsetAsync(Math.Clamp(_ritHz + delta, -9999, 9999));
    }

    /// Zero the RIT / delta-TX offset (command 21 00 = 0).
    [RelayCommand]
    private async Task ClearRit()
    {
        if (!IsConnected) return;
        await _transceiver.SetRitOffsetAsync(0);
    }

    // ── VFO A/B (command 07): select, equalize, exchange ─────────────────────

    [RelayCommand]
    private async Task SelectVfoA()
    {
        if (!IsConnected) return;
        await _transceiver.SelectVfoAAsync();
    }

    [RelayCommand]
    private async Task SelectVfoB()
    {
        if (!IsConnected) return;
        await _transceiver.SelectVfoBAsync();
    }

    /// A=B: copy the active VFO to the other one.
    [RelayCommand]
    private async Task EqualizeVfos()
    {
        if (!IsConnected) return;
        await _transceiver.EqualizeVfosAsync();
    }

    /// A/B: exchange the two VFOs.
    [RelayCommand]
    private async Task SwapVfos()
    {
        if (!IsConnected) return;
        await _transceiver.SwapVfosAsync();
    }

    // ── Duplex / FM repeater direction (command 0F 10/11/12) ─────────────────

    /// Set simplex (no repeater offset).
    [RelayCommand]
    private async Task SetSimplex()
    {
        if (!IsConnected) return;
        await _transceiver.SetDuplexAsync(DuplexMode.Simplex);
        StatusMessage = "Duplex: Simplex";
    }

    /// Set DUP− (transmit below the receive frequency).
    [RelayCommand]
    private async Task SetDuplexMinus()
    {
        if (!IsConnected) return;
        await _transceiver.SetDuplexAsync(DuplexMode.Minus);
        StatusMessage = "Duplex: DUP−";
    }

    /// Set DUP+ (transmit above the receive frequency).
    [RelayCommand]
    private async Task SetDuplexPlus()
    {
        if (!IsConnected) return;
        await _transceiver.SetDuplexAsync(DuplexMode.Plus);
        StatusMessage = "Duplex: DUP+";
    }

    // ── Antenna tuner (command 1C 01) ────────────────────────────────────────

    /// Switch the internal antenna tuner in or out of line (does not transmit).
    [RelayCommand]
    private async Task ToggleTuner()
    {
        if (!IsConnected) return;
        await _transceiver.SetTunerAsync(!TunerOn);
    }

    /// Start a tuning cycle (emits brief RF). Blocked by Receive-Only.
    [RelayCommand]
    private async Task StartTuning()
    {
        if (!IsConnected) return;
        var ok = await _transceiver.StartTuningAsync();
        StatusMessage = ok
            ? "Antenna tuner: tuning…"
            : "Tuning blocked — Receive-Only (TX inhibit) is on.";
    }

    // ── Scan (command 0E) ────────────────────────────────────────────────────

    /// Start a scan (programmed in VFO mode, memory scan in Memory mode).
    [RelayCommand]
    private async Task StartScan()
    {
        if (!IsConnected) return;
        await StartSelectedScanTypeAsync();
        StatusMessage = "Scanning… (press Stop to halt)";
    }

    /// Stop the current scan.
    [RelayCommand]
    private async Task StopScan()
    {
        if (!IsConnected) return;
        await _transceiver.StopScanAsync();
        StatusMessage = "Scan stopped.";
    }

    /// One selectable ∂F scan span (command 0E Ax): the span index 1..7 and its label.
    public sealed record ScanSpanOption(int Index, string Label);

    /// The ∂F scan spans the radio offers (±5 kHz … ±1 MHz).
    public IReadOnlyList<ScanSpanOption> ScanSpanOptions { get; } = new[]
    {
        new ScanSpanOption(1, "±5 kHz"), new ScanSpanOption(2, "±10 kHz"),
        new ScanSpanOption(3, "±20 kHz"), new ScanSpanOption(4, "±50 kHz"),
        new ScanSpanOption(5, "±100 kHz"), new ScanSpanOption(6, "±500 kHz"),
        new ScanSpanOption(7, "±1 MHz"),
    };

    [ObservableProperty]
    private ScanSpanOption? _selectedScanSpan;

    /// Start a ∂F scan: sweep ± the selected span around the current frequency.
    [RelayCommand]
    private async Task StartDeltaFScan()
    {
        if (!IsConnected) return;
        int idx = SelectedScanSpan?.Index ?? 2;   // default ±10 kHz
        await _transceiver.StartDeltaFScanAsync(idx);
        StatusMessage = $"∂F scanning {SelectedScanSpan?.Label ?? "±10 kHz"}… (press Stop to halt)";
    }

    // ── Band-stacking recall (command 1A 01) ─────────────────────────────────

    /// A selectable band for band-stacking recall (its CI-V band code + display label).
    public sealed record BandStackOption(byte Code, string Label);

    /// Bands available for band-stacking recall on the connected radio.
    public ObservableCollection<BandStackOption> BandStackOptions { get; } = new();

    /// The three band-stacking register slots (1 = most recent … 3 = oldest).
    public IReadOnlyList<int> BandStackRegisters { get; } = new[] { 1, 2, 3 };

    [ObservableProperty]
    private BandStackOption? _selectedBandStack;

    [ObservableProperty]
    private int _selectedBandStackRegister = 1;

    /// Recall a band-stacking register: read its stored frequency+mode, then tune to it.
    [RelayCommand]
    private async Task RecallBandStack()
    {
        if (!IsConnected || SelectedBandStack is null) return;
        var reg = (byte)Math.Clamp(SelectedBandStackRegister, 1, 3);
        StatusMessage = $"Recalling {SelectedBandStack.Label} register {reg}…";
        await _transceiver.ReadBandStackingAsync(SelectedBandStack.Code, reg);
    }

    /// Apply a band-stacking register that arrived from the radio: tune to its freq+mode.
    private async Task ApplyBandStacking(BandStackingRegister r)
    {
        await _transceiver.SetFrequencyAsync(r.FrequencyHz);
        if (!string.IsNullOrEmpty(r.Mode))
            await _transceiver.SetModeAsync(r.Mode);
        StatusMessage = $"Recalled register {r.Register}: {r.FrequencyHz / 1_000_000.0:0.000000} MHz {r.Mode}";
    }

    private static IReadOnlyList<BandStackOption> BuildBandStackOptions(bool is705)
    {
        // HF + 6 m codes 01-10 are identical across all three radios.
        var list = new List<BandStackOption>
        {
            new(0x01, "160 m"), new(0x02, "80 m"), new(0x03, "40 m"), new(0x04, "30 m"),
            new(0x05, "20 m"), new(0x06, "17 m"), new(0x07, "15 m"), new(0x08, "12 m"),
            new(0x09, "10 m"), new(0x0A, "6 m"),
        };
        if (is705)
        {
            list.Add(new(0x0D, "2 m"));     // 705: 144 MHz
            list.Add(new(0x0E, "70 cm"));   // 705: 430 MHz
            list.Add(new(0x0F, "GENE"));    // 705: general coverage
        }
        else
        {
            list.Add(new(0x0B, "GENE"));    // 7300 / MK2: general coverage
        }
        return list;
    }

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
            // Clear the box so it returns to the placeholder, ready for the next entry.
            FrequencyInput = "";
        }
        else
        {
            StatusMessage = $"Couldn't read that frequency. Try MHz, e.g. 14.074 (this radio covers "
                + $"{_coverage.MinHz / 1_000_000.0:0.###}–{_coverage.MaxHz / 1_000_000.0:0.#} MHz).";
        }
    }

    /// Tune to the center of a band button the user clicked (radio-aware list).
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

    /// One-touch FT8 setup: puts the radio in USB-D with a wide filter (what the radio's
    /// own FT8 preset does, replicated over CI-V since the preset isn't CI-V-accessible).
    /// WSJT-X still does the decoding. NB/NR/AGC are left for you to set manually.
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

    /// Powers the radio ON via CI-V. Only works if the radio is in standby with its CI-V
    /// still alive — it can't wake a fully shut-down or USB-disconnected radio.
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
}
