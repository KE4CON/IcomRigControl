using System;
using System.Collections.Generic;

namespace IcomRigControl.RigModel;

/// <summary>
/// One amateur band a radio can operate on: a short label (e.g. "20m"), the
/// band's edges in Hz, and the frequency a "band" button tunes to — the center
/// of the band.
/// </summary>
public sealed record Band(string Label, long LowHz, long HighHz, long CenterHz);

/// <summary>
/// The amateur bands each supported radio covers, and the radio's general tuning
/// coverage. Band edges are the US amateur allocations (ARRL band plan) and match
/// <c>IcomRigControl.Services.Bands.FromHz</c>. CenterHz is the midpoint of the
/// band — except 60 m, which is channelized, where it is the middle 60 m channel
/// (channel 3, 5.3570 MHz), a real usable frequency rather than a dead midpoint.
///
/// Layer note (CLAUDE.md): this is radio-capability knowledge, so it lives in
/// RigModel. The UI builds its band buttons from <see cref="ForModel"/> using the
/// model chosen in Settings, so the IC-705 (which also does 2 m / 70 cm) shows
/// those extra bands while the IC-7300 / MK2 show HF + 6 m only.
/// </summary>
public static class BandPlan
{
    private static Band Mid(string label, double lowMhz, double highMhz)
        => new(
            label,
            (long)Math.Round(lowMhz * 1_000_000.0),
            (long)Math.Round(highMhz * 1_000_000.0),
            (long)Math.Round((lowMhz + highMhz) / 2.0 * 1_000_000.0));

    // HF + 6 m — every supported radio (IC-7300, IC-7300MK2, IC-705).
    private static readonly Band[] HfAnd6m =
    {
        Mid("160m", 1.8, 2.0),
        Mid("80m", 3.5, 4.0),
        // 60 m is channelized in the US (five channels). Use the middle channel
        // (channel 3, 5.3570 MHz) as the "center" — an actual usable frequency.
        new Band("60m", 5_330_500, 5_403_500, 5_357_000),
        Mid("40m", 7.0, 7.3),
        Mid("30m", 10.1, 10.15),
        Mid("20m", 14.0, 14.35),
        Mid("17m", 18.068, 18.168),
        Mid("15m", 21.0, 21.45),
        Mid("12m", 24.89, 24.99),
        Mid("10m", 28.0, 29.7),
        Mid("6m", 50.0, 54.0),
    };

    // VHF / UHF — IC-705 only (the IC-7300 / MK2 have no 2 m / 70 cm hardware).
    private static readonly Band[] VhfUhf =
    {
        Mid("2m", 144.0, 148.0),
        Mid("70cm", 420.0, 450.0),
    };

    /// <summary>The amateur bands the given radio can operate on, HF upward.</summary>
    public static IReadOnlyList<Band> ForModel(RadioModel model)
    {
        var list = new List<Band>(HfAnd6m);
        if (model == RadioModel.IC705)
            list.AddRange(VhfUhf);
        return list;
    }

    /// <summary>
    /// The radio's general tuning coverage in Hz, used to disambiguate a typed
    /// frequency (is "14074000" meant as MHz, kHz, or Hz?). Generous RX coverage
    /// per Icom's specifications: IC-7300 / MK2 ≈ 0.030–74.8 MHz; IC-705 also does
    /// VHF/UHF, ≈ 0.030–470 MHz (with gaps).
    /// </summary>
    public static (long MinHz, long MaxHz) CoverageHz(RadioModel model)
        => model == RadioModel.IC705
            ? (30_000L, 470_000_000L)
            : (30_000L, 74_800_000L);

    /// <summary>A friendly name for the radio model (e.g. "IC-705").</summary>
    public static string DisplayName(RadioModel model) => model switch
    {
        RadioModel.IC7300 => "IC-7300",
        RadioModel.IC7300MK2 => "IC-7300MK2",
        RadioModel.IC705 => "IC-705",
        _ => model.ToString()
    };
}
