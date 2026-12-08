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
    private byte _modeCode = 0x01; // USB
    private int _selectedMemoryChannel = 0;
    private bool _scopeOn = false;

    // Scope state the demo tracks so the waveform header it sends reflects what the
    // app set: Center/Fixed mode (27 14), ± half-span (27 15), reference level (27 19).
    private byte _scopeMode = 0x00;            // 00=Center, 01=Fixed
    private long _scopeSpanHalfHz = 25_000;    // ±25 kHz -> 50 kHz full display
    private double _scopeRefDb = 0.0;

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
                        _scopeMode = payload[1];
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
        // Low, gently-varying noise floor (small variation frame to frame,
        // not a full re-roll) plus a few FIXED-position signals that persist
        // across sweeps, so they render as real-looking vertical streaks.
        var data = new byte[475];
        for (int i = 0; i < data.Length; i++)
        {
            data[i] = (byte)_rng.Next(8, 25);
        }

        foreach (var (center, width, baseHeight) in _demoSignals)
        {
            // Small random jitter in strength so it's not perfectly static,
            // but the position never moves — that's what makes it look real.
            int height = Math.Clamp(baseHeight + _rng.Next(-20, 20), 0, 255);

            // Draw each signal as a rounded (Gaussian) hump with per-bin noise and
            // noisy skirts, not a straight-edged triangle — so the demo trace looks
            // like a real spectrum scope (jagged, not a smooth geometric shape). The
            // real radio streams genuine data; this just makes the no-hardware demo
            // honest about what a signal actually looks like.
            double sigma = Math.Max(1.0, width / 1.6);
            int reach = (int)Math.Ceiling(sigma * 3);
            for (int x = Math.Max(0, center - reach); x < Math.Min(data.Length, center + reach); x++)
            {
                int dist = x - center;
                double bell = height * Math.Exp(-(dist * dist) / (2.0 * sigma * sigma));
                // Jitter grows toward the noisy base of the signal and shrinks at the
                // sharp peak, so the top stays defined while the skirts look ragged.
                int jitter = _rng.Next(-7, 8) + _rng.Next(-5, 6);
                int val = (int)Math.Round(bell) + jitter;
                data[x] = (byte)Math.Clamp(Math.Max(data[x], val), 0, 255);
            }
        }

        // Emit a real structured LAN-style waveform frame (grounded on the CI-V
        // reference p.26): ① VFO=00, ② current division=01, ③ max division=01 (LAN,
        // single frame), ④ mode, ⑤ 10-byte geometry (Center: centre + span; Fixed:
        // lower + higher edge), ⑥ out-of-range=00, then the 475 data points.
        long fullSpan = _scopeSpanHalfHz * 2;
        byte[] geo = new byte[10];
        if (_scopeMode == 0x00 || _scopeMode == 0x02) // Center / Scroll-C
        {
            Array.Copy(BcdCodec.EncodeFrequency(_frequencyHz), 0, geo, 0, 5);
            Array.Copy(BcdCodec.EncodeFrequency(_scopeSpanHalfHz), 0, geo, 5, 5);
        }
        else // Fixed / Scroll-F: synthesise a window around the operating frequency
        {
            long lower = _frequencyHz - _scopeSpanHalfHz;
            long higher = _frequencyHz + _scopeSpanHalfHz;
            Array.Copy(BcdCodec.EncodeFrequency(Math.Max(0, lower)), 0, geo, 0, 5);
            Array.Copy(BcdCodec.EncodeFrequency(higher), 0, geo, 5, 5);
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

    public ValueTask DisposeAsync()
    {
        IsOpen = false;
        return ValueTask.CompletedTask;
    }
}