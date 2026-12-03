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
    public const byte UnselVfoFreq   = 0x25;
    public const byte UnselVfoMode   = 0x26;
    public const byte ScopeControl   = 0x27;
    public const byte VoiceTxMemory  = 0x28;
    public const byte VfoA           = 0x00;
    public const byte VfoB           = 0x01;
    public const byte VfoAEqualsB    = 0xA0;
    public const byte VfoSwap        = 0xB0;
    public const byte PttRx          = 0x00;
    public const byte PttTx          = 0x01;
    public const byte AfGain         = 0x01;
    public const byte RfGain         = 0x02;
    public const byte SqlLevel       = 0x03;
    public const byte RfPower        = 0x0A;
    public const byte MicGain        = 0x0B;
    public const byte CwSpeed        = 0x0C;
    public const byte MeterSql       = 0x01;
    public const byte MeterSMeter    = 0x02;
    public const byte MeterPower     = 0x11;
    public const byte MeterSwr       = 0x12;
    public const byte MeterAlc       = 0x13;
    public const byte MeterComp      = 0x14;
    public const byte MeterVd        = 0x15;
    public const byte MeterId        = 0x16;

    // Command 0F (split) data bytes
    public const byte SplitOff         = 0x00;
    public const byte SplitOn          = 0x01;
    // Command 16 (set/read function) sub-commands — repeater tone / tone squelch on-off
    public const byte FuncRepeaterTone = 0x42;
    public const byte FuncToneSquelch  = 0x43;
    // Command 1B (tone frequency) sub-commands
    public const byte ToneRepeater     = 0x00; // repeater (TX) tone frequency
    public const byte ToneSquelch      = 0x01; // tone squelch (RX) frequency
    // Command 25 (selected/unselected VFO frequency) sub-commands
    public const byte VfoSelected      = 0x00;
    public const byte VfoUnselected    = 0x01; // the transmit VFO when split is on
    // Generic function on/off data bytes
    public const byte FuncOff          = 0x00;
    public const byte FuncOn           = 0x01;
}
