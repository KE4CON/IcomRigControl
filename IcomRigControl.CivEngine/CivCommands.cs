namespace IcomRigControl.CivEngine;

public static class CivCommands
{
    public const byte Preamble       = 0xFE;
    public const byte EndOfMessage   = 0xFD;
    public const byte Pass           = 0xFB;
    public const byte Fail           = 0xFA;
    public const byte Addr7300       = 0x94;
    public const byte Addr7300Mk2    = 0xB6;
    public const byte Addr705        = 0xA4;
    public const byte AddrController = 0xE0;
    public const byte SetOutputFreq  = 0x00;
    public const byte SetOutputMode  = 0x01;
    public const byte ReadBandEdges  = 0x02;
    public const byte ReadFrequency  = 0x03;
    public const byte ReadMode       = 0x04;
    public const byte SetFrequency   = 0x05;
    public const byte SetMode        = 0x06;
    public const byte SelectVfo      = 0x07;
    public const byte SelectMemory   = 0x08;
    public const byte StoreToMemory  = 0x09;
    public const byte CopyMemToVfo   = 0x0A;
    public const byte ClearMemory    = 0x0B;
    public const byte ScanControl    = 0x0E;
    public const byte SplitControl   = 0x0F;
    public const byte TuningStep     = 0x10;
    public const byte Attenuator     = 0x11;
    public const byte ReadAnnounce   = 0x13;
    public const byte SetReadLevel   = 0x14;
    public const byte ReadMeter      = 0x15;
    public const byte SetReadFunction = 0x16;
    public const byte SendCwMessage  = 0x17;
    public const byte PowerControl   = 0x18;
    public const byte ReadRadioId    = 0x19;
    public const byte MemorySetMenu  = 0x1A;
    public const byte ToneFrequency  = 0x1B;
    public const byte PttTunerStatus = 0x1C;
    public const byte RitDeltaTx     = 0x21;
    // Command 21 sub-commands (RIT / delta-TX; identical on 7300, 7300MK2, 705)
    public const byte RitFrequencySub = 0x00; // 21 00: RIT offset frequency (2-byte BCD + sign)
    public const byte RitOnOffSub     = 0x01; // 21 01: RIT on/off (00/01)
    public const byte DeltaTxOnOffSub = 0x02; // 21 02: delta-TX on/off (00/01)
    public const byte UnselVfoFreq   = 0x25;
    public const byte UnselVfoMode   = 0x26;
    public const byte ScopeControl   = 0x27;
    public const byte ScopeFixedEdgesSub = 0x1E; // 27 1E: Scope Fixed-edge frequency settings
    // Command 27 scope settings (full-control pass, group 2). IC-705 CI-V reference p.15-16 and
    // IC-7300MK2 CI-V reference p.5 and p.25. 17 / 1A / 1D carry two bytes: a fixed 00 (main
    // scope) and the value. 1B / 1C / 20 carry one byte.
    public const byte ScopeHoldSub        = 0x17; // 00 00=OFF, 00 01=ON
    public const byte ScopeSweepSpeedSub  = 0x1A; // 00 00=FAST, 00 01=MID, 00 02=SLOW
    public const byte ScopeDuringTxSub    = 0x1B; // 00=OFF, 01=ON (705, MK2)
    public const byte ScopeCenterTypeSub  = 0x1C; // 00=Filter center, 01=Carrier point, 02=Carrier point (abs. freq.)
    public const byte ScopeVbwSub         = 0x1D; // 00 00=Narrow, 00 01=Wide
    public const byte ScopeMarkerPositionSub = 0x20; // 00=Filter center, 01=Carrier point (MK2 only)
    public const byte ScopeMainFixed      = 0x00; // the fixed leading byte of the two-byte settings
    public const byte VoiceTxMemory  = 0x28;
    public const byte VfoA           = 0x00;
    public const byte VfoB           = 0x01;
    public const byte VfoAEqualsB    = 0xA0;
    public const byte VfoSwap        = 0xB0;
    public const byte PttRx          = 0x00;
    public const byte PttTx          = 0x01;
    // Command 1C 01: internal antenna-tuner status (identical on 7300, 7300MK2, 705).
    public const byte TunerStatusSub = 0x01; // 1C 01: antenna-tuner status
    public const byte TunerOff       = 0x00; // tuner off (through)
    public const byte TunerOn        = 0x01; // tuner on (in line)
    public const byte TunerTune      = 0x02; // start a tuning cycle
    // Command 0E (scan) sub-commands. Stop/Start are byte-identical on all three radios;
    // 01 is context-aware (programmed scan in VFO mode, memory scan in Memory mode).
    public const byte ScanStop       = 0x00; // 0E 00: cancel/stop the current scan
    public const byte ScanStart      = 0x01; // 0E 01: start a programmed/memory scan
    public const byte ScanDeltaF     = 0x03; // 0E 03: start a ∂F scan (sweeps ±span around the current freq)
    // 0E Ax (x=1..7): select the ∂F scan span. Grounded on the IC-705/IC-7300 CI-V refs
    // (identical): A1 ±5 kHz, A2 ±10 kHz, A3 ±20 kHz, A4 ±50 kHz, A5 ±100 kHz, A6 ±500 kHz, A7 ±1 MHz.
    public const byte ScanDeltaFSpanBase = 0xA0;
    // Group 3 of the full-control pass: the rest of the scan set. IC-705 CI-V reference p.3,
    // IC-7300MK2 reference p.4-5, IC-7300 full manual command table (§19). Identical on all
    // three except 0E 24 (Mode Select scan), which only the IC-705 lists.
    public const byte ScanProgrammed     = 0x02; // 0E 02: programmed scan
    public const byte ScanFineProgrammed = 0x12; // 0E 12: fine programmed scan
    public const byte ScanFineDeltaF     = 0x13; // 0E 13: fine ∂F scan
    public const byte ScanMemory         = 0x22; // 0E 22: memory scan
    public const byte ScanSelectMemory   = 0x23; // 0E 23: select memory scan
    public const byte ScanModeSelect     = 0x24; // 0E 24: mode select scan (IC-705 only)
    public const byte ScanSelectRelease  = 0xB0; // 0E B0: this channel is not a select channel
    public const byte ScanSelectSet      = 0xB1; // 0E B1 [01-03]: make it a select channel (SEL1-3)
    public const byte ScanSelectGroup    = 0xB2; // 0E B2 00-03: scan ALL / SEL1 / SEL2 / SEL3
    public const byte ScanResumeOff      = 0xD0; // 0E D0: scan resume OFF
    public const byte ScanResumeOn       = 0xD3; // 0E D3: scan resume ON (close & delay)
    // Command 08 extras: 08 A0 0000-0100 selects a memory group (IC-705: 00-99, 0100 = call
    // channels); 08 01 00 / 01 01 select the scan edge channels P1 / P2 (IC-7300, IC-7300MK2).
    public const byte MemoryGroupSub     = 0xA0;
    public const byte MemoryScanEdgeSub  = 0x01;
    // Command 14 (level set/read) sub-commands. All carry a 2-byte BCD value
    // 0000-0255. Verified against the official IC-705 CI-V Reference Guide (the
    // level-settings command table), not assumed — see the grounded inventory.
    public const byte AfGain         = 0x01; // AF level (volume)
    public const byte RfGain         = 0x02; // RF gain
    public const byte SqlLevel       = 0x03; // squelch level
    public const byte NrLevel        = 0x06; // noise-reduction level (0-100%)
    public const byte PbtInner       = 0x07; // Twin PBT 1 position (0=CCW,128=center,255=CW)
    public const byte PbtOuter       = 0x08; // Twin PBT 2 position
    public const byte CwPitch        = 0x09; // CW pitch (0=300Hz,128=600Hz,255=900Hz)
    public const byte RfPower        = 0x0A; // RF output power
    public const byte MicGain        = 0x0B; // microphone gain
    public const byte CwSpeed        = 0x0C; // keying speed (0=6WPM,255=48WPM)
    public const byte NotchPosition  = 0x0D; // manual notch filter position
    public const byte CompLevel      = 0x0E; // speech compressor level (0-10)
    public const byte BreakInDelay   = 0x0F; // CW break-in delay (0=2.0d,255=13.0d)
    public const byte NbLevel        = 0x12; // noise-blanker level (0-100%)
    public const byte MonitorLevel   = 0x15; // TX monitor audio level (0-100%)
    public const byte VoxGain        = 0x16; // VOX gain (0-100%)
    public const byte AntiVoxGain    = 0x17; // anti-VOX gain (0-100%)
    public const byte BacklightLevel = 0x19; // LCD backlight brightness (0-100%)
    public const byte MeterSql       = 0x01;
    public const byte MeterSMeter    = 0x02;
    public const byte MeterPower     = 0x11;
    public const byte MeterSwr       = 0x12;
    public const byte MeterAlc       = 0x13;
    public const byte MeterComp      = 0x14;
    public const byte MeterVd        = 0x15;
    public const byte MeterId        = 0x16;

    // Command 0F (split / duplex) data bytes. Grounded on the IC-705 CI-V reference p.3
    // (identical on the 7300/MK2 per the cross-model audit): 00 split off, 01 split on,
    // 10 simplex, 11 DUP-, 12 DUP+.
    public const byte SplitOff         = 0x00;
    public const byte SplitOn          = 0x01;
    public const byte DuplexSimplex    = 0x10;
    public const byte DuplexMinus      = 0x11;
    public const byte DuplexPlus       = 0x12;
    // The IC-7300 and IC-7300MK2 have NO duplex (DUP-/DUP+): their 0F reads only split
    // OFF/ON (MK2 CI-V ref p.4; IC-7300 full manual §19). Repeater work on those radios
    // uses split with the "FM SPLIT Offset" Set-menu items instead. Duplex is IC-705 only.

    // Command 0C / 0D: read / send the duplex offset frequency (IC-705 only, CI-V ref
    // p.3 + the "Duplex Offset frequency setting" diagram on p.16). 3 bytes, see BcdCodec.
    public const byte ReadDuplexOffset = 0x0C;
    public const byte SetDuplexOffset  = 0x0D;

    // Command 12 00: receive antenna (RX ANT) on/off — IC-7300MK2 only (MK2 CI-V ref p.4).
    public const byte RxAntenna        = 0x12;
    public const byte RxAntennaSub     = 0x00;

    // Command 15 status reads (705 CI-V ref p.4, MK2 p.5): 00=closed/off, 01=open/on.
    public const byte MeterVariousSql  = 0x05; // squelch open, counting tone/DTCS squelch
    public const byte MeterOvf         = 0x07; // OVF (overload) indicator shown

    // Command 1A 04: the selected AGC time constant, 1 BCD byte 00-13
    // (705 CI-V ref p.19, MK2 p.20 — the same table on both).
    public const byte AgcTimeSub       = 0x04;

    // Command 1C 02: XFC — monitor the transmit frequency (00=OFF, 01=ON). 705 ref p.15,
    // MK2 ref p.4, IC-7300 full manual §19.
    public const byte XfcSub           = 0x02;
    // 1C 04: CI-V Output (for ANT), 00 OFF / 01 ON — IC-7300MK2 only (MK2 CI-V Reference command table,
    // "Sets or reads the CI-V Output (for ANT) setting"). With it on, the radio sends its frequency out
    // of the [ANT] connector's CI-V line for an external tuner or amplifier.
    public const byte CivOutputAntSub  = 0x04;

    // ── Full-control group 7 ─────────────────────────────────────────────────
    // 13 00/01/02: ask the radio to announce by its own voice synthesizer. Same on all three: IC-705
    // CI-V Reference p.3, IC-7300MK2 CI-V Reference command table, IC-7300 full manual p.19-3.
    public const byte AnnounceAll      = 0x00; // S-meter level, frequency and mode
    public const byte AnnounceFreqS    = 0x01; // frequency and S-meter level
    public const byte AnnounceMode     = 0x02; // mode (after any speech in progress)
    // 1A 07 / 1A 08: the radio's own NTP clock fetch (IC-705 and IC-7300MK2; the IC-7300 has no
    // network). 1A 07: 00 terminate, 01 initiate. 1A 08 (read only): 00 accessing or not yet tried
    // since power on, 01 succeeded, 02 failed. IC-705 CI-V Reference p.15, MK2 reference table.
    public const byte NtpAccessSub     = 0x07;
    public const byte NtpResultSub     = 0x08;
    public const byte NtpAccessing     = 0x00;
    public const byte NtpSucceeded     = 0x01;
    public const byte NtpFailed        = 0x02;

    // Command 14 05: Audio Peak Filter peak frequency, 0000=pitch-550 Hz, 0128=pitch,
    // 0255=pitch+550 Hz (IC-7300MK2 only, MK2 CI-V ref p.5).
    public const byte ApfPeak          = 0x05;
    // Command 16 (set/read function) sub-commands. Verified against the official
    // IC-705 CI-V Reference Guide (the function-settings command table).
    public const byte FuncPreamp       = 0x02; // 00=OFF,01=P.AMP1,02=P.AMP2 (VHF: 00/01)
    public const byte FuncAgc          = 0x12; // 01=FAST,02=MID,03=SLOW
    public const byte FuncNoiseBlanker = 0x22; // NB on/off
    public const byte FuncNoiseReduct  = 0x40; // NR on/off
    public const byte FuncAutoNotch    = 0x41; // ANF on/off
    public const byte FuncRepeaterTone = 0x42;
    public const byte FuncToneSquelch  = 0x43;
    public const byte FuncCompressor   = 0x44; // speech compressor on/off
    public const byte FuncMonitor      = 0x45; // TX monitor on/off
    public const byte FuncVox          = 0x46; // VOX on/off
    public const byte FuncBreakIn      = 0x47; // 00=OFF,01=Semi,02=Full
    public const byte FuncManualNotch  = 0x48; // manual notch on/off
    public const byte FuncDtcs         = 0x4B; // DTCS (digital tone squelch) on/off (grounded 705 CI-V p.4)
    public const byte FuncTwinPeak     = 0x4F; // RTTY twin-peak filter on/off
    public const byte FuncDialLock     = 0x50; // dial lock on/off
    // Function 16 32: Audio Peak Filter (IC-7300MK2 only, MK2 CI-V ref p.6):
    // 00=OFF, 01=WIDE, 02=MID, 03=NAR.
    public const byte FuncApf          = 0x32;
    public const byte ApfOff           = 0x00;
    public const byte ApfWide          = 0x01;
    public const byte ApfMid           = 0x02;
    public const byte ApfNarrow        = 0x03;
    // Function 16 58: SSB transmit bandwidth 00=WIDE, 01=MID, 02=NAR (705 ref p.5,
    // MK2 p.6, IC-7300 full manual §19).
    public const byte FuncSsbTxBandwidth = 0x58;
    public const byte TbwWide          = 0x00;
    public const byte TbwMid           = 0x01;
    public const byte TbwNarrow        = 0x02;
    // Function 16 65 IP+ and 16 66 TX Inhibit (IC-7300MK2 only, MK2 CI-V ref p.6).
    public const byte FuncIpPlus       = 0x65;
    public const byte FuncTxInhibit    = 0x66;
    // RX-refinement enums (same subs on IC-7300/MK2/705 — grounded, not assumed).
    public const byte FuncFilterShape       = 0x56; // DSP IF filter type: 00=SHARP, 01=SOFT
    public const byte FilterShapeSharp      = 0x00;
    public const byte FilterShapeSoft       = 0x01;
    public const byte FuncManualNotchWidth  = 0x57; // Manual Notch width: 00=WIDE, 01=MID, 02=NAR
    public const byte NotchWidthWide        = 0x00;
    public const byte NotchWidthMid         = 0x01;
    public const byte NotchWidthNarrow      = 0x02;

    // Preamp (16 02) values
    public const byte PreampOff        = 0x00;
    public const byte PreampAmp1       = 0x01;
    public const byte PreampAmp2       = 0x02;
    // AGC (16 12) values
    public const byte AgcFast          = 0x01;
    public const byte AgcMid           = 0x02;
    public const byte AgcSlow          = 0x03;
    // Break-in (16 47) values
    public const byte BreakInOff       = 0x00;
    public const byte BreakInSemi      = 0x01;
    public const byte BreakInFull      = 0x02;
    // Attenuator (command 11) data bytes: 00=OFF, 20=20 dB ON (IC-705 single step)
    public const byte AttOff           = 0x00;
    public const byte Att20dB          = 0x20;
    // Command 1B (tone frequency) sub-commands
    public const byte ToneRepeater     = 0x00; // repeater (TX) tone frequency
    public const byte ToneSquelch      = 0x01; // tone squelch (RX) frequency
    public const byte ToneDtcs         = 0x02; // DTCS code + polarity (1B 02)
    // Command 25 (selected/unselected VFO frequency) sub-commands
    public const byte VfoSelected      = 0x00;
    public const byte VfoUnselected    = 0x01; // the transmit VFO when split is on
    // Generic function on/off data bytes
    public const byte FuncOff          = 0x00;
    public const byte FuncOn           = 0x01;

    // ── D-STAR / DV (IC-705 only) ──────────────────────────────────────────────
    // Verified byte-for-byte against the official IC-705 CI-V Reference Guide,
    // "Command formats" section (pp. 22-25); NOT assumed — see CLAUDE.md "SCOPE
    // REVERSAL 2026-12-04" for the full grounded command map.
    public const byte DvCallSign       = 0x1F; // D-STAR call-sign / message set-read
    public const byte DvMyCall         = 0x00; // 1F 00: MY call (8) + note (4) ASCII
    public const byte DvTxCalls        = 0x01; // 1F 01: UR(8)+R1(8)+R2(8) ASCII
    public const byte DvTxMessage      = 0x02; // 1F 02: TX message (<=20 ASCII); FF stops
    public const byte DvRxData         = 0x20; // D-STAR RX call/message/status + GPS
    public const byte DvRxCategoryCall = 0x00; // 20 00 xx: RX call-sign data
    public const byte DvRxCategoryMsg  = 0x01; // 20 01 xx: RX message
    public const byte DvRxCategoryStat = 0x02; // 20 02 xx: RX status
    public const byte DvRxCategoryGps  = 0x03; // 20 03 xx: GPS/D-PRS received data
    public const byte DvGpsPosition    = 0x00; // 20 03 .. 00: D-PRS Position record
    public const byte DvGpsObject      = 0x01; // 20 03 .. 01: D-PRS Object record
    public const byte DvGpsItem        = 0x02; // 20 03 .. 02: D-PRS Item record
    public const byte DvGpsWeather     = 0x03; // 20 03 .. 03: D-PRS Weather record
    public const byte DvRxAuto         = 0x00; // ...00: auto-output on/off (20 00 00)
    public const byte DvRxRead         = 0x01; // ...01: polled read
    public const byte DvRxTransceive   = 0x02; // ...02: radio's auto-output frame
    public const byte MyPositionData   = 0x23; // 23 00: read/write the radio's own GPS position
    public const byte MyPositionSub    = 0x00;

    // ── D-PRS transmit: GPS Set menu items (command 1A 05 <2-byte item>) ──────────
    // All item numbers and value codes grounded on the IC-705 CI-V Reference GPS Set
    // table (pp. 18-21), never guessed.
    public const byte BandStackingSub  = 0x01; // 1A 01: band-stacking register contents
    // 1A 02: send/read the radio's own memory keyer contents, M1-M8. IC-705 CI-V Reference p.20,
    // IC-7300MK2 CI-V Reference p.19, IC-7300 full manual p.19-10: channel byte 01-08, then up to
    // 70 ASCII characters; '*' inserts the contest number (one channel only, else the radio says FA);
    // one or more spaces clears the channel.
    public const byte KeyerMemorySub   = 0x02;

    // ── TX band edges (command 1E) ───────────────────────────────────────────
    // IC-705 CI-V Reference p.16 (table) and p.17 "Band edge frequency settings"; IC-7300MK2 CI-V
    // Reference p.16; IC-7300 full manual command table p.19-7. Data: edge number (01-30), lower
    // edge (5-byte frequency BCD), separator 2D, higher edge (5-byte frequency BCD).
    public const byte BandEdge             = 0x1E;
    public const byte BandEdgeCountSub     = 0x00; // read the number of fixed TX bands
    public const byte BandEdgeReadSub      = 0x01; // read one fixed TX band's edges
    public const byte UserBandEdgeCountSub = 0x02; // read the number of user band edges (MK2: 30)
    public const byte UserBandEdgeSub      = 0x03; // send/read one user band edge
    public const byte BandEdgeSeparator    = 0x2D;

    // ── IC-705-only settings (full-control group 6) ──────────────────────────
    // All from the IC-705 CI-V Reference (v1, 2020-07-21): command table pp.4-5 (16 5B, 16 5D),
    // p.15 (1A 0A, 1B 07), p.16 (22 02-05) and the "DV Digital code squelch setting" format
    // (p.23: one byte, two BCD digits 00-99). The IC-7300 and IC-7300MK2 have none of these.
    public const byte FuncDigitalSquelch  = 0x5B; // 16 5B: DSQL/CSQL (DV mode only)
    public const byte DigitalSquelchOff   = 0x00;
    public const byte DigitalSquelchDsql  = 0x01; // digital call sign squelch
    public const byte DigitalSquelchCsql  = 0x02; // digital code squelch
    public const byte FuncToneSquelchType = 0x5D; // 16 5D: 00 OFF, 01 TONE, 02 TSQL, 03 DTCS,
                                                  // 06 DTCS(T), 07 TONE(T)/DTCS(R),
                                                  // 08 DTCS(T)/TSQL(R), 09 TONE(T)/TSQL(R)
    public const byte CsqlCodeSub         = 0x07; // 1B 07: CSQL code, 00-99 (DV mode)
    public const byte SharePicturesSub    = 0x0A; // 1A 0A: 00 OFF, 01 ON, 02 ON (Repeat)
    public const byte DvSettings          = 0x22; // 22: DV data and SET > DV Set items
    public const byte DvDataTxSub         = 0x02; // 22 02: DV Data TX, 00 PTT, 01 Auto
    public const byte DvFastDataSub       = 0x03; // 22 03: DV Fast Data, 00 OFF, 01 ON
    public const byte DvGpsDataSpeedSub   = 0x04; // 22 04: GPS Data Speed, 00 Slow, 01 Fast
    public const byte DvTxDelaySub        = 0x05; // 22 05: TX Delay (PTT), 00 OFF, 01-10 seconds
    public const byte GpsSetSub        = 0x05; // 1A 05: the GPS Set menu group
    // 1A 03: send/read the selected IF filter width (one BCD byte, an index; see FilterWidth).
    // IC-705 CI-V Reference command table p.5 and "IF filter width settings" p.19.
    public const byte FilterWidthSub   = 0x03;
    // 1A 0B: read the type of power supply the radio is running on, based on the current
    // voltage (00 = External power supply, 01 = Battery pack). Grounded on the IC-705 CI-V
    // Reference (Cmd 1A, Sub 0B, p.15), not assumed. Meaningful chiefly on the IC-705.
    public const byte PowerSourceSub   = 0x0B;
    public const byte PowerSourceExternal = 0x00;
    public const byte PowerSourceBattery  = 0x01;
    public const byte GpsItemHi        = 0x02; // every GPS-Set item below is 02 xx
    public const byte GpsSelectLo      = 0x81; // 1A 05 0281: GPS Select (00=OFF,01=ON,02=Manual)
    public const byte GpsManualPosLo   = 0x86; // 1A 05 0286: Manual Position (lat5 lon6 alt4)
    public const byte GpsTxModeLo      = 0x87; // 1A 05 0287: GPS TX Mode (00=OFF,01=D-PRS,02=NMEA)
    public const byte GpsSymbolSelLo   = 0x90; // 1A 05 0290: D-PRS symbol select (00=No.1..03=No.4)
    public const byte GpsSymbol1Lo     = 0x91; // 1A 05 0291: D-PRS Symbol No.1 (2 ASCII)
    public const byte GpsSsidLo        = 0x95; // 1A 05 0295: D-PRS SSID code
    public const byte GpsCommentSelLo  = 0x96; // 1A 05 0296: D-PRS comment select (00=No.1..03=No.4)
    public const byte GpsComment1Lo    = 0x97; // 1A 05 0297: D-PRS Comment No.1 (<=43 ASCII)
    // GPS Select values
    public const byte GpsSelectOff     = 0x00;
    public const byte GpsSelectOn      = 0x01; // internal GPS
    public const byte GpsSelectManual  = 0x02;
    // GPS TX Mode values
    public const byte GpsTxOff         = 0x00;
    public const byte GpsTxDPrs        = 0x01;
    public const byte GpsTxNmea        = 0x02;

    // D-STAR ASCII field lengths (fixed, per the reference).
    public const int DvCallLength      = 8;  // one call sign field
    public const int DvNoteLength      = 4;  // MY-call note
    public const int DvMessageLength   = 20; // TX message
}
