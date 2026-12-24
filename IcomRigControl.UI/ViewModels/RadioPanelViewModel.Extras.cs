using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// Group 1 of "control every radio feature Icom documents": SSB transmit width, AGC time
/// constant, the radio's own tuning step, XFC, the squelch / tone-squelch / OVF lights, the
/// IC-705 duplex offset, and the IC-7300MK2's APF, IP+, TX Inhibit and RX ANT. Everything goes
/// into the shared control collections (SteppedControls / FunctionToggles / RxLevels), which
/// the Classic drawer and the Console layout both show, so the two layouts stay in step.
/// </summary>
public partial class RadioPanelViewModel
{
    private SteppedControlViewModel? _agcTime;
    private SteppedControlViewModel? _radioStep;
    private ToggleControlViewModel? _xfcToggle;
    private ToggleControlViewModel? _rxAntToggle;
    private ToggleControlViewModel? _civOutAntToggle;

    /// The DUP row (DUP−/DUP+ and the offset): the IC-705 only. The IC-7300 and IC-7300MK2
    /// have no duplex; on them repeater work uses split and the FM split offset (Radio Menu).
    public bool ShowDuplex => _transceiver.HasDuplex;

    /// Lit while the radio's squelch is open (15 01).
    [ObservableProperty] private bool _squelchOpenLamp;

    /// Lit while tone / DTCS squelch is open (15 05; asked in FM only).
    [ObservableProperty] private bool _toneSquelchOpenLamp;

    /// Lit while the radio shows OVF (receiver overload, 15 07).
    [ObservableProperty] private bool _overflowLamp;

    /// The IC-705 duplex offset as the radio reports it, e.g. "0.600 MHz".
    [ObservableProperty] private string _duplexOffsetText = "—";

    /// What the operator typed for a new duplex offset (MHz).
    [ObservableProperty] private string _duplexOffsetInput = "";

    private void BuildExtraControls()
    {
        // SSB transmit bandwidth (16 58): which of the three TBW presets SSB transmits with.
        var tbw = new SteppedControlViewModel("TX width", CivCommands.FuncSsbTxBandwidth,
            new (byte, string)[]
            {
                (CivCommands.TbwWide, "WIDE"), (CivCommands.TbwMid, "MID"), (CivCommands.TbwNarrow, "NAR"),
            },
            v => _transceiver.SetFunctionAsync(CivCommands.FuncSsbTxBandwidth, v));
        SteppedControls.Add(tbw);
        _steppedBySub[CivCommands.FuncSsbTxBandwidth] = tbw;

        // AGC time constant (1A 04): the exact time behind the current FAST/MID/SLOW preset.
        _agcTime = new SteppedControlViewModel("AGC time", 0xFE,
            Enumerable.Range(0, 14).Select(c => ((byte)c, AgcTimeConstants.Label((byte)c, Mode))).ToArray(),
            v => _transceiver.SetAgcTimeAsync(v));
        SteppedControls.Add(_agcTime);

        // The radio's own tuning step (10) — what the radio's MAIN DIAL moves by.
        _radioStep = new SteppedControlViewModel("Radio TS", 0xFD,
            RadioTuningSteps.For(_radioModel).ToArray(),
            v => _transceiver.SetRadioTuningStepAsync(v));
        SteppedControls.Add(_radioStep);

        // XFC (1C 02): listen on the transmit frequency while split is on.
        _xfcToggle = new ToggleControlViewModel("XFC", null, on => _transceiver.SetXfcAsync(on));
        FunctionToggles.Add(_xfcToggle);

        if (_transceiver.HasMk2Extras)
        {
            var apf = new SteppedControlViewModel("APF", CivCommands.FuncApf,
                new (byte, string)[]
                {
                    (CivCommands.ApfOff, "OFF"), (CivCommands.ApfWide, "WIDE"),
                    (CivCommands.ApfMid, "MID"), (CivCommands.ApfNarrow, "NAR"),
                },
                v => _transceiver.SetFunctionAsync(CivCommands.FuncApf, v));
            SteppedControls.Add(apf);
            _steppedBySub[CivCommands.FuncApf] = apf;

            // APF peak: 0 = pitch − 550 Hz … 128 = pitch … 255 = pitch + 550 Hz.
            var apfPeak = new LevelControlViewModel(_transceiver, CivCommands.ApfPeak, "APF peak", -550, 550, "Hz");
            RxLevels.Add(apfPeak);
            _levelBySub[CivCommands.ApfPeak] = apfPeak;

            void Mk2Toggle(string label, byte sub)
            {
                var vm = new ToggleControlViewModel(label, sub, on => _transceiver.SetFunctionAsync(sub, on));
                FunctionToggles.Add(vm);
                _toggleBySub[sub] = vm;
            }
            Mk2Toggle("IP+", CivCommands.FuncIpPlus);
            Mk2Toggle("Radio TX inhibit", CivCommands.FuncTxInhibit);

            _rxAntToggle = new ToggleControlViewModel("RX ANT", null, on => _transceiver.SetRxAntennaAsync(on));
            FunctionToggles.Add(_rxAntToggle);

            // CI-V Output (for ANT), 1C 04: the radio sends its frequency out of the [ANT] jack's
            // CI-V line, for an external tuner or amplifier that follows the band.
            _civOutAntToggle = new ToggleControlViewModel("CI-V out (ANT)", null, on => _transceiver.SetCivOutputForAntAsync(on));
            FunctionToggles.Add(_civOutAntToggle);
        }

        BuildIc705Controls();

        _transceiver.AgcTimeChanged += (_, code) =>
            Dispatcher.UIThread.Post(() => _agcTime?.SetFromValue(code));
        _transceiver.TuningStepChanged += (_, code) =>
            Dispatcher.UIThread.Post(() => _radioStep?.SetFromValue(code));
        _transceiver.XfcChanged += (_, on) =>
            Dispatcher.UIThread.Post(() => _xfcToggle?.SetFromValue(on));
        _transceiver.RxAntennaChanged += (_, on) =>
            Dispatcher.UIThread.Post(() => _rxAntToggle?.SetFromValue(on));
        _transceiver.CivOutputForAntChanged += (_, on) =>
            Dispatcher.UIThread.Post(() => _civOutAntToggle?.SetFromValue(on));
        _transceiver.DuplexOffsetChanged += (_, hz) =>
            Dispatcher.UIThread.Post(() => DuplexOffsetText = FormatOffsetMhz(hz));
        _transceiver.IndicatorsChanged += (_, _) =>
            Dispatcher.UIThread.Post(() =>
            {
                SquelchOpenLamp = _transceiver.SquelchOpen;
                ToneSquelchOpenLamp = _transceiver.ToneSquelchOpen;
                OverflowLamp = _transceiver.Overflow;
            });

        // The AGC time's seconds depend on the mode (AM has its own table), and the radio keeps
        // one time per AGC preset and mode, so ask again whenever either changes.
        _transceiver.ModeChanged += (_, mode) =>
            Dispatcher.UIThread.Post(() =>
            {
                _agcTime?.Relabel(c => AgcTimeConstants.Label(c, mode));
                if (IsConnected) _ = _transceiver.ReadAgcTimeAsync();
            });
        _transceiver.FunctionChanged += (_, e) =>
        {
            if (e.Sub == CivCommands.FuncAgc && IsConnected) _ = _transceiver.ReadAgcTimeAsync();
        };
    }

    /// Send the duplex offset typed in MHz (IC-705). Never keys the radio.
    [RelayCommand]
    private async Task SetDuplexOffset()
    {
        if (!IsConnected || !ShowDuplex) return;
        if (FrequencyEntry.TryParseDuplexOffsetMhz(DuplexOffsetInput, out long hz))
        {
            await _transceiver.SetDuplexOffsetAsync(hz);
            DuplexOffsetInput = "";
        }
        else
        {
            StatusMessage = "Couldn't read that offset. Type MHz, for example 0.600 or 5 (0 to 9.9999 MHz).";
        }
    }

    /// Ask the radio to say its S level, frequency and mode with its own voice (13 00).
    [RelayCommand]
    private Task AnnounceAll() => IsConnected ? _transceiver.AnnounceAsync(CivCommands.AnnounceAll) : Task.CompletedTask;

    /// Ask the radio to say its frequency and S level (13 01).
    [RelayCommand]
    private Task AnnounceFrequency() => IsConnected ? _transceiver.AnnounceAsync(CivCommands.AnnounceFreqS) : Task.CompletedTask;

    /// Ask the radio to say its mode (13 02).
    [RelayCommand]
    private Task AnnounceMode() => IsConnected ? _transceiver.AnnounceAsync(CivCommands.AnnounceMode) : Task.CompletedTask;

    private static string FormatOffsetMhz(long hz) =>
        (hz / 1_000_000.0).ToString("0.000#", CultureInfo.InvariantCulture) + " MHz";
}
