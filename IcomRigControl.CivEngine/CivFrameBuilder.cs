namespace IcomRigControl.CivEngine;

public class CivFrameBuilder
{
    private readonly byte _radioAddress;
    private readonly byte _controllerAddress;

    public CivFrameBuilder(byte radioAddress, byte controllerAddress = CivCommands.AddrController)
    {
        _radioAddress = radioAddress;
        _controllerAddress = controllerAddress;
    }

    private byte[] Build(byte command, byte? subCommand = null, byte[]? data = null)
    {
        var frame = new List<byte>
        {
            CivCommands.Preamble,
            CivCommands.Preamble,
            _radioAddress,
            _controllerAddress,
            command
        };
        if (subCommand.HasValue) frame.Add(subCommand.Value);
        if (data != null)        frame.AddRange(data);
        frame.Add(CivCommands.EndOfMessage);
        return frame.ToArray();
    }

    public byte[] ReadFrequency() =>
        Build(CivCommands.ReadFrequency);

    public byte[] SetFrequency(long frequencyHz) =>
        Build(CivCommands.SetFrequency, data: BcdCodec.EncodeFrequency(frequencyHz));

    public byte[] ReadMode() =>
        Build(CivCommands.ReadMode);

    public byte[] SetMode(byte modeCode, byte filter = 0x01) =>
        Build(CivCommands.SetMode, data: new[] { modeCode, filter });

    /// Set the operating mode WITH the data-mode flag and filter for the selected
    /// VFO (command 26): 26 00 &lt;mode&gt; &lt;data 0/1&gt; &lt;filter&gt;. This is the only way to
    /// select a data sub-mode like USB-D (needed for FT8); command 06 cannot set
    /// the data flag. (Matches Hamlib's set_mode_with_data.)
    public byte[] SetModeWithData(byte modeCode, bool dataMode, byte filter = 0x01) =>
        Build(CivCommands.UnselVfoMode, 0x00,
              new[] { modeCode, dataMode ? (byte)0x01 : (byte)0x00, filter });

    public byte[] SelectVfoA() =>
        Build(CivCommands.SelectVfo, CivCommands.VfoA);

    public byte[] SelectVfoB() =>
        Build(CivCommands.SelectVfo, CivCommands.VfoB);

    public byte[] SwapVfo() =>
        Build(CivCommands.SelectVfo, CivCommands.VfoSwap);

    public byte[] CopyVfoAToB() =>
        Build(CivCommands.SelectVfo, CivCommands.VfoAEqualsB);

    public byte[] SetPtt(bool transmit) =>
        Build(CivCommands.PttTunerStatus, CivCommands.PttRx,
              new[] { transmit ? CivCommands.PttTx : CivCommands.PttRx });

    public byte[] ReadPtt() =>
        Build(CivCommands.PttTunerStatus, CivCommands.PttRx);

    public byte[] ReadSMeter()  => Build(CivCommands.ReadMeter, CivCommands.MeterSMeter);
    public byte[] ReadPower()   => Build(CivCommands.ReadMeter, CivCommands.MeterPower);
    public byte[] ReadSwr()     => Build(CivCommands.ReadMeter, CivCommands.MeterSwr);
    public byte[] ReadAlc()     => Build(CivCommands.ReadMeter, CivCommands.MeterAlc);
    public byte[] ReadVoltage() => Build(CivCommands.ReadMeter, CivCommands.MeterVd);
    public byte[] ReadCurrent() => Build(CivCommands.ReadMeter, CivCommands.MeterId);

    /// Number of 0xFE wake-up bytes to send ahead of the power-ON command, to
    /// rouse the radio's CI-V processor out of standby. Icom/Hamlib use ~150 at
    /// 115200 baud; extra leading 0xFE bytes are harmless — they simply precede
    /// the real FE FE frame and are treated as preamble.
    public const int PowerOnWakeupPreambleCount = 150;

    /// Power the radio OFF (command 18h 00h).
    public byte[] PowerOff() =>
        Build(CivCommands.PowerControl, 0x00);

    /// Power the radio ON (command 18h 01h), prefixed with a wake-up preamble of
    /// 0xFE bytes. This only wakes a radio sitting in CI-V standby with its
    /// processor still powered — it cannot power on a fully shut-down or
    /// USB-disconnected radio. See CLAUDE.md "Remote Power ON/OFF".
    public byte[] PowerOn()
    {
        var frame = new List<byte>(PowerOnWakeupPreambleCount + 7);
        for (int i = 0; i < PowerOnWakeupPreambleCount; i++)
            frame.Add(CivCommands.Preamble);
        frame.AddRange(Build(CivCommands.PowerControl, 0x01));
        return frame.ToArray();
    }

    // ── CW keyer (command 17) ────────────────────────────────────────────────

    /// Characters the radio accepts in a send-CW message (command 17). Standard
    /// ASCII codes; '^' sends a prosign (runs the next characters together).
    public const string CwAllowedCharacters =
        "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz/?.-,:'()=+\"@^ ";

    /// Maximum CW message length the radio accepts per command 17 send.
    public const int CwMaxMessageLength = 30;

    /// Build a "send CW message" frame (command 17). The text is filtered to the
    /// characters the radio supports and capped at 30 (the CI-V limit), then sent
    /// as ASCII bytes. Returns null if nothing sendable remains after filtering.
    public byte[]? SendCwMessage(string text)
    {
        var chars = new List<byte>(CwMaxMessageLength);
        foreach (char c in text ?? string.Empty)
        {
            if (chars.Count >= CwMaxMessageLength) break;
            if (CwAllowedCharacters.IndexOf(c) >= 0) chars.Add((byte)c);
        }
        return chars.Count == 0 ? null : Build(CivCommands.SendCwMessage, data: chars.ToArray());
    }

    /// Build a frame that stops/aborts CW message transmission (command 17, data FFh).
    public byte[] AbortCw() =>
        Build(CivCommands.SendCwMessage, data: new byte[] { 0xFF });

    // ── Voice TX memory (command 28) ─────────────────────────────────────────

    /// Build a frame that transmits a recorded voice memory T1-T8 (command 28 00,
    /// data 01-08). Throws for a slot outside 1-8.
    public byte[] SendVoiceMemory(int slot)
    {
        if (slot < 1 || slot > 8)
            throw new ArgumentOutOfRangeException(nameof(slot), slot, "Voice memory slot must be 1-8.");
        return Build(CivCommands.VoiceTxMemory, 0x00, new[] { (byte)slot });
    }

    /// Build a frame that stops voice TX memory transmission (command 28 00 00).
    public byte[] StopVoiceMemory() =>
        Build(CivCommands.VoiceTxMemory, 0x00, new byte[] { 0x00 });

    // ── Memory Channels ─────────────────────────────────────────────────────

    /// Select a memory channel (1-99) as the active memory (command 08h 00h + channel BCD).
    public byte[] SelectMemoryChannel(int channelNumber)
    {
        var channelBcd = EncodeChannelNumber(channelNumber);
        return Build(CivCommands.SelectMemory, 0x00, channelBcd);
    }

    /// Switch the radio into Memory mode (no channel selection yet).
    public byte[] SwitchToMemoryMode() =>
        Build(CivCommands.SelectMemory);

    /// Read the currently selected memory channel's full content (command 1Ah 00h).
    public byte[] ReadMemoryContent() =>
        Build(CivCommands.MemorySetMenu, 0x00);

    private static byte[] EncodeChannelNumber(int channelNumber)
    {
        // Channel numbers 1-99 encoded as 2-digit BCD (e.g. 5 -> 0x05, 42 -> 0x42)
        int hi = channelNumber / 10;
        int lo = channelNumber % 10;
        return new byte[] { (byte)((hi << 4) | lo) };
    }

    // ── Repeater tone / tone squelch / split (FM repeater channels) ──────────
    // All command bytes below were verified against the official IC-705 CI-V
    // Reference Guide (the repeater-tone, TSQL, split, and unselected-VFO command
    // formats), not assumed. Used by Transceiver.WriteMemoryChannelAsync to carry
    // an ICS-205 plan's PL tones and repeater offsets onto an FM memory channel.

    /// Set the repeater (CTCSS/PL) tone frequency sent on TRANSMIT to open a
    /// repeater (command 1B 00 + 3-byte BCD tone — see BcdCodec.EncodeCtcssTone).
    public byte[] SetRepeaterToneFrequency(double toneHz) =>
        Build(CivCommands.ToneFrequency, CivCommands.ToneRepeater, BcdCodec.EncodeCtcssTone(toneHz));

    /// Set the tone-squelch (TSQL) frequency used on RECEIVE (command 1B 01 +
    /// 3-byte BCD tone).
    public byte[] SetToneSquelchFrequency(double toneHz) =>
        Build(CivCommands.ToneFrequency, CivCommands.ToneSquelch, BcdCodec.EncodeCtcssTone(toneHz));

    /// Turn the repeater tone (TONE) function on or off (command 16 42 + 00/01).
    public byte[] SetRepeaterTone(bool on) =>
        Build(CivCommands.SetReadFunction, CivCommands.FuncRepeaterTone,
              new[] { on ? CivCommands.FuncOn : CivCommands.FuncOff });

    /// Turn the tone-squelch (TSQL) function on or off (command 16 43 + 00/01).
    public byte[] SetToneSquelch(bool on) =>
        Build(CivCommands.SetReadFunction, CivCommands.FuncToneSquelch,
              new[] { on ? CivCommands.FuncOn : CivCommands.FuncOff });

    /// Turn the split function on or off (command 0F 00/01). With split on, the
    /// unselected VFO carries the transmit frequency.
    public byte[] SetSplit(bool on) =>
        Build(CivCommands.SplitControl, on ? CivCommands.SplitOn : CivCommands.SplitOff);

    /// Set the UNSELECTED VFO's frequency (command 25 01 + 5-byte BCD) — the
    /// transmit frequency when split is on.
    public byte[] SetUnselectedVfoFrequency(long frequencyHz) =>
        Build(CivCommands.UnselVfoFreq, CivCommands.VfoUnselected, BcdCodec.EncodeFrequency(frequencyHz));

    // ── Spectrum Scope ──────────────────────────────────────────────────────

    /// Turn the spectrum scope on or off (command 27h 10h).
    public byte[] SetScopeOn(bool on) =>
        Build(CivCommands.ScopeControl, 0x10, new byte[] { on ? (byte)0x01 : (byte)0x00 });

    /// Enable or disable waveform data output to the PC (command 27h 11h).
    public byte[] SetWaveformOutput(bool enabled) =>
        Build(CivCommands.ScopeControl, 0x11, new byte[] { enabled ? (byte)0x01 : (byte)0x00 });

    /// Set the scope span in Hz (command 27h 15h). Icom expresses span as a
    /// 3-byte BCD code selecting one of several fixed span presets, not a raw
    /// frequency; this maps common span values to their known codes.
    public byte[] SetScopeSpan(long spanHz)
    {
        byte code = spanHz switch
        {
            <= 2_500 => 0x00,
            <= 5_000 => 0x01,
            <= 10_000 => 0x02,
            <= 20_000 => 0x03,
            <= 50_000 => 0x04,
            <= 100_000 => 0x05,
            <= 200_000 => 0x06,
            <= 500_000 => 0x07,
            _ => 0x08 // 1MHz
        };
        return Build(CivCommands.ScopeControl, 0x15, new byte[] { code });
    }

    /// Set scope mode: 0=Center, 1=Fixed (command 27h 14h).
    public byte[] SetScopeMode(bool fixedMode) =>
        Build(CivCommands.ScopeControl, 0x14, new byte[] { fixedMode ? (byte)0x01 : (byte)0x00 });

    /// Request the current waveform data sweep (command 27h 00h).
    /// The radio replies with a multi-byte payload containing up to 475
    /// signal-level data points for the current span.
    public byte[] ReadWaveformData() =>
        Build(CivCommands.ScopeControl, 0x00);
}