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

    /// Turn the internal antenna tuner on or off (command 1C 01 + 00/01).
    public byte[] SetTuner(bool on) =>
        Build(CivCommands.PttTunerStatus, CivCommands.TunerStatusSub,
              new[] { on ? CivCommands.TunerOn : CivCommands.TunerOff });

    /// Start a tuning cycle (command 1C 01 02). The tuner switches itself on and
    /// matches, then reports its new state; brief RF is emitted while it tunes.
    public byte[] StartTuning() =>
        Build(CivCommands.PttTunerStatus, CivCommands.TunerStatusSub,
              new[] { CivCommands.TunerTune });

    /// Request the antenna-tuner status (command 1C 01, no data).
    public byte[] ReadTuner() =>
        Build(CivCommands.PttTunerStatus, CivCommands.TunerStatusSub);

    /// Start a scan (command 0E 01) — a programmed scan in VFO mode, a memory scan in
    /// Memory mode. Receive-only; never keys.
    public byte[] StartScan() =>
        Build(CivCommands.ScanControl, CivCommands.ScanStart);

    /// Stop the current scan (command 0E 00).
    public byte[] StopScan() =>
        Build(CivCommands.ScanControl, CivCommands.ScanStop);

    /// Start a ∂F scan (command 0E 03): sweeps ±(current span) around the operating frequency.
    public byte[] StartDeltaFScan() =>
        Build(CivCommands.ScanControl, CivCommands.ScanDeltaF);

    /// Select the ∂F scan span (command 0E Ax, x = 1..7): 1 ±5 kHz … 7 ±1 MHz.
    public byte[] SetDeltaFScanSpan(int x)
    {
        if (x < 1) x = 1;
        if (x > 7) x = 7;
        return Build(CivCommands.ScanControl, (byte)(CivCommands.ScanDeltaFSpanBase + x));
    }

    /// Read a band-stacking register (command 1A 01 &lt;band&gt; &lt;register&gt;). The radio
    /// replies with the stored contents (frequency 5-byte BCD at offset 2, mode at offset 7,
    /// per the CI-V reference "Memory content" fields 6-52). Band/register codes are
    /// model-specific — see CivCommands and the caller.
    public byte[] ReadBandStacking(byte band, byte register) =>
        Build(CivCommands.MemorySetMenu, CivCommands.BandStackingSub, new[] { band, register });

    /// Set the width of the selected IF filter (command 1A 03 &lt;index BCD&gt;). The index comes from
    /// <see cref="FilterWidth.HzToIndex"/> for the current mode.
    public byte[] SetFilterWidth(int index) =>
        Build(CivCommands.MemorySetMenu, CivCommands.FilterWidthSub, new[] { FilterWidth.EncodeIndex(index) });

    /// Read the width of the selected IF filter (command 1A 03); the reply carries the index byte.
    public byte[] ReadFilterWidth() => Build(CivCommands.MemorySetMenu, CivCommands.FilterWidthSub);

    public byte[] ReadSMeter()  => Build(CivCommands.ReadMeter, CivCommands.MeterSMeter);
    public byte[] ReadPower()   => Build(CivCommands.ReadMeter, CivCommands.MeterPower);
    public byte[] ReadSwr()     => Build(CivCommands.ReadMeter, CivCommands.MeterSwr);
    public byte[] ReadAlc()     => Build(CivCommands.ReadMeter, CivCommands.MeterAlc);
    public byte[] ReadVoltage() => Build(CivCommands.ReadMeter, CivCommands.MeterVd);
    public byte[] ReadCurrent() => Build(CivCommands.ReadMeter, CivCommands.MeterId);

    /// Read the power-source type (command 1A 0B): the reply's data byte is
    /// 00 = external power supply, 01 = battery pack. Chiefly for the IC-705.
    public byte[] ReadPowerSource() => Build(CivCommands.MemorySetMenu, CivCommands.PowerSourceSub);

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

    // ── The radio's own memory keyer, M1-M8 (command 1A 02) ──────────────────
    /// The characters the memory keyer takes (IC-705 reference p.20 / MK2 p.19 character table):
    /// numbers, letters, word space, / ? , . @, ^ (joins the next two letters, ^BT), * (contest number).
    public const string KeyerMemoryAllowedCharacters = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ /?,.@^*";

    /// Text bytes 2-71 of the 1A 02 field: up to 70 characters per channel.
    public const int KeyerMemoryMaxLength = 70;

    /// The keyer memory text the radio would store: upper-cased, only the characters it takes,
    /// at most 70. An empty result is sent as one space, which the references say clears it.
    public static string CleanKeyerMemoryText(string? text)
    {
        var sb = new System.Text.StringBuilder(KeyerMemoryMaxLength);
        foreach (char c in (text ?? string.Empty).ToUpperInvariant())
        {
            if (sb.Length >= KeyerMemoryMaxLength) break;
            if (KeyerMemoryAllowedCharacters.IndexOf(c) >= 0) sb.Append(c);
        }
        return sb.ToString().TrimEnd();
    }

    /// Read one memory keyer channel (1 = M1 … 8 = M8): 1A 02 [channel].
    public byte[] ReadKeyerMemory(int channel) =>
        Build(CivCommands.MemorySetMenu, CivCommands.KeyerMemorySub,
            new[] { BcdCodec.EncodeBcdByte(Math.Clamp(channel, 1, 8)) });

    /// Store text in one memory keyer channel: 1A 02 [channel] [text]. Empty text clears it.
    public byte[] WriteKeyerMemory(int channel, string? text)
    {
        string clean = CleanKeyerMemoryText(text);
        if (clean.Length == 0) clean = " ";
        var data = new byte[1 + clean.Length];
        data[0] = BcdCodec.EncodeBcdByte(Math.Clamp(channel, 1, 8));
        for (int i = 0; i < clean.Length; i++) data[i + 1] = (byte)clean[i];
        return Build(CivCommands.MemorySetMenu, CivCommands.KeyerMemorySub, data);
    }

    // ── TX band edges (command 1E) ────────────────────────────────────────────
    // ── IC-705-only settings (full-control group 6) ──────────────────────────

    /// Set the DV CSQL code, 00-99 (1B 07; one byte of two BCD digits, IC-705 reference p.23).
    public byte[] SetCsqlCode(int code)
    {
        if (code is < 0 or > 99) throw new ArgumentOutOfRangeException(nameof(code), "CSQL code is 00-99.");
        return Build(CivCommands.ToneFrequency, CivCommands.CsqlCodeSub, new[] { BcdCodec.EncodeBcdByte(code) });
    }

    public byte[] ReadCsqlCode() => Build(CivCommands.ToneFrequency, CivCommands.CsqlCodeSub);

    /// Set a one-byte IC-705 setting: Share Pictures (1A 0A) or a DV Set item (22 02-05).
    public byte[] SetIc705Setting(Ic705Setting setting, int value) =>
        Build(Ic705Settings.Command(setting), Ic705Settings.Sub(setting), new[] { BcdCodec.EncodeBcdByte(value) });

    public byte[] ReadIc705Setting(Ic705Setting setting) =>
        Build(Ic705Settings.Command(setting), Ic705Settings.Sub(setting));

    public byte[] ReadBandEdgeCount() => Build(CivCommands.BandEdge, CivCommands.BandEdgeCountSub);

    public byte[] ReadBandEdge(int band) =>
        Build(CivCommands.BandEdge, CivCommands.BandEdgeReadSub, new[] { BcdCodec.EncodeBcdByte(Math.Clamp(band, 1, 30)) });

    public byte[] ReadUserBandEdgeCount() => Build(CivCommands.BandEdge, CivCommands.UserBandEdgeCountSub);

    public byte[] ReadUserBandEdge(int edge) =>
        Build(CivCommands.BandEdge, CivCommands.UserBandEdgeSub, new[] { BcdCodec.EncodeBcdByte(Math.Clamp(edge, 1, 30)) });

    /// 1E 03 [edge] [lower 5-byte BCD] 2D [higher 5-byte BCD].
    public byte[] SetUserBandEdge(int edge, long lowerHz, long higherHz)
    {
        var data = new byte[12];
        data[0] = BcdCodec.EncodeBcdByte(Math.Clamp(edge, 1, 30));
        BcdCodec.EncodeFrequency(lowerHz).CopyTo(data, 1);
        data[6] = CivCommands.BandEdgeSeparator;
        BcdCodec.EncodeFrequency(higherHz).CopyTo(data, 7);
        return Build(CivCommands.BandEdge, CivCommands.UserBandEdgeSub, data);
    }

    /// Read the data of a 1E 01 / 1E 03 reply: edge number, lower edge, 2D, higher edge.
    public static bool TryParseBandEdge(ReadOnlySpan<byte> data, out int edge, out long lowerHz, out long higherHz)
    {
        edge = 0; lowerHz = 0; higherHz = 0;
        if (data.Length < 12 || data[6] != CivCommands.BandEdgeSeparator) return false;
        edge = BcdCodec.DecodeBcdByte(data[0]);
        lowerHz = BcdCodec.DecodeFrequency(data.Slice(1, 5));
        higherHz = BcdCodec.DecodeFrequency(data.Slice(7, 5));
        return edge is >= 1 and <= 30;
    }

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

    /// Select an IC-705 memory group (command 08 A0 + 2-byte BCD 0000-0100; 0100 = call channels).
    public byte[] SelectMemoryGroup(int group)
    {
        group = Math.Clamp(group, 0, 100);
        return Build(CivCommands.SelectMemory, CivCommands.MemoryGroupSub,
            new[] { BcdCodec.EncodeBcdByte(group / 100), BcdCodec.EncodeBcdByte(group % 100) });
    }

    /// Select a programmed-scan edge channel, P1 or P2 (command 08 01 00 / 08 01 01; IC-7300 family).
    public byte[] SelectScanEdgeChannel(int p) =>
        Build(CivCommands.SelectMemory, CivCommands.MemoryScanEdgeSub, new[] { p == 2 ? (byte)0x01 : (byte)0x00 });

    /// Store what the radio shows into the selected memory channel (command 09).
    public byte[] WriteMemory() => Build(CivCommands.StoreToMemory);

    /// Copy the selected memory channel to the VFO (command 0A).
    public byte[] MemoryToVfo() => Build(CivCommands.CopyMemToVfo);

    /// Clear the selected memory channel (command 0B). P1 and P2 cannot be cleared.
    public byte[] ClearMemory() => Build(CivCommands.ClearMemory);

    /// Start one scan type (command 0E 01 / 02 / 03 / 12 / 13 / 22 / 23 / 24).
    public byte[] StartScan(byte scanSub) => Build(CivCommands.ScanControl, scanSub);

    /// Make the selected memory channel a select channel: 0 = none (0E B0), 1-3 = SEL1-SEL3 (0E B1 0n).
    public byte[] SetSelectChannel(int sel) => sel <= 0
        ? Build(CivCommands.ScanControl, CivCommands.ScanSelectRelease)
        : Build(CivCommands.ScanControl, CivCommands.ScanSelectSet, new[] { (byte)Math.Min(sel, 3) });

    /// Which select channels a select memory scan covers: 0 = ALL, 1-3 = SEL1-SEL3 (0E B2).
    public byte[] SetSelectScanGroup(int group) =>
        Build(CivCommands.ScanControl, CivCommands.ScanSelectGroup, new[] { (byte)Math.Clamp(group, 0, 3) });

    /// Scan resume on (0E D3) or off (0E D0).
    public byte[] SetScanResume(bool on) =>
        Build(CivCommands.ScanControl, on ? CivCommands.ScanResumeOn : CivCommands.ScanResumeOff);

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

    /// Set the DTCS (digital tone squelch) code and polarity (command 1B 02 + 3-byte
    /// field — see BcdCodec.EncodeDtcs). Code is 3 octal digits (each 0..7).
    public byte[] SetDtcsCode(string code, bool txReverse, bool rxReverse) =>
        Build(CivCommands.ToneFrequency, CivCommands.ToneDtcs, BcdCodec.EncodeDtcs(code, txReverse, rxReverse));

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

    /// Read the split state (command 0F, no data). Reply 0F 00 = off, 01 = on; the IC-705
    /// also answers 11 = DUP-, 12 = DUP+ (IC-705 CI-V Reference p.4; IC-7300MK2 CI-V
    /// Reference p.4; IC-7300 manual 11a p.19-3).
    public byte[] ReadSplit() => Build(CivCommands.SplitControl);

    /// Set the duplex (FM repeater) direction (command 0F): simplex (10), DUP- (11) or
    /// DUP+ (12). The offset amount itself is a separate setting; this picks the direction.
    public byte[] SetDuplex(byte code) => Build(CivCommands.SplitControl, code);

    /// Send the duplex offset frequency (command 0D + 3-byte field; IC-705 only).
    public byte[] SetDuplexOffset(long offsetHz) =>
        Build(CivCommands.SetDuplexOffset, data: BcdCodec.EncodeDuplexOffset(offsetHz));

    /// Read the duplex offset frequency (command 0C; IC-705 only). Reply: 0C + 3 bytes.
    public byte[] ReadDuplexOffset() => Build(CivCommands.ReadDuplexOffset);

    // ── Receive-side extras (group 1 of the full-CI-V pass) ─────────────────

    /// Set the radio's own tuning step (command 10 + 1 BCD byte). The codes differ by
    /// radio: IC-705 00-13, IC-7300 / MK2 00-08 (see RadioTuningSteps in RigModel).
    public byte[] SetTuningStep(byte code) =>
        Build(CivCommands.TuningStep, data: new[] { BcdCodec.EncodeBcdByte(code) });

    /// Read the radio's tuning step (command 10). Reply: 10 + 1 BCD byte.
    public byte[] ReadTuningStep() => Build(CivCommands.TuningStep);

    /// Set the selected AGC time constant (command 1A 04 + 1 BCD byte 00-13).
    public byte[] SetAgcTime(byte code) =>
        Build(CivCommands.MemorySetMenu, CivCommands.AgcTimeSub, new[] { BcdCodec.EncodeBcdByte(code) });

    /// Read the selected AGC time constant (command 1A 04).
    public byte[] ReadAgcTime() => Build(CivCommands.MemorySetMenu, CivCommands.AgcTimeSub);

    /// Turn XFC (listen on the transmit frequency) on or off (command 1C 02 + 00/01).
    public byte[] SetXfc(bool on) =>
        Build(CivCommands.PttTunerStatus, CivCommands.XfcSub, new[] { on ? CivCommands.FuncOn : CivCommands.FuncOff });

    /// Read XFC (command 1C 02).
    public byte[] ReadXfc() => Build(CivCommands.PttTunerStatus, CivCommands.XfcSub);

    /// CI-V Output (for ANT) on or off (1C 04; IC-7300MK2 only).
    public byte[] SetCivOutputForAnt(bool on) =>
        Build(CivCommands.PttTunerStatus, CivCommands.CivOutputAntSub, new[] { on ? CivCommands.FuncOn : CivCommands.FuncOff });

    public byte[] ReadCivOutputForAnt() => Build(CivCommands.PttTunerStatus, CivCommands.CivOutputAntSub);

    /// Ask the radio to speak (13 00 all, 13 01 frequency and S level, 13 02 mode).
    public byte[] Announce(byte what)
    {
        if (what > CivCommands.AnnounceMode) throw new ArgumentOutOfRangeException(nameof(what));
        return Build(CivCommands.ReadAnnounce, what);
    }

    /// Start (true) or stop (false) the radio's own internet-time fetch (1A 07).
    public byte[] SetNtpAccess(bool start) =>
        Build(CivCommands.MemorySetMenu, CivCommands.NtpAccessSub, new[] { start ? CivCommands.FuncOn : CivCommands.FuncOff });

    /// Read the result of the radio's last internet-time fetch (1A 08).
    public byte[] ReadNtpResult() => Build(CivCommands.MemorySetMenu, CivCommands.NtpResultSub);

    /// Turn the receive antenna (RX ANT) on or off (command 12 00 + 00/01; IC-7300MK2 only).
    public byte[] SetRxAntenna(bool on) =>
        Build(CivCommands.RxAntenna, CivCommands.RxAntennaSub, new[] { on ? CivCommands.FuncOn : CivCommands.FuncOff });

    /// Read the receive antenna setting (command 12 00; IC-7300MK2 only).
    public byte[] ReadRxAntenna() => Build(CivCommands.RxAntenna, CivCommands.RxAntennaSub);

    /// Read the noise / S-meter squelch status (command 15 01): 00 closed, 01 open.
    public byte[] ReadSquelchStatus() => Build(CivCommands.ReadMeter, CivCommands.MeterSql);

    /// Read the squelch status counting tone / DTCS squelch (command 15 05).
    public byte[] ReadVariousSquelchStatus() => Build(CivCommands.ReadMeter, CivCommands.MeterVariousSql);

    /// Read the OVF (overload) indicator (command 15 07): 00 off, 01 on.
    public byte[] ReadOverflow() => Build(CivCommands.ReadMeter, CivCommands.MeterOvf);

    // ── RIT / delta-TX (command 21; identical on 7300, 7300MK2, 705) ─────────

    /// Set the RIT / delta-TX offset frequency in Hz (command 21 00 + 3-byte
    /// field). The same offset register serves both RIT (RX) and delta-TX (TX);
    /// which one it affects depends on the 21 01 / 21 02 on/off flags.
    public byte[] SetRitFrequency(int offsetHz) =>
        Build(CivCommands.RitDeltaTx, CivCommands.RitFrequencySub, BcdCodec.EncodeRitOffset(offsetHz));

    /// Request the current RIT / delta-TX offset frequency (command 21 00, no data).
    public byte[] ReadRitFrequency() =>
        Build(CivCommands.RitDeltaTx, CivCommands.RitFrequencySub);

    /// Turn RIT (receiver incremental tuning) on or off (command 21 01 + 00/01).
    public byte[] SetRit(bool on) =>
        Build(CivCommands.RitDeltaTx, CivCommands.RitOnOffSub, new[] { (byte)(on ? 0x01 : 0x00) });

    /// Request the current RIT on/off state (command 21 01, no data).
    public byte[] ReadRit() =>
        Build(CivCommands.RitDeltaTx, CivCommands.RitOnOffSub);

    /// Turn delta-TX (transmit frequency offset) on or off (command 21 02 + 00/01).
    public byte[] SetDeltaTx(bool on) =>
        Build(CivCommands.RitDeltaTx, CivCommands.DeltaTxOnOffSub, new[] { (byte)(on ? 0x01 : 0x00) });

    /// Request the current delta-TX on/off state (command 21 02, no data).
    public byte[] ReadDeltaTx() =>
        Build(CivCommands.RitDeltaTx, CivCommands.DeltaTxOnOffSub);

    /// Set the UNSELECTED VFO's frequency (command 25 01 + 5-byte BCD) — the
    /// transmit frequency when split is on.
    public byte[] SetUnselectedVfoFrequency(long frequencyHz) =>
        Build(CivCommands.UnselVfoFreq, CivCommands.VfoUnselected, BcdCodec.EncodeFrequency(frequencyHz));

    /// Read the UNSELECTED VFO's frequency (command 25 01, no data) — the split
    /// transmit frequency. The reply is 25 01 + 5-byte BCD.
    public byte[] ReadUnselectedVfoFrequency() =>
        Build(CivCommands.UnselVfoFreq, CivCommands.VfoUnselected);

    /// Read the selected VFO's mode, data-mode flag and filter: 26 00 (no data).
    /// The reply is 26 00 &lt;mode&gt; &lt;data 00/01&gt; &lt;filter 01-03&gt; — the same
    /// field order SetModeWithData writes.
    public byte[] ReadSelectedModeWithData() =>
        Build(CivCommands.UnselVfoMode, CivCommands.VfoSelected);

    /// Read the UNSELECTED VFO's mode, data-mode flag and filter: 26 01 (no data). The reply is
    /// 26 01 &lt;mode&gt; &lt;data 00/01&gt; &lt;filter 01-03&gt; (IC-705 CI-V Reference, "Selected or
    /// unselected VFO's operating mode and filter settings": 00 = selected, 01 = unselected VFO).
    public byte[] ReadUnselectedModeWithData() =>
        Build(CivCommands.UnselVfoMode, CivCommands.VfoUnselected);

    /// Read the repeater (transmit) tone frequency: 1B 00 (no data). Reply 1B 00 + 3-byte tone BCD.
    public byte[] ReadRepeaterToneFrequency() =>
        Build(CivCommands.ToneFrequency, CivCommands.ToneRepeater);

    /// Read the tone squelch (receive) frequency: 1B 01 (no data). Reply 1B 01 + 3-byte tone BCD.
    public byte[] ReadToneSquelchFrequency() =>
        Build(CivCommands.ToneFrequency, CivCommands.ToneSquelch);

    // ── Levels (command 14) and functions (command 16) ──────────────────────
    // Generic get/set over the verified command-14 level table and command-16
    // function table (see CivCommands). Transceiver wraps these with named
    // properties; keeping the builder generic avoids one method per sub-command.

    /// Set a level (command 14 + sub-command + 2-byte BCD 0000-0255). The value
    /// is clamped to 0-255 by BcdCodec.EncodeLevel.
    public byte[] SetLevel(byte subCommand, int raw) =>
        Build(CivCommands.SetReadLevel, subCommand, BcdCodec.EncodeLevel(raw));

    /// Read a level (command 14 + sub-command, no data). The radio replies with
    /// the same sub-command followed by the 2-byte BCD value.
    public byte[] ReadLevel(byte subCommand) =>
        Build(CivCommands.SetReadLevel, subCommand);

    /// Set a function (command 16 + sub-command + 1 data byte). Use for stepped
    /// functions (preamp 00/01/02, AGC 01/02/03, break-in 00/01/02).
    public byte[] SetFunction(byte subCommand, byte value) =>
        Build(CivCommands.SetReadFunction, subCommand, new[] { value });

    /// Set a simple on/off function (command 16 + sub-command + 00/01).
    public byte[] SetFunction(byte subCommand, bool on) =>
        Build(CivCommands.SetReadFunction, subCommand,
              new[] { on ? CivCommands.FuncOn : CivCommands.FuncOff });

    /// Read a function's current value (command 16 + sub-command, no data).
    public byte[] ReadFunction(byte subCommand) =>
        Build(CivCommands.SetReadFunction, subCommand);

    /// Set the attenuator (command 11). IC-705/IC-7300 use a single 20 dB step:
    /// data 00 = OFF, 20h = 20 dB ON.
    public byte[] SetAttenuator(bool on) =>
        Build(CivCommands.Attenuator, data: new[] { on ? CivCommands.Att20dB : CivCommands.AttOff });

    /// Read the attenuator setting (command 11, no data).
    public byte[] ReadAttenuator() =>
        Build(CivCommands.Attenuator);

    // ── Spectrum Scope ──────────────────────────────────────────────────────

    /// Turn the spectrum scope on or off (command 27h 10h).
    public byte[] SetScopeOn(bool on) =>
        Build(CivCommands.ScopeControl, 0x10, new byte[] { on ? (byte)0x01 : (byte)0x00 });

    /// Enable or disable waveform data output to the PC (command 27h 11h).
    public byte[] SetWaveformOutput(bool enabled) =>
        Build(CivCommands.ScopeControl, 0x11, new byte[] { enabled ? (byte)0x01 : (byte)0x00 });

    /// Set the Center-mode scope span (command 27h 15h). The span value is the
    /// radio's ± half-span in Hz, encoded as the 6-byte field the IC-705/IC-7300
    /// CI-V reference specifies (see BcdCodec.EncodeScopeSpanHz, grounded on the
    /// reference p.27). The eight selectable half-spans are
    /// 2.5 / 5 / 10 / 25 / 50 / 100 / 250 / 500 kHz; a value in between is
    /// snapped down to the nearest selectable step so the radio always gets a
    /// legal setting.
    public byte[] SetScopeSpan(long halfSpanHz)
    {
        long snapped = SnapScopeSpan(halfSpanHz);
        return Build(CivCommands.ScopeControl, 0x15, BcdCodec.EncodeScopeSpanHz(snapped));
    }

    /// Read the current Center-mode scope span (command 27h 15h, no data). The
    /// radio replies with 27 15 followed by the 3-byte BCD half-span.
    public byte[] ReadScopeSpan() => Build(CivCommands.ScopeControl, 0x15);

    /// The eight ± half-spans (Hz) the Center-mode scope supports, smallest
    /// first, per the IC-705 CI-V reference p.27.
    public static readonly long[] ScopeSpanStepsHz =
        { 2_500, 5_000, 10_000, 25_000, 50_000, 100_000, 250_000, 500_000 };

    /// Snap an arbitrary ± half-span to the nearest selectable step at or below
    /// it (never below the smallest step), so the radio is only ever sent a
    /// legal span value.
    public static long SnapScopeSpan(long halfSpanHz)
    {
        long chosen = ScopeSpanStepsHz[0];
        foreach (long step in ScopeSpanStepsHz)
            if (halfSpanHz >= step) chosen = step;
        return chosen;
    }

    /// Set the scope Center/Fixed display mode (command 27h 14h). The data field
    /// is TWO bytes per the IC-705/IC-7300 CI-V command table ("0000 = CENTER
    /// mode, 0001 = FIX mode"), grounded on the reference, not assumed — a bare
    /// one-byte field (the old form) is not a legal frame.
    public byte[] SetScopeMode(ScopeDisplayMode mode) =>
        Build(CivCommands.ScopeControl, 0x14, new byte[] { 0x00, (byte)mode });

    /// Read the current scope Center/Fixed display mode (command 27h 14h, no data).
    /// The radio replies with 27 14 followed by the 2-byte mode field.
    public byte[] ReadScopeMode() => Build(CivCommands.ScopeControl, 0x14);

    /// Set the scope reference level (command 27h 19h), in dB, over the radio's
    /// -20.0 .. +20.0 dB range in 0.5 dB steps. Encoded as the 4-byte field
    /// grounded on the CI-V reference p.27 (see BcdCodec.EncodeScopeRefLevel).
    public byte[] SetScopeRefLevel(double db) =>
        Build(CivCommands.ScopeControl, 0x19, BcdCodec.EncodeScopeRefLevel(db));

    /// Read the current scope reference level (command 27h 19h, no data). The
    /// radio replies with 27 19 followed by the 4-byte reference-level field.
    public byte[] ReadScopeRefLevel() => Build(CivCommands.ScopeControl, 0x19);

    /// Set the Fixed-mode edge-pair number (command 27h 16h): 1, 2 or 3. The data
    /// field is two bytes (0001 ~ 0003) per the CI-V command table, grounded on
    /// the reference, not assumed.
    public byte[] SetFixedEdgeNumber(int edgeNumber)
    {
        if (edgeNumber < 1) edgeNumber = 1;
        if (edgeNumber > 4) edgeNumber = 4;   // all three radios have 4 edge sets (01~04)
        return Build(CivCommands.ScopeControl, 0x16, new byte[] { 0x00, (byte)edgeNumber });
    }

    /// Read the current Fixed-mode edge-pair number (command 27h 16h, no data).
    public byte[] ReadFixedEdgeNumber() => Build(CivCommands.ScopeControl, 0x16);

    // Scope Fixed-edge frequency ranges (command 27 1E, field 1). Grounded on the CI-V
    // references p.28 (705) / the 7300 & 7300MK2 tables: codes 01-13 (0.03-74.80 MHz) are
    // identical on all three radios; the 705 adds 14-17 for VHF/UHF. Each entry is the
    // range's upper bound in Hz; a frequency belongs to the first range whose upper bound
    // it is at or below. (There is an intentional 200-400 MHz gap on the 705.)
    private static readonly (long UpperHz, byte Code)[] ScopeEdgeRangesHf =
    {
        (1_600_000, 0x01), (2_000_000, 0x02), (6_000_000, 0x03), (8_000_000, 0x04),
        (11_000_000, 0x05), (15_000_000, 0x06), (20_000_000, 0x07), (22_000_000, 0x08),
        (26_000_000, 0x09), (30_000_000, 0x0A), (45_000_000, 0x0B), (60_000_000, 0x0C),
        (74_800_000, 0x0D),
    };
    /// Map an operating frequency to its Scope Fixed-edge range code (command 27 1E,
    /// field 1), per model. Returns 0 if the frequency falls outside every range (e.g.
    /// the 705's 200-400 MHz gap, or above 74.8 MHz on the 7300/MK2).
    public static byte ScopeEdgeRangeCode(long hz, bool is705)
    {
        foreach (var (upper, code) in ScopeEdgeRangesHf)
            if (hz <= upper) return code;               // codes 01-13, up to 74.80 MHz
        if (is705)
        {
            if (hz <= 108_000_000) return 0x0E;         // 74.80-108.00
            if (hz <= 137_000_000) return 0x0F;         // 108.00-137.00
            if (hz <= 200_000_000) return 0x10;         // 137.00-200.00
            if (hz >= 400_000_000 && hz <= 470_000_000) return 0x11; // 400.00-470.00
        }
        return 0;                                        // outside every range
    }

    /// Set the frequencies of one Scope Fixed-edge pair (command 27 1E):
    /// &lt;range&gt; &lt;edge 01-04&gt; &lt;lower edge freq 5-byte BCD&gt; &lt;higher edge freq 5-byte BCD&gt;.
    /// Frequencies below 1 kHz are ignored by the radio. Grounded on the CI-V reference p.28.
    public byte[] SetScopeFixedEdges(byte range, byte edge, long lowerHz, long higherHz)
    {
        var lo = BcdCodec.EncodeFrequency(lowerHz);
        var hi = BcdCodec.EncodeFrequency(higherHz);
        var data = new byte[2 + lo.Length + hi.Length];
        data[0] = range;
        data[1] = edge;
        lo.CopyTo(data, 2);
        hi.CopyTo(data, 2 + lo.Length);
        return Build(CivCommands.ScopeControl, CivCommands.ScopeFixedEdgesSub, data);
    }

    /// Read one Scope Fixed-edge pair (command 27 1E &lt;range&gt; &lt;edge&gt;, no frequencies).
    public byte[] ReadScopeFixedEdges(byte range, byte edge) =>
        Build(CivCommands.ScopeControl, CivCommands.ScopeFixedEdgesSub, new[] { range, edge });

    /// True for the scope settings whose data field is two bytes (a fixed 00, then the value):
    /// hold (27 17), sweep speed (27 1A) and VBW (27 1D). The others (27 1B, 27 1C, 27 20) are one
    /// byte. IC-705 CI-V reference p.15-16; IC-7300MK2 CI-V reference p.25.
    public static bool IsTwoByteScopeSetting(byte sub) =>
        sub is CivCommands.ScopeHoldSub or CivCommands.ScopeSweepSpeedSub or CivCommands.ScopeVbwSub;

    /// Set one of the scope settings (27 17 / 1A / 1B / 1C / 1D / 20).
    public byte[] SetScopeSetting(byte sub, byte value) =>
        Build(CivCommands.ScopeControl, sub, IsTwoByteScopeSetting(sub)
            ? new[] { CivCommands.ScopeMainFixed, value }
            : new[] { value });

    /// Read one of the scope settings (27 17 / 1A / 1B / 1C / 1D / 20, no data).
    public byte[] ReadScopeSetting(byte sub) => Build(CivCommands.ScopeControl, sub);

    /// Request the current waveform data sweep (command 27h 00h).
    /// The radio replies with a multi-byte payload containing up to 475
    /// signal-level data points for the current span.
    public byte[] ReadWaveformData() =>
        Build(CivCommands.ScopeControl, 0x00);

    // ── D-STAR / DV (IC-705) ───────────────────────────────────────────────────
    // Bytes grounded against the IC-705 CI-V Reference "Command formats" (pp.22-25).
    // 1F/20 carry a 2-byte sub group, so these pass the first sub byte as the Build
    // subCommand and the second sub byte as the first data byte.

    /// Set the DV MY call sign + note (command 1F 00): 8-char call + 4-char note.
    public byte[] SetDvMyCall(string? call, string? note) =>
        Build(CivCommands.DvCallSign, CivCommands.DvMyCall, DStarCodec.EncodeMyCall(call, note));

    /// Set the DV TX call signs UR / R1 / R2 (command 1F 01): 8 ASCII chars each.
    public byte[] SetDvTxCalls(string? ur, string? r1, string? r2) =>
        Build(CivCommands.DvCallSign, CivCommands.DvTxCalls, DStarCodec.EncodeTxCalls(ur, r1, r2));

    /// Set the DV TX message (command 1F 02): up to 20 ASCII characters.
    public byte[] SetDvTxMessage(string? message) =>
        Build(CivCommands.DvCallSign, CivCommands.DvTxMessage,
              DStarCodec.EncodeText(message, CivCommands.DvMessageLength));

    /// Read the last received DV call-sign data (command 20 00 01).
    public byte[] ReadDvRxCall() =>
        Build(CivCommands.DvRxData, CivCommands.DvRxCategoryCall, new[] { CivCommands.DvRxRead });

    /// Read the last received DV message (command 20 01 01).
    public byte[] ReadDvRxMessage() =>
        Build(CivCommands.DvRxData, CivCommands.DvRxCategoryMsg, new[] { CivCommands.DvRxRead });

    /// Turn the radio's automatic DV-RX-call output on or off (command 20 00 00).
    /// When on, the radio pushes 20 00 02 / 20 01 02 frames as DV signals are decoded.
    public byte[] SetAutoDvRxCall(bool on) =>
        Build(CivCommands.DvRxData, CivCommands.DvRxCategoryCall,
              new[] { CivCommands.DvRxAuto, on ? (byte)0x01 : (byte)0x00 });

    /// Read the radio's own GPS position (command 23 00): sent with no data, the
    /// radio replies 23 00 &lt;lat5 lon6 alt4 course2 speed3 date7&gt;.
    public byte[] ReadMyPosition() =>
        Build(CivCommands.MyPositionData, CivCommands.MyPositionSub);

    /// Read the last received D-PRS Position record (command 20 03 01 00). The reply
    /// arrives via ApplyFrame; when the radio's DV data output is on it also pushes
    /// 20 03 02 00 frames as D-PRS stations are decoded.
    public byte[] ReadDvRxPosition() =>
        Build(CivCommands.DvRxData, CivCommands.DvRxCategoryGps,
              new[] { CivCommands.DvRxRead, CivCommands.DvGpsPosition });

    // ── D-PRS transmit: GPS Set menu items (command 1A 05 02 xx) ─────────────────
    // A GPS-Set write is 1A 05 <item hi> <item lo> <data>. Item numbers and value
    // codes are grounded on the IC-705 CI-V Reference GPS Set table (pp. 18-21).
    private byte[] BuildGpsSet(byte itemLo, params byte[] data)
    {
        var d = new byte[2 + data.Length];
        d[0] = CivCommands.GpsItemHi;
        d[1] = itemLo;
        data.CopyTo(d, 2);
        return Build(CivCommands.MemorySetMenu, CivCommands.GpsSetSub, d);
    }

    /// Set GPS Select (1A 05 0281): 00=OFF, 01=ON (internal GPS), 02=Manual.
    public byte[] SetGpsSelect(byte value) => BuildGpsSet(CivCommands.GpsSelectLo, value);

    /// Set GPS TX Mode (1A 05 0287): 00=OFF, 01=D-PRS, 02=NMEA.
    public byte[] SetGpsTxMode(byte value) => BuildGpsSet(CivCommands.GpsTxModeLo, value);

    /// Write the manually-entered position (1A 05 0286): lat(5) lon(6) alt(4).
    public byte[] SetManualPosition(double latitude, double longitude, double? altitudeMeters) =>
        BuildGpsSet(CivCommands.GpsManualPosLo,
                    DPrsPositionCodec.EncodeManualPosition(latitude, longitude, altitudeMeters));

    /// Set the D-PRS Position symbol to Symbol No.1 and write it (1A 05 0291 then 0290=00).
    public byte[] SetDPrsSymbolNo1(string symbol) =>
        BuildGpsSet(CivCommands.GpsSymbol1Lo, DStarCodec.EncodeText(symbol, 2));

    /// Select which stored D-PRS symbol (No.1-4) is used (1A 05 0290): 00=No.1..03=No.4.
    public byte[] SelectDPrsSymbol(byte which) => BuildGpsSet(CivCommands.GpsSymbolSelLo, which);

    /// Set the D-PRS SSID code (1A 05 0295).
    public byte[] SetDPrsSsid(byte code) => BuildGpsSet(CivCommands.GpsSsidLo, code);

    /// Write D-PRS Comment No.1 (1A 05 0297, up to 43 ASCII).
    public byte[] SetDPrsCommentNo1(string comment) =>
        BuildGpsSet(CivCommands.GpsComment1Lo, DStarCodec.EncodeText(comment, 43));

    /// Select which stored D-PRS comment (No.1-4) is used (1A 05 0296): 00=No.1..03=No.4.
    public byte[] SelectDPrsComment(byte which) => BuildGpsSet(CivCommands.GpsCommentSelLo, which);

    // ── Clock / date / UTC-offset: Time-Set menu items (command 1A 05 &lt;hi&gt; &lt;lo&gt;) ──
    // A settings write is 1A 05 &lt;item hi&gt; &lt;item lo&gt; &lt;data&gt;. The clock item numbers
    // differ per radio (IC-7300 00 94/95/96, IC-7300MK2 01 32/33/36, IC-705 01 65/66/70)
    // so the model-aware Transceiver passes the item bytes in; the data-byte formats are
    // identical (see BcdCodec.EncodeDate/EncodeTime/EncodeUtcOffset). Grounded on the
    // IC-705 and IC-7300MK2 CI-V references.
    public byte[] SetTimeSetItem(byte itemHi, byte itemLo, params byte[] data) =>
        SetMenuItem(itemHi, itemLo, data);

    // ── Generic SET-menu item access (command 1A 05 &lt;item hi&gt; &lt;item lo&gt; [data]) ──
    // The radio's whole SET menu is addressable as 1A 05 items; the item numbers differ
    // per model (see the per-radio catalogs under CivEngine/SetItems). These two generic
    // methods write and read ANY item by number — the data-driven Radio Menu screen builds
    // on them, and the clock/GPS writers above are specific uses of the same frame.

    /// Write a SET-menu item: 1A 05 &lt;item hi&gt; &lt;item lo&gt; &lt;data…&gt;. The data bytes are the
    /// value in the item's own format (toggle 00/01, enum byte, level 2-byte BCD, etc.).
    public byte[] SetMenuItem(byte itemHi, byte itemLo, params byte[] data)
    {
        var d = new byte[2 + data.Length];
        d[0] = itemHi;
        d[1] = itemLo;
        data.CopyTo(d, 2);
        return Build(CivCommands.MemorySetMenu, CivCommands.GpsSetSub, d);
    }

    /// Read a SET-menu item: 1A 05 &lt;item hi&gt; &lt;item lo&gt; with no value. The radio replies
    /// with 1A 05 &lt;item hi&gt; &lt;item lo&gt; &lt;value…&gt;.
    public byte[] ReadMenuItem(byte itemHi, byte itemLo) =>
        Build(CivCommands.MemorySetMenu, CivCommands.GpsSetSub, new[] { itemHi, itemLo });
}