using System.Collections.Generic;

namespace IcomRigControl.CivEngine;

/// <summary>The one-byte IC-705-only settings of full-control group 6 that are not command-16 functions.</summary>
public enum Ic705Setting
{
    /// 1A 0A: Share Pictures, 00 OFF, 01 ON, 02 ON (Repeat).
    SharePictures,
    /// 22 02: SET > DV Set > DV Data TX, 00 PTT, 01 Auto.
    DvDataTx,
    /// 22 03: SET > DV Set > DV Fast Data > Fast Data, 00 OFF, 01 ON.
    DvFastData,
    /// 22 04: SET > DV Set > DV Fast Data > GPS Data Speed, 00 Slow, 01 Fast.
    DvGpsDataSpeed,
    /// 22 05: SET > DV Set > DV Fast Data > TX Delay (PTT), 00 OFF, 01-10 seconds.
    DvTxDelay,
}

/// <summary>
/// Command bytes and value labels for <see cref="Ic705Setting"/>. Every byte and every value is
/// from the IC-705 CI-V Reference (v1, 2020-07-21): p.15 (1A 0A) and p.16 (22 02-05).
/// </summary>
public static class Ic705Settings
{
    public static IReadOnlyList<Ic705Setting> All { get; } = new[]
    {
        Ic705Setting.SharePictures, Ic705Setting.DvDataTx, Ic705Setting.DvFastData,
        Ic705Setting.DvGpsDataSpeed, Ic705Setting.DvTxDelay,
    };

    public static byte Command(Ic705Setting s) =>
        s == Ic705Setting.SharePictures ? CivCommands.MemorySetMenu : CivCommands.DvSettings;

    public static byte Sub(Ic705Setting s) => s switch
    {
        Ic705Setting.SharePictures => CivCommands.SharePicturesSub,
        Ic705Setting.DvDataTx => CivCommands.DvDataTxSub,
        Ic705Setting.DvFastData => CivCommands.DvFastDataSub,
        Ic705Setting.DvGpsDataSpeed => CivCommands.DvGpsDataSpeedSub,
        _ => CivCommands.DvTxDelaySub,
    };

    /// Find the setting a reply belongs to, from its command and sub-command.
    public static bool TryFind(byte command, byte? sub, out Ic705Setting setting)
    {
        foreach (var s in All)
        {
            if (Command(s) == command && Sub(s) == sub) { setting = s; return true; }
        }
        setting = default;
        return false;
    }

    /// The values the radio accepts, with the label the radio uses for each.
    public static IReadOnlyList<(byte Value, string Label)> Values(Ic705Setting s) => s switch
    {
        Ic705Setting.SharePictures => new (byte, string)[] { (0, "OFF"), (1, "ON"), (2, "ON (Repeat)") },
        Ic705Setting.DvDataTx => new (byte, string)[] { (0, "PTT"), (1, "Auto") },
        Ic705Setting.DvFastData => new (byte, string)[] { (0, "OFF"), (1, "ON") },
        Ic705Setting.DvGpsDataSpeed => new (byte, string)[] { (0, "Slow"), (1, "Fast") },
        _ => TxDelayValues(),
    };

    private static (byte, string)[] TxDelayValues()
    {
        var v = new (byte, string)[11];
        v[0] = (0, "OFF");
        for (int i = 1; i <= 10; i++) v[i] = ((byte)i, $"{i} s");
        return v;
    }
}
