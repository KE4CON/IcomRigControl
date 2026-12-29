using System;
using System.Threading;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;

namespace IcomRigControl.RigModel;

/// <summary>
/// What the IC-705 can tell us about each VFO, for the Console's IC-705 frequency area (Jim,
/// 2026-12-24): the other (unselected) VFO's mode (26 01, beside its frequency 25 01), and the
/// repeater and tone squelch tone frequencies of the VFO in use (1B 00 / 1B 01).
///
/// Grounding: the IC-705 CI-V Reference gives a "selected or unselected" form only for commands
/// 25 (frequency) and 26 (mode, data, filter). Tones (1B), tone on/off (16 42 / 16 43), duplex
/// (0F) and the duplex offset (0D) describe the VFO in use only, so the program never knows the
/// other VFO's tone or offset unless it saw them while that VFO was in use (see Services
/// VfoRecall). Nothing here keys the radio, and the program never swaps VFOs to read them.
/// IC-705 only: the IC-7300 / IC-7300MK2 keep their own layout.
/// </summary>
public partial class Transceiver
{
    /// The other VFO's mode (for example "FM"), once read; empty until then.
    public string UnselectedVfoMode { get; private set; } = string.Empty;

    /// The other VFO's data-mode flag (USB-D and the like), once read.
    public bool UnselectedVfoDataMode { get; private set; }

    /// The repeater (transmit) tone of the VFO in use, in Hz, once read or sent.
    public double? RepeaterToneHz { get; private set; }

    /// The tone squelch (receive) tone of the VFO in use, in Hz, once read or sent.
    public double? ToneSquelchHz { get; private set; }

    public event EventHandler<string>? UnselectedVfoModeChanged;
    public event EventHandler? ToneFrequenciesChanged;

    /// Raised after each reply that carries one of the FM repeater settings of the VFO in use
    /// (duplex, offset, tone on/off, tone squelch on/off, either tone), changed or not.
    public event EventHandler? FmSettingRead;

    private int _fmReadMask;
    private const int FmDuplex = 1, FmOffset = 2, FmToneOn = 4, FmToneSquelchOn = 8, FmTone = 16,
                      FmToneSquelch = 32, FmAll = 63;

    /// True once every FM repeater setting has been read since the VFO in use last changed
    /// frequency, so the values really belong to this frequency (not to the VFO used before a
    /// swap). The IC-705 frequency area shows and remembers them only then.
    public bool FmSettingsCurrent => HasOtherVfoDetails && Volatile.Read(ref _fmReadMask) == FmAll;

    /// Ask for every FM repeater setting of the VFO in use now (0F, 0D, 16 42, 16 43, 1B 00,
    /// 1B 01). Reads only; never keys.
    public async Task ReadFmSettingsAsync(CancellationToken ct = default)
    {
        if (!HasOtherVfoDetails) return;
        await ReadSplitAsync(ct);
        await ReadDuplexOffsetAsync(ct);
        await ReadFunctionAsync(CivCommands.FuncRepeaterTone, ct);
        await ReadFunctionAsync(CivCommands.FuncToneSquelch, ct);
        await ReadToneFrequenciesAsync(ct);
    }

    // The VFO in use moved: its FM settings must be read again before they count.
    private void ForgetFmSettingsRead() => Interlocked.Exchange(ref _fmReadMask, 0);

    private void MarkFmRead(int bit)
    {
        if (!HasOtherVfoDetails) return;
        int old, now;
        do { old = _fmReadMask; now = old | bit; }
        while (Interlocked.CompareExchange(ref _fmReadMask, now, old) != old);
        FmSettingRead?.Invoke(this, EventArgs.Empty);
    }

    private void MarkFmFunctionRead(byte sub)
    {
        if (sub == CivCommands.FuncRepeaterTone) MarkFmRead(FmToneOn);
        else if (sub == CivCommands.FuncToneSquelch) MarkFmRead(FmToneSquelchOn);
    }

    private void MarkFmDuplexRead() => MarkFmRead(FmDuplex);
    private void MarkFmOffsetRead() => MarkFmRead(FmOffset);

    /// True where the other VFO's mode and the tones are read for the IC-705 frequency area.
    public bool HasOtherVfoDetails => Model == RadioModel.IC705;

    public Task ReadUnselectedVfoModeAsync(CancellationToken ct = default) =>
        HasOtherVfoDetails ? _transport.WriteAsync(_builder.ReadUnselectedModeWithData(), ct) : Task.CompletedTask;

    public async Task ReadToneFrequenciesAsync(CancellationToken ct = default)
    {
        if (!HasOtherVfoDetails) return;
        await _transport.WriteAsync(_builder.ReadRepeaterToneFrequency(), ct);
        await _transport.WriteAsync(_builder.ReadToneSquelchFrequency(), ct);
    }

    /// Handle a 26 01 or 1B 00 / 1B 01 reply. Returns true when it was one.
    private bool ApplyOtherVfoFrame(CivFrame frame)
    {
        // 26 is not in the parser's sub-command set, so the 00/01 selector is Data[0].
        if (frame.Command == CivCommands.UnselVfoMode && frame.Data.Length >= 3
            && frame.Data[0] == CivCommands.VfoUnselected)
        {
            var mode = ModeCodeToString(frame.Data[1]);
            bool data = frame.Data[2] == 0x01;
            if (mode != UnselectedVfoMode || data != UnselectedVfoDataMode)
            {
                UnselectedVfoMode = mode;
                UnselectedVfoDataMode = data;
                UnselectedVfoModeChanged?.Invoke(this, mode);
            }
            return true;
        }
        if (frame.Command == CivCommands.ToneFrequency && frame.Data.Length >= 3
            && frame.SubCommand is CivCommands.ToneRepeater or CivCommands.ToneSquelch)
        {
            double hz = BcdCodec.DecodeCtcssTone(frame.Data);
            bool repeater = frame.SubCommand == CivCommands.ToneRepeater;
            bool changed = repeater ? RepeaterToneHz != hz : ToneSquelchHz != hz;
            if (repeater) RepeaterToneHz = hz; else ToneSquelchHz = hz;
            if (changed) ToneFrequenciesChanged?.Invoke(this, EventArgs.Empty);
            MarkFmRead(repeater ? FmTone : FmToneSquelch);
            return true;
        }
        return false;
    }

    // ── Seeing an A/B change made on the radio itself ───────────────────────
    // 07 has no read form, so SelectedVfo is only the program's own choice. When the two VFO
    // frequencies are seen to exchange places (the VFO in use now has the other's frequency and the
    // other has the old one) and the program did not swap or select a VFO itself, someone pressed
    // A/B (or A⇄B) on the radio: the letter is no longer known, so it goes back to Unknown rather
    // than show a wrong letter. Two VFOs on the same frequency cannot be told apart this way.
    private long _pairMainHz = -1, _pairOtherHz = -1;
    private volatile bool _vfoChangedByProgram;

    private void NoteVfoChangedByProgram() => _vfoChangedByProgram = true;

    /// Called after each other-VFO (25 01) reply, which follows the 03 read in every sync tick.
    private void CheckVfoExchange()
    {
        long main = FrequencyHz, other = UnselectedVfoFrequencyHz;
        bool exchanged = _pairMainHz > 0 && main != other && main == _pairOtherHz && other == _pairMainHz;
        if (exchanged && !_vfoChangedByProgram && SelectedVfo != SelectedVfo.Unknown)
            SetSelectedVfo(SelectedVfo.Unknown);
        _vfoChangedByProgram = false;
        _pairMainHz = main;
        _pairOtherHz = other;
    }

    // A tone the program sends is known at once (the radio is not asked again).
    private void NoteToneSent(bool repeater, double hz)
    {
        if (repeater) RepeaterToneHz = hz; else ToneSquelchHz = hz;
        ToneFrequenciesChanged?.Invoke(this, EventArgs.Empty);
    }
}
