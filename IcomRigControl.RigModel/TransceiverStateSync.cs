using System.Collections.Concurrent;
using IcomRigControl.CivEngine;

namespace IcomRigControl.RigModel;

// ── Keeping the program in step with the radio (state sync) ───────────────────
// Jim, 2026-12-24: whatever is changed on the radio must show in the program, and the
// other way round. The radio itself reports only frequency and mode by itself (CI-V
// Transceive, commands 00/01, and only when that radio menu setting is ON), so
// everything else has to be asked for. This loop asks again, a few settings at a time:
//
//   • every tick (default once a second): frequency (03), mode + filter (04), split (0F)
//     and the unselected VFO's frequency (25 01). This is also the fallback for a radio
//     whose CI-V Transceive is OFF.
//   • a rotating slice of the knobs and switches (levels 14, functions 16, attenuator 11,
//     RIT 21, tuner 1C 01, filter width 1A 03, AGC time 1A 04, tuning step 10, XFC, and
//     each radio's own extras), so the whole set is read every few seconds.
//
// A value the program has just sent is "held" for ReadbackHoldOff: the loop does not ask
// for it, and a reply for it that arrives meanwhile is ignored. A reply already on its way
// from before the change can then never snap a knob back while it is being turned.
//
// The selected VFO (A or B) has NO read command on any of the three radios: the IC-705
// CI-V Reference (p.4), the IC-7300MK2 CI-V Reference (p.4) and the IC-7300 manual 11a
// (p.19-3) list command 07 as set-only. So SelectedVfo is known only when the program
// chose it (Unknown otherwise); see SelectedVfo.
//
// Grounding for the split read (0F with no data, reply 0F <data>): IC-705 CI-V Reference
// p.4 "Read Split OFF setting 00 / ON 01 / DUP- 11 / DUP+ 12"; IC-7300MK2 CI-V Reference
// p.4 "Reads the ON/OFF status of the Split function (00=OFF, 01=ON)"; IC-7300 manual 11a
// p.19-3 "Read Split setting (00=OFF, 01=ON)". Read on the rendered pages and with
// pdftotext (2026-12-24); both agree.

/// Which VFO the radio is on, as far as the program knows (the radios cannot be asked).
public enum SelectedVfo { Unknown, A, B }

/// FM repeater direction as last read from the radio (IC-705 only).
public enum DuplexReading { Unknown, Simplex, Minus, Plus }

public partial class Transceiver
{
    private CancellationTokenSource? _syncCts;
    private Task? _syncTask;
    private int _syncCursor;

    // (command, sub, item) of a value the program wrote → when (Environment.TickCount64).
    private readonly ConcurrentDictionary<(byte Cmd, int Sub), long> _heldSince = new();

    /// How long a value the program just sent is protected from read-backs (default 1.5 s).
    public TimeSpan ReadbackHoldOff { get; set; } = TimeSpan.FromMilliseconds(1500);

    /// How many knobs and switches each sync tick reads, besides frequency/mode/split.
    public int SyncSliceSize { get; set; } = 10;

    /// True while the state-sync loop runs.
    public bool IsStateSyncRunning => _syncCts != null;

    /// The IF filter in use (1 = FIL1, 2 = FIL2, 3 = FIL3; 0 = not known yet), from the
    /// mode reply (04 / 01 carry mode + filter) or the program's own last choice.
    public int FilterNumber { get; private set; }

    /// Raised when <see cref="FilterNumber"/> changes.
    public event EventHandler<int>? FilterNumberChanged;

    /// The VFO the program last selected. The radios have no read for it, so a VFO
    /// change made on the radio's own front panel is not seen (Unknown at connect).
    public SelectedVfo SelectedVfo { get; private set; } = SelectedVfo.Unknown;

    /// Raised when the program selects VFO A or B.
    public event EventHandler<SelectedVfo>? SelectedVfoChanged;

    /// The FM repeater direction as read from the radio's split read (IC-705 only).
    public DuplexReading Duplex { get; private set; } = DuplexReading.Unknown;

    /// Raised when the radio reports a different duplex direction (IC-705 only).
    public event EventHandler<DuplexReading>? DuplexChanged;

    /// Start asking the radio for its settings again and again, so changes made on the
    /// radio show in the program. Safe to call twice (restarts).
    public void StartStateSync(TimeSpan? interval = null)
    {
        StopStateSync();
        var every = interval ?? TimeSpan.FromSeconds(1);
        var cts = new CancellationTokenSource();
        _syncCts = cts;
        _syncTask = Task.Run(() => StateSyncLoopAsync(every, cts.Token));
    }

    /// Stop the state-sync loop.
    public void StopStateSync()
    {
        _syncCts?.Cancel();
        _syncCts?.Dispose();
        _syncCts = null;
    }

    /// Ask for the split state (0F); the reply sets SplitOn (and Duplex on the IC-705).
    public Task ReadSplitAsync(CancellationToken ct = default) =>
        _transport.WriteAsync(_builder.ReadSplit(), ct);

    /// Remember that the program just wrote this value (see ReadbackHoldOff).
    private void Hold(byte cmd, int sub = -1) => _heldSince[(cmd, sub)] = Environment.TickCount64;

    /// True while a value the program wrote is still protected from read-backs.
    private bool IsHeld(byte cmd, int sub = -1)
    {
        if (!_heldSince.TryGetValue((cmd, sub), out var since)) return false;
        if (Environment.TickCount64 - since < (long)ReadbackHoldOff.TotalMilliseconds) return true;
        _heldSince.TryRemove((cmd, sub), out _);
        return false;
    }

    private void SetSelectedVfo(SelectedVfo vfo)
    {
        SelectedVfo = vfo;
        SelectedVfoChanged?.Invoke(this, vfo);
    }

    private void ApplyFilterNumber(int filter)
    {
        if (filter is < 1 or > 3 || filter == FilterNumber) return;
        FilterNumber = filter;
        FilterNumberChanged?.Invoke(this, filter);
    }

    /// Handle a split read reply (0F <data>). Returns true when it was one.
    private bool ApplySplitReadFrame(CivFrame frame)
    {
        if (frame.Command != CivCommands.SplitControl || frame.Data.Length < 1) return false;
        if (IsHeld(CivCommands.SplitControl)) return true;
        byte v = frame.Data[0];
        bool split = v == CivCommands.SplitOn;
        // 10 = simplex (IC-705 reference, command 0F): also no split. It used to be ignored, so a
        // DUP- shown once never went back to simplex if the radio answered 10 rather than 00.
        if ((v is CivCommands.SplitOff or CivCommands.SplitOn or CivCommands.DuplexSimplex) && HasDuplex)
            SetDuplex(DuplexReading.Simplex);
        else if (v == CivCommands.DuplexMinus) SetDuplex(DuplexReading.Minus);
        else if (v == CivCommands.DuplexPlus) SetDuplex(DuplexReading.Plus);
        else if (v != CivCommands.SplitOff && v != CivCommands.SplitOn) return true; // unknown code: ignore
        if (HasDuplex) MarkFmDuplexRead();

        if (split != SplitOn)
        {
            SplitOn = split;
            SplitChanged?.Invoke(this, split);
        }
        return true;
    }

    private void SetDuplex(DuplexReading d)
    {
        if (d == Duplex) return;
        Duplex = d;
        DuplexChanged?.Invoke(this, d);
    }

    /// The reads the loop rotates through, a slice per tick. Built per radio model.
    private List<(byte Cmd, int Sub, Func<CancellationToken, Task> Read)> SyncReads()
    {
        var list = new List<(byte, int, Func<CancellationToken, Task>)>();
        foreach (var s in ControlLevelSubs)
            list.Add((CivCommands.SetReadLevel, s, ct => ReadLevelAsync(s, ct)));
        foreach (var s in ControlFunctionSubs)
            list.Add((CivCommands.SetReadFunction, s, ct => ReadFunctionAsync(s, ct)));
        list.Add((CivCommands.Attenuator, -1, ReadAttenuatorAsync));
        list.Add((CivCommands.MemorySetMenu, CivCommands.FilterWidthSub, ReadFilterWidthAsync));
        list.Add((CivCommands.RitDeltaTx, -1, RefreshRitAsync));
        list.Add((CivCommands.PttTunerStatus, -1, ReadTunerAsync));
        list.Add((CivCommands.MemorySetMenu, CivCommands.AgcTimeSub, ReadAgcTimeAsync));
        list.Add((CivCommands.TuningStep, -1, ct => _transport.WriteAsync(_builder.ReadTuningStep(), ct)));
        list.Add((CivCommands.PttTunerStatus, CivCommands.XfcSub, ct => _transport.WriteAsync(_builder.ReadXfc(), ct)));
        if (HasDuplex)
            list.Add((CivCommands.ReadDuplexOffset, -1, ReadDuplexOffsetAsync));
        if (HasMk2Extras)
        {
            foreach (var s in new[] { CivCommands.FuncApf, CivCommands.FuncIpPlus, CivCommands.FuncTxInhibit })
                list.Add((CivCommands.SetReadFunction, s, ct => ReadFunctionAsync(s, ct)));
            list.Add((CivCommands.SetReadLevel, CivCommands.ApfPeak, ct => ReadLevelAsync(CivCommands.ApfPeak, ct)));
            list.Add((CivCommands.RxAntenna, -1, ct => _transport.WriteAsync(_builder.ReadRxAntenna(), ct)));
        }
        if (HasIc705Extras)
        {
            foreach (var s in new[] { CivCommands.FuncDigitalSquelch, CivCommands.FuncToneSquelchType })
                list.Add((CivCommands.SetReadFunction, s, ct => ReadFunctionAsync(s, ct)));
        }
        if (HasOtherVfoDetails)
        {
            // The IC-705 frequency area: the other VFO's mode, and the tones of the VFO in use.
            list.Add((CivCommands.UnselVfoMode, -1, ReadUnselectedVfoModeAsync));
            list.Add((CivCommands.ToneFrequency, CivCommands.ToneRepeater,
                      ct => _transport.WriteAsync(_builder.ReadRepeaterToneFrequency(), ct)));
            list.Add((CivCommands.ToneFrequency, CivCommands.ToneSquelch,
                      ct => _transport.WriteAsync(_builder.ReadToneSquelchFrequency(), ct)));
        }
        return list;
    }

    private async Task StateSyncLoopAsync(TimeSpan interval, CancellationToken ct)
    {
        var reads = SyncReads();
        while (!ct.IsCancellationRequested)
        {
            try
            {
                // The Tune window's fast Po + SWR poll gets the link to itself.
                if (!(IsPolling && PollSet == MeterPollSet.Tune))
                    await SyncTickAsync(reads, ct);
            }
            catch (OperationCanceledException) { break; }
            catch { /* a failed read must never stop the loop (P6) */ }

            try { await Task.Delay(interval, ct); }
            catch (OperationCanceledException) { break; }
        }
    }

    /// One tick: frequency, mode, split and the other VFO, then the next slice of settings.
    internal async Task SyncTickAsync(List<(byte Cmd, int Sub, Func<CancellationToken, Task> Read)> reads,
                                      CancellationToken ct)
    {
        if (!IsHeld(CivCommands.ReadFrequency))
            await _transport.WriteAsync(_builder.ReadFrequency(), ct);
        if (!IsHeld(CivCommands.ReadMode))
            await _transport.WriteAsync(_builder.ReadMode(), ct);
        if (!IsHeld(CivCommands.SplitControl))
            await ReadSplitAsync(ct);
        await _transport.WriteAsync(_builder.ReadUnselectedVfoFrequency(), ct);

        int n = Math.Min(Math.Max(1, SyncSliceSize), reads.Count);
        for (int i = 0; i < n; i++)
        {
            var (cmd, sub, read) = reads[_syncCursor % reads.Count];
            _syncCursor = (_syncCursor + 1) % reads.Count;
            if (IsHeld(cmd, sub)) continue;
            await Task.Delay(15, ct);   // space the frames so the bus is never flooded
            await read(ct);
        }
    }

    /// Run one sync tick now (tests, and a caller that wants an immediate refresh).
    public Task SyncOnceAsync(CancellationToken ct = default) => SyncTickAsync(SyncReads(), ct);
}
