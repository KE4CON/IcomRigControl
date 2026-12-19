namespace IcomRigControl.RigModel;

/// <summary>
/// One SWR meter reply (CI-V 15 12), stamped the moment it arrived, with the
/// frequency the radio was on and the latest RF power-output reading (15 11).
/// Raised by <see cref="Transceiver.SwrMeasured"/> for EVERY SWR reply, so a
/// consumer (the Tune window) sees each reading with no extra poll of delay.
/// PowerPercent is what tells a real reading from a receive-time 1.0: the radio
/// only measures SWR while it is putting out RF.
/// </summary>
public readonly record struct SwrReading(
    DateTimeOffset Timestamp,
    long FrequencyHz,
    double Swr,
    double PowerPercent,
    bool Transmitting);

/// Which meters the background poll reads each cycle.
public enum MeterPollSet
{
    /// All six meters (S, Po, SWR, ALC, Vd, Id) — the normal dashboard poll.
    All,
    /// Only Po and SWR — the fast poll used while tuning an antenna, so each
    /// cycle is two short frames and can run about ten times a second.
    Tune,
}

/// The selected VFO's mode, data-mode flag and filter number, as read with
/// CI-V 26 00 (or, if the radio does not answer that, the plain 04 mode read
/// with DataMode false and Filter 1). Used to put the radio back exactly as it
/// was after a tune carrier or SWR sweep.
public readonly record struct OperatingModeState(byte ModeCode, bool DataMode, byte Filter, bool FromCommand26);
