using IcomRigControl.CivEngine;

namespace IcomRigControl.RigModel;

/// <summary>
/// Group 1 of the "control every radio feature Icom documents" pass: the receive and transmit
/// controls Icom publishes a CI-V command for that the program did not use before. Every byte
/// comes from the IC-705 CI-V reference (2020-07-21) and the IC-7300MK2 CI-V reference; the
/// IC-7300 items are checked against its full manual §19. Which radio has which control is in
/// the Has… properties, so a control is only offered where the radio has it.
/// None of these key the radio.
/// </summary>
public partial class Transceiver
{
    // ── Which radio has what ─────────────────────────────────────────────────

    /// DUP−/DUP+ and the duplex offset (0F 10-12, 0C/0D): IC-705 only.
    public bool HasDuplex => Model == RadioModel.IC705;

    /// APF (16 32 + 14 05), IP+ (16 65), TX Inhibit (16 66) and RX ANT (12 00): IC-7300MK2 only.
    public bool HasMk2Extras => Model == RadioModel.IC7300MK2;

    // ── State ────────────────────────────────────────────────────────────────

    /// The duplex offset in Hz (IC-705, command 0C/0D).
    public long DuplexOffsetHz { get; private set; }

    /// The radio's own tuning-step code (command 10); see <see cref="RadioTuningSteps"/>.
    public byte? TuningStepCode { get; private set; }

    /// The selected AGC time-constant code 0-13 (command 1A 04); see <see cref="AgcTimeConstants"/>.
    public byte? AgcTimeCode { get; private set; }

    /// XFC: listen on the transmit frequency (command 1C 02).
    public bool XfcOn { get; private set; }

    /// Receive antenna on (IC-7300MK2, command 12 00).
    public bool RxAntennaOn { get; private set; }

    /// Squelch open (command 15 01).
    public bool SquelchOpen { get; private set; }

    /// Squelch open counting tone / DTCS squelch (command 15 05).
    public bool ToneSquelchOpen { get; private set; }

    /// The radio's OVF (overload) indicator is lit (command 15 07).
    public bool Overflow { get; private set; }

    public event EventHandler<long>? DuplexOffsetChanged;
    public event EventHandler<byte>? TuningStepChanged;
    public event EventHandler<byte>? AgcTimeChanged;
    public event EventHandler<bool>? XfcChanged;
    public event EventHandler<bool>? RxAntennaChanged;
    /// Raised when any of SquelchOpen / ToneSquelchOpen / Overflow changes.
    public event EventHandler? IndicatorsChanged;

    private int _indicatorCycle;

    // ── Setters and reads ────────────────────────────────────────────────────

    /// Set the duplex (repeater) offset, 0 to 9.9999 MHz in 100 Hz steps (IC-705 only;
    /// sends nothing on the IC-7300 family). The radio reports it back on the next read.
    public async Task SetDuplexOffsetAsync(long offsetHz, CancellationToken ct = default)
    {
        if (!HasDuplex) return;
        offsetHz = Math.Clamp(offsetHz, 0, 9_999_900) / 100 * 100;
        await _transport.WriteAsync(_builder.SetDuplexOffset(offsetHz), ct);
        DuplexOffsetHz = offsetHz;
        DuplexOffsetChanged?.Invoke(this, offsetHz);
    }

    /// Ask for the duplex offset (IC-705 only).
    public Task ReadDuplexOffsetAsync(CancellationToken ct = default) =>
        HasDuplex ? _transport.WriteAsync(_builder.ReadDuplexOffset(), ct) : Task.CompletedTask;

    /// Set the radio's own tuning step by its code (command 10).
    public async Task SetRadioTuningStepAsync(byte code, CancellationToken ct = default)
    {
        Hold(CivCommands.TuningStep);
        await _transport.WriteAsync(_builder.SetTuningStep(code), ct);
        TuningStepCode = code;
        TuningStepChanged?.Invoke(this, code);
    }

    /// Set the selected AGC time constant (command 1A 04, code 0-13).
    public async Task SetAgcTimeAsync(byte code, CancellationToken ct = default)
    {
        code = Math.Min(code, (byte)13);
        Hold(CivCommands.MemorySetMenu, CivCommands.AgcTimeSub);
        await _transport.WriteAsync(_builder.SetAgcTime(code), ct);
        AgcTimeCode = code;
        AgcTimeChanged?.Invoke(this, code);
    }

    /// Ask for the selected AGC time constant (it changes with the AGC preset and the mode).
    public Task ReadAgcTimeAsync(CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.ReadAgcTime(), ct);

    /// Turn XFC on or off (command 1C 02). Receive only; does not key the radio.
    public async Task SetXfcAsync(bool on, CancellationToken ct = default)
    {
        Hold(CivCommands.PttTunerStatus, CivCommands.XfcSub);
        await _transport.WriteAsync(_builder.SetXfc(on), ct);
        XfcOn = on;
        XfcChanged?.Invoke(this, on);
    }

    /// Turn the receive antenna on or off (IC-7300MK2 only, command 12 00).
    public async Task SetRxAntennaAsync(bool on, CancellationToken ct = default)
    {
        if (!HasMk2Extras) return;
        Hold(CivCommands.RxAntenna);
        await _transport.WriteAsync(_builder.SetRxAntenna(on), ct);
        RxAntennaOn = on;
        RxAntennaChanged?.Invoke(this, on);
    }

    /// Read every group-1 setting once (called from RefreshControlsAsync on connect).
    private async Task RefreshExtraControlsAsync(CancellationToken ct)
    {
        await _transport.WriteAsync(_builder.ReadTuningStep(), ct);
        await Task.Delay(20, ct);
        await ReadAgcTimeAsync(ct);
        await Task.Delay(20, ct);
        await _transport.WriteAsync(_builder.ReadXfc(), ct);
        if (HasDuplex)
        {
            await Task.Delay(20, ct);
            await ReadDuplexOffsetAsync(ct);
        }
        if (HasMk2Extras)
        {
            foreach (var sub in new[] { CivCommands.FuncApf, CivCommands.FuncIpPlus, CivCommands.FuncTxInhibit })
            {
                await Task.Delay(20, ct);
                await ReadFunctionAsync(sub, ct);
            }
            await Task.Delay(20, ct);
            await ReadLevelAsync(CivCommands.ApfPeak, ct);
            await Task.Delay(20, ct);
            await _transport.WriteAsync(_builder.ReadRxAntenna(), ct);
            await Task.Delay(20, ct);
            await ReadCivOutputForAntAsync(ct);
        }
        await Task.Delay(20, ct);
        await ReadScopeSettingsAsync(ct);
        await RefreshIc705ExtrasAsync(ct);
    }

    /// Ask for the squelch and OVF lights every other meter cycle. 15 05 (tone squelch) only
    /// matters in FM, so it is asked only there.
    private async Task WriteIndicatorReadsAsync(CancellationToken ct)
    {
        if (++_indicatorCycle % 2 != 0) return;
        await _transport.WriteAsync(_builder.ReadSquelchStatus(), ct);
        await _transport.WriteAsync(_builder.ReadOverflow(), ct);
        if (Mode.StartsWith("FM", StringComparison.Ordinal))
            await _transport.WriteAsync(_builder.ReadVariousSquelchStatus(), ct);
    }

    // ── Replies ──────────────────────────────────────────────────────────────

    /// Handle a reply for one of the group-1 controls. Returns true when it was one.
    private bool ApplyExtraFrame(CivFrame frame)
    {
        if (ApplyScopeSettingFrame(frame)) return true;
        if (ApplyKeyerMemoryFrame(frame)) return true;
        if (ApplyBandEdgeFrame(frame)) return true;
        if (ApplyIc705ExtraFrame(frame)) return true;
        if (ApplyOtherVfoFrame(frame)) return true;
        if (ApplyOddsFrame(frame)) return true;
        switch (frame.Command)
        {
            case CivCommands.ReadDuplexOffset when frame.Data.Length >= 3:
                DuplexOffsetHz = BcdCodec.DecodeDuplexOffset(frame.Data);
                DuplexOffsetChanged?.Invoke(this, DuplexOffsetHz);
                MarkFmOffsetRead();
                return true;

            case CivCommands.TuningStep when frame.Data.Length >= 1:
                TuningStepCode = (byte)BcdCodec.DecodeBcdByte(frame.Data[0]);
                TuningStepChanged?.Invoke(this, TuningStepCode.Value);
                return true;

            case CivCommands.MemorySetMenu when frame.SubCommand == CivCommands.AgcTimeSub && frame.Data.Length >= 1:
                AgcTimeCode = (byte)BcdCodec.DecodeBcdByte(frame.Data[0]);
                AgcTimeChanged?.Invoke(this, AgcTimeCode.Value);
                return true;

            case CivCommands.PttTunerStatus when frame.SubCommand == CivCommands.XfcSub && frame.Data.Length >= 1:
                XfcOn = frame.Data[0] == CivCommands.FuncOn;
                XfcChanged?.Invoke(this, XfcOn);
                return true;

            case CivCommands.RxAntenna when frame.SubCommand == CivCommands.RxAntennaSub && frame.Data.Length >= 1:
                RxAntennaOn = frame.Data[0] == CivCommands.FuncOn;
                RxAntennaChanged?.Invoke(this, RxAntennaOn);
                return true;

            case CivCommands.ReadMeter when frame.SubCommand == CivCommands.MeterSql && frame.Data.Length >= 1:
                SetIndicator(SquelchOpen, frame.Data[0] == 0x01, v => SquelchOpen = v);
                return true;

            case CivCommands.ReadMeter when frame.SubCommand == CivCommands.MeterVariousSql && frame.Data.Length >= 1:
                SetIndicator(ToneSquelchOpen, frame.Data[0] == 0x01, v => ToneSquelchOpen = v);
                return true;

            case CivCommands.ReadMeter when frame.SubCommand == CivCommands.MeterOvf && frame.Data.Length >= 1:
                SetIndicator(Overflow, frame.Data[0] == 0x01, v => Overflow = v);
                return true;
        }
        return false;
    }

    private void SetIndicator(bool current, bool value, Action<bool> setProperty)
    {
        if (current == value) return;
        setProperty(value);
        IndicatorsChanged?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>The radio's own tuning steps (command 10), per radio.</summary>
public static class RadioTuningSteps
{
    /// IC-705: codes 00-13 (IC-705 CI-V reference p.3).
    private static readonly (byte Code, string Label)[] Ic705 =
    {
        (0, "OFF (10/1 Hz)"), (1, "100 Hz"), (2, "500 Hz"), (3, "1 kHz"), (4, "5 kHz"),
        (5, "6.25 kHz"), (6, "8.33 kHz"), (7, "9 kHz"), (8, "10 kHz"), (9, "12.5 kHz"),
        (10, "20 kHz"), (11, "25 kHz"), (12, "50 kHz"), (13, "100 kHz"),
    };

    /// IC-7300MK2: codes 00-08 (MK2 CI-V reference p.4). The IC-7300 uses the same codes
    /// (IC-7300 full manual §19; Hamlib's ic7300 table agrees — community).
    private static readonly (byte Code, string Label)[] Ic7300Family =
    {
        (0, "OFF (10/1 Hz)"), (1, "100 Hz"), (2, "1 kHz"), (3, "5 kHz"), (4, "9 kHz"),
        (5, "10 kHz"), (6, "12.5 kHz"), (7, "20 kHz"), (8, "25 kHz"),
    };

    public static IReadOnlyList<(byte Code, string Label)> For(RadioModel model) =>
        model == RadioModel.IC705 ? Ic705 : Ic7300Family;
}

/// <summary>The AGC time constants behind command 1A 04 (the same table on all three radios:
/// IC-705 CI-V reference p.19, MK2 p.20).</summary>
public static class AgcTimeConstants
{
    private static readonly string[] SsbCwRtty =
        { "OFF", "0.1", "0.2", "0.3", "0.5", "0.8", "1.2", "1.6", "2.0", "2.5", "3.0", "4.0", "5.0", "6.0" };
    private static readonly string[] Am =
        { "OFF", "0.3", "0.5", "0.8", "1.2", "1.6", "2.0", "2.5", "3.0", "4.0", "5.0", "6.0", "7.0", "8.0" };

    /// The label for a code (0-13) in the given mode: "OFF" or seconds like "0.3 s".
    public static string Label(byte code, string mode)
    {
        var table = mode.StartsWith("AM", StringComparison.Ordinal) ? Am : SsbCwRtty;
        if (code >= table.Length) return "?";
        return code == 0 ? "OFF" : table[code] + " s";
    }
}
