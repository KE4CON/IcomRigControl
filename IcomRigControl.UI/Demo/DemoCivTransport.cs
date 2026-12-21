using IcomRigControl.CivEngine;

namespace IcomRigControl.UI.Demo;

/// <summary>
/// A fake ICivTransport that simulates a live radio for UI development and
/// demoing without hardware. Responds to reads with plausible, slightly
/// wandering values so the dashboard looks alive.
/// </summary>
public class DemoCivTransport : ICivTransport
{
    private readonly Random _rng = new();
    private long _frequencyHz = 14_074_000;
    private long _unselVfoHz = 14_079_000; // split transmit (unselected) VFO — 5 kHz up by default
    private byte _modeCode = 0x01; // USB
    private int _selectedMemoryChannel = 0;
    private bool _scopeOn = false;

    // Scope state the demo tracks so the waveform header it sends reflects what the
    // app set: Center/Fixed mode (27 14), ± half-span (27 15), reference level (27 19).
    private byte _scopeMode = 0x00;            // 00=Center, 01=Fixed
    private long _scopeSpanHalfHz = 25_000;    // ±25 kHz -> 50 kHz full display
    private double _scopeRefDb = 0.0;
    // Fixed-mode edges: pinned once, when Fixed mode is entered, to a static 100 kHz
    // window snapped to the operating frequency. Unlike Center mode they do NOT follow
    // tuning — that is the whole point of Fixed mode, and it lets the no-hardware demo
    // show the fixed axis staying put while the frequency marker moves across it. The
    // 100 kHz width also differs from the Center-mode ± half-span (50 kHz), so the demo
    // would reveal any regression of the "27 15 must not clobber the Fixed width" fix.
    private long _fixedLowerHz;
    private long _fixedHigherHz;

    // Fixed demo "signals" that stay at the same position across sweeps,
    // like real transmissions do, so the waterfall shows recognizable
    // vertical streaks instead of random flicker.
    private readonly (int center, int width, int baseHeight)[] _demoSignals =
    {
        (80, 6, 200),
        (220, 4, 160),
        (340, 8, 220),
        (410, 3, 130),
    };

    private static readonly Dictionary<int, (long freq, byte mode)> _demoMemories = new()
    {
        { 1,  (14_074_000, 0x01) },
        { 2,  (7_074_000,  0x01) },
        { 3,  (146_520_000, 0x05) },
        { 4,  (28_074_000, 0x01) },
        { 5,  (3_573_000,  0x03) },
        { 10, (50_313_000, 0x01) },
    };

    // SET-menu (1A 05) item values the demo radio "remembers": a write stores the value,
    // a bare read echoes it back, so the Radio Menu screen is demoable without hardware.
    private readonly Dictionary<(byte Hi, byte Lo), byte[]> _demoSetItems = new();
    private readonly Dictionary<byte, byte[]> _demoRit = new(); // command 21 sub -> stored value
    private byte _demoFilterWidthBcd = 0x34;
    private bool _demoTunerOn; // command 1C 01 antenna-tuner state

    public bool IsOpen { get; private set; }
    public event EventHandler<byte[]>? DataReceived;

    public Task OpenAsync(CancellationToken ct = default)
    {
        IsOpen = true;
        SimulateReply(BuildModeReply());
        return Task.CompletedTask;
    }

    public Task CloseAsync()
    {
        IsOpen = false;
        return Task.CompletedTask;
    }

    public Task WriteAsync(byte[] data, CancellationToken ct = default)
    {
        if (data.Length < 5) return Task.CompletedTask;

        byte command = data[4];
        byte? subCommand = data.Length > 5 && data[^1] == CivCommands.EndOfMessage && data.Length > 6
            ? data[5]
            : null;

        switch (command)
        {
            case CivCommands.SetFrequency:
                if (data.Length >= 10)
                {
                    var freqBytes = data[5..10];
                    _frequencyHz = BcdCodec.DecodeFrequency(freqBytes);
                }
                SimulateReply(BuildFreqReply());
                break;

            case CivCommands.SetMode:
                if (data.Length >= 6)
                {
                    _modeCode = data[5];
                }
                SimulateReply(BuildModeReply());
                break;

            case CivCommands.SelectMemory:
                if (data.Length >= 7)
                {
                    byte bcd = data[6];
                    _selectedMemoryChannel = ((bcd >> 4) * 10) + (bcd & 0x0F);
                }
                else
                {
                    _selectedMemoryChannel = 0;
                }
                break;

            case CivCommands.ReadFrequency:
                if (_selectedMemoryChannel > 0 && _demoMemories.TryGetValue(_selectedMemoryChannel, out var mem))
                {
                    _frequencyHz = mem.freq;
                    _modeCode = mem.mode;
                    SimulateReply(BuildFreqReply());
                }
                else if (_selectedMemoryChannel > 0)
                {
                    // Empty channel — no reply
                }
                else
                {
                    SimulateReply(BuildFreqReply());
                }
                break;

            case CivCommands.ReadMeter:
                SimulateReply(BuildMeterReply(subCommand ?? 0x00));
                break;

            case CivCommands.ReadMode:
                SimulateReply(BuildModeReply());
                break;

            // Unselected (split transmit) VFO frequency (command 25 01): a write stores it,
            // a bare read echoes it back as 25 01 + 5-byte BCD.
            case CivCommands.UnselVfoFreq when subCommand == CivCommands.VfoUnselected:
                if (data.Length >= 12)
                {
                    _unselVfoHz = BcdCodec.DecodeFrequency(data[6..11]);
                }
                else
                {
                    var frame = new List<byte> { 0xFE, 0xFE, 0xE0, 0x94, CivCommands.UnselVfoFreq, CivCommands.VfoUnselected };
                    frame.AddRange(BcdCodec.EncodeFrequency(_unselVfoHz));
                    frame.Add(0xFD);
                    SimulateReply(frame.ToArray());
                }
                break;

            // SET-menu item (1A 05 <hi> <lo> [value]): a frame with a value stores it; a
            // bare read frame echoes the stored value back (or 0x00 if never set).
            case CivCommands.MemorySetMenu when subCommand == CivCommands.GpsSetSub && data.Length >= 9:
                {
                    byte hi = data[6], lo = data[7];
                    if (data.Length > 9)                       // write: …1A 05 hi lo value… FD
                    {
                        _demoSetItems[(hi, lo)] = data[8..^1];
                    }
                    else                                       // read: …1A 05 hi lo FD
                    {
                        var val = _demoSetItems.TryGetValue((hi, lo), out var v) ? v : new byte[] { 0x00 };
                        var reply = new byte[8 + val.Length + 1];
                        reply[0] = 0xFE; reply[1] = 0xFE; reply[2] = 0xE0; reply[3] = 0x94;
                        reply[4] = CivCommands.MemorySetMenu; reply[5] = CivCommands.GpsSetSub;
                        reply[6] = hi; reply[7] = lo;
                        val.CopyTo(reply, 8);
                        reply[^1] = 0xFD;
                        SimulateReply(reply);
                    }
                }
                break;

            // Selected filter width (1A 03 [index]): store a write, echo a read. 0x34 = index 34 =
            // 3.0 kHz in SSB until changed (a believable FIL1 width; demo only, never sent to a radio).
            case CivCommands.MemorySetMenu when subCommand == CivCommands.FilterWidthSub:
                if (data.Length > 7) _demoFilterWidthBcd = data[6];
                else SimulateReply(new byte[]
                {
                    0xFE, 0xFE, 0xE0, 0x94, CivCommands.MemorySetMenu, CivCommands.FilterWidthSub, _demoFilterWidthBcd, 0xFD,
                });
                break;

            // Band-stacking register read (1A 01 <band> <reg>): reply with a believable
            // stored freq+mode so Recall is demoable without hardware.
            case CivCommands.MemorySetMenu when subCommand == CivCommands.BandStackingSub && data.Length >= 9:
                {
                    byte band = data[6], reg = data[7];
                    long demoHz = DemoBandStackFreq(band) + (reg - 1) * 3_000L;
                    var f = BcdCodec.EncodeFrequency(demoHz);
                    SimulateReply(new byte[]
                    {
                        0xFE, 0xFE, 0xE0, 0x94, CivCommands.MemorySetMenu, CivCommands.BandStackingSub,
                        band, reg, f[0], f[1], f[2], f[3], f[4], 0x01 /*USB*/, 0x01 /*FIL1*/, 0xFD,
                    });
                }
                break;

            // Antenna tuner (command 1C 01 [value]): store a write (02 Tune -> on), echo a read.
            case CivCommands.PttTunerStatus when subCommand == CivCommands.TunerStatusSub:
                if (data.Length > 7)                            // write: value present
                {
                    byte v = data[6];
                    _demoTunerOn = v != CivCommands.TunerOff;    // 00=off, 01=on, 02=tune->on
                }
                else                                            // read: echo
                {
                    SimulateReply(new byte[] { 0xFE, 0xFE, 0xE0, 0x94, CivCommands.PttTunerStatus,
                        CivCommands.TunerStatusSub, (byte)(_demoTunerOn ? CivCommands.TunerOn : CivCommands.TunerOff), 0xFD });
                }
                break;

            // RIT / delta-TX (command 21 <sub> [value]): store a write, echo a read.
            case CivCommands.RitDeltaTx when subCommand.HasValue:
                {
                    byte sub = subCommand.Value;
                    if (data.Length > 7)                        // write: value between sub and FD
                    {
                        _demoRit[sub] = data[6..^1];
                    }
                    else                                        // read: echo stored (or default)
                    {
                        var val = _demoRit.TryGetValue(sub, out var v)
                            ? v
                            : (sub == CivCommands.RitFrequencySub
                                ? new byte[] { 0x00, 0x00, 0x00 }
                                : new byte[] { 0x00 });
                        var reply = new byte[6 + val.Length + 1];
                        reply[0] = 0xFE; reply[1] = 0xFE; reply[2] = 0xE0; reply[3] = 0x94;
                        reply[4] = CivCommands.RitDeltaTx; reply[5] = sub;
                        val.CopyTo(reply, 6);
                        reply[^1] = 0xFD;
                        SimulateReply(reply);
                    }
                }
                break;

            case CivCommands.ScopeControl when subCommand == 0x10:
                if (data.Length >= 7)
                {
                    _scopeOn = data[6] == 0x01;
                }
                break;

            case CivCommands.ScopeControl when subCommand == 0x11:
                break;

            case CivCommands.ScopeControl when subCommand == 0x00:
                SimulateReply(BuildWaveformReply());
                break;

            // Scope span (27 15): a frame with a payload sets the ± half-span; a
            // bare read frame asks for it.
            case CivCommands.ScopeControl when subCommand == 0x15:
                {
                    var payload = ScopePayload(data);
                    if (payload.Length >= 6)
                        _scopeSpanHalfHz = BcdCodec.DecodeScopeSpanHz(payload);
                    else
                        SimulateReply(BuildScopeReply(0x15, BcdCodec.EncodeScopeSpanHz(_scopeSpanHalfHz)));
                }
                break;

            // Scope Center/Fixed mode (27 14): 2-byte 00/mode set, or read.
            case CivCommands.ScopeControl when subCommand == 0x14:
                {
                    var payload = ScopePayload(data);
                    if (payload.Length >= 2)
                    {
                        byte prev = _scopeMode;
                        _scopeMode = payload[1];
                        bool wasFixed = prev is 0x01 or 0x03;
                        bool nowFixed = _scopeMode is 0x01 or 0x03;
                        // Entering Fixed mode: pin a static 100 kHz window to the current
                        // frequency. It stays put while the operator tunes within it.
                        if (nowFixed && !wasFixed)
                        {
                            _fixedLowerHz = (_frequencyHz / 100_000) * 100_000;
                            _fixedHigherHz = _fixedLowerHz + 100_000;
                        }
                    }
                    else
                        SimulateReply(BuildScopeReply(0x14, new byte[] { 0x00, _scopeMode }));
                }
                break;

            // Scope reference level (27 19): 4-byte set, or read.
            case CivCommands.ScopeControl when subCommand == 0x19:
                {
                    var payload = ScopePayload(data);
                    if (payload.Length >= 4)
                        _scopeRefDb = BcdCodec.DecodeScopeRefLevel(payload);
                    else
                        SimulateReply(BuildScopeReply(0x19, BcdCodec.EncodeScopeRefLevel(_scopeRefDb)));
                }
                break;
        }

        return Task.CompletedTask;
    }

    private byte[] BuildFreqReply()
    {
        var freqBytes = BcdCodec.EncodeFrequency(_frequencyHz);
        var frame = new List<byte> { 0xFE, 0xFE, 0xE0, 0x94, CivCommands.ReadFrequency };
        frame.AddRange(freqBytes);
        frame.Add(0xFD);
        return frame.ToArray();
    }

    private byte[] BuildModeReply()
    {
        return new byte[] { 0xFE, 0xFE, 0xE0, 0x94, CivCommands.ReadMode, _modeCode, 0x01, 0xFD };
    }

    private byte[] BuildMeterReply(byte subCommand)
    {
        int raw = subCommand switch
        {
            CivCommands.MeterSMeter => _rng.Next(90, 130),
            CivCommands.MeterPower  => _rng.Next(200, 230),
            CivCommands.MeterSwr    => _rng.Next(0, 20),
            CivCommands.MeterAlc    => _rng.Next(20, 60),
            CivCommands.MeterVd     => _rng.Next(200, 215),
            CivCommands.MeterId     => _rng.Next(40, 90),
            _ => 0
        };

        byte hi = (byte)(raw / 100);
        byte lo = (byte)(raw % 100);
        byte b0 = (byte)(((hi / 10) << 4) | (hi % 10));
        byte b1 = (byte)(((lo / 10) << 4) | (lo % 10));

        return new byte[] { 0xFE, 0xFE, 0xE0, 0x94, CivCommands.ReadMeter, subCommand, b0, b1, 0xFD };
    }

    private byte[] BuildWaveformReply()
    {
        // Textured noise floor: a slowly-undulating base (neighboring bins
        // correlate, like real receiver noise) with fine per-bin fuzz on top,
        // NOT flat random — a real scope's floor has a gentle rolling texture.
        var data = new byte[475];
        double floor = 14;
        for (int i = 0; i < data.Length; i++)
        {
            floor += (_rng.NextDouble() - 0.5) * 3.0;         // slow random walk
            floor = Math.Clamp(floor, 9, 20);
            data[i] = (byte)Math.Clamp((int)Math.Round(floor) + _rng.Next(-2, 4), 0, 255);
        }

        foreach (var (center, width, baseHeight) in _demoSignals)
        {
            // Small random jitter in strength so it's not perfectly static,
            // but the position never moves — that's what makes it look real.
            int height = Math.Clamp(baseHeight + _rng.Next(-15, 15), 0, 255);
            int core = Math.Max(1, width);   // occupied-bandwidth half-width

            // A real signal isn't a smooth envelope — it's a CLUSTER of fine
            // spectral spikes (voice/data energy) that flicker independently
            // inside its bandwidth, on a ragged baseline, with noisy skirts.
            // Build it that way so the waterfall looks alive and jagged, never a
            // geometric cone. (The real radio streams genuine data; this just
            // makes the no-hardware demo honest about what a signal looks like.)

            // 1) Ragged baseline + noisy skirts across the occupied band, so the
            //    spikes read as one coherent signal, not scattered dots.
            double skirt = width * 1.3;
            int reach = core + (int)Math.Ceiling(skirt);
            for (int x = Math.Max(0, center - reach); x < Math.Min(data.Length, center + reach); x++)
            {
                int dist = Math.Abs(x - center);
                double baseLevel;
                if (dist <= core)
                    baseLevel = height * (0.30 + _rng.NextDouble() * 0.25);   // 30-55%, uneven
                else
                {
                    double t = (dist - core) / skirt;                        // 0 at edge -> 1 far out
                    baseLevel = height * 0.45 * (1.0 - t) - _rng.Next(0, 10); // noisy fall to floor
                }
                data[x] = (byte)Math.Clamp(Math.Max(data[x], (int)Math.Round(baseLevel)), 0, 255);
            }

            // 2) Sharp spectral components ON TOP, at random spots across the
            //    band, each its own height — the jagged peaks of real energy.
            int components = Math.Max(3, core + 1);
            for (int c = 0; c < components; c++)
            {
                int peakPos = center + _rng.Next(-core, core + 1);
                int peakHeight = (int)(height * (0.55 + _rng.NextDouble() * 0.45)); // 55-100%
                int peakWidth = _rng.Next(1, 3);                                     // narrow
                for (int x = Math.Max(0, peakPos - peakWidth); x <= Math.Min(data.Length - 1, peakPos + peakWidth); x++)
                {
                    int d = Math.Abs(x - peakPos);
                    int v = peakHeight - d * (peakHeight / (peakWidth + 1)) - _rng.Next(0, 8);
                    data[x] = (byte)Math.Clamp(Math.Max(data[x], v), 0, 255);
                }
            }
        }

        // Emit a real structured LAN-style waveform frame (grounded on the CI-V
        // reference p.26): ① VFO=00, ② current division=01, ③ max division=01 (LAN,
        // single frame), ④ mode, ⑤ 10-byte geometry (Center: centre + span; Fixed:
        // lower + higher edge), ⑥ out-of-range=00, then the 475 data points.
        byte[] geo = new byte[10];
        if (_scopeMode == 0x00 || _scopeMode == 0x02) // Center / Scroll-C
        {
            Array.Copy(BcdCodec.EncodeFrequency(_frequencyHz), 0, geo, 0, 5);
            Array.Copy(BcdCodec.EncodeFrequency(_scopeSpanHalfHz), 0, geo, 5, 5);
        }
        else // Fixed / Scroll-F: a static window that does NOT move with tuning.
        {
            // Lazily pin the window if we somehow entered Fixed without a 27 14 set.
            if (_fixedHigherHz <= _fixedLowerHz)
            {
                _fixedLowerHz = (_frequencyHz / 100_000) * 100_000;
                _fixedHigherHz = _fixedLowerHz + 100_000;
            }
            Array.Copy(BcdCodec.EncodeFrequency(Math.Max(0, _fixedLowerHz)), 0, geo, 0, 5);
            Array.Copy(BcdCodec.EncodeFrequency(_fixedHigherHz), 0, geo, 5, 5);
        }

        var frame = new List<byte> { 0xFE, 0xFE, 0xE0, 0x94, CivCommands.ScopeControl, 0x00 };
        frame.Add(0x00);        // ① selected VFO
        frame.Add(0x01);        // ② current division
        frame.Add(0x01);        // ③ max division (LAN single frame)
        frame.Add(_scopeMode);  // ④ scope mode
        frame.AddRange(geo);    // ⑤ geometry (10 bytes)
        frame.Add(0x00);        // ⑥ in range
        frame.AddRange(data);   // ⑦ 475 waveform points
        frame.Add(0xFD);
        return frame.ToArray();
    }

    /// The scope sub-command payload (the bytes after FE FE dst src 27 sub, before
    /// the trailing FD). Empty for a bare read frame.
    private static byte[] ScopePayload(byte[] frame)
    {
        // frame = FE FE dst src 27 sub [payload...] FD
        if (frame.Length <= 7) return Array.Empty<byte>();
        return frame[6..^1];
    }

    private static byte[] BuildScopeReply(byte subCommand, byte[] payload)
    {
        var frame = new List<byte> { 0xFE, 0xFE, 0xE0, 0x94, CivCommands.ScopeControl, subCommand };
        frame.AddRange(payload);
        frame.Add(0xFD);
        return frame.ToArray();
    }

    private void SimulateReply(byte[] frame)
    {
        _ = Task.Run(async () =>
        {
            await Task.Delay(20);
            DataReceived?.Invoke(this, frame);
        });
    }

    // A representative stored frequency per band-stacking band code, for the demo echo.
    private static long DemoBandStackFreq(byte band) => band switch
    {
        0x01 => 1_840_000, 0x02 => 3_573_000, 0x03 => 7_074_000, 0x04 => 10_136_000,
        0x05 => 14_074_000, 0x06 => 18_100_000, 0x07 => 21_074_000, 0x08 => 24_915_000,
        0x09 => 28_074_000, 0x0A => 50_313_000, 0x0D => 144_200_000, 0x0E => 432_100_000,
        _ => 14_074_000, // GENE / unknown
    };

    public ValueTask DisposeAsync()
    {
        IsOpen = false;
        return ValueTask.CompletedTask;
    }
}