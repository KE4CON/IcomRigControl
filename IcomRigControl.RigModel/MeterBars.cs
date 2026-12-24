using System;
using System.Collections.Generic;

namespace IcomRigControl.RigModel;

/// <summary>
/// Turns the decoded meter readings in a <see cref="MeterSnapshot"/> into a 0..1 bar length for the
/// segmented bar meters of the Console layout, plus the scale labels to print under each bar.
/// Presentation only: the readings themselves are decoded (and model-scaled) by MeterDecoder.
/// </summary>
/// <remarks>
/// Scale ends come from the radios' own meter calibration (see CLAUDE.md, "Cross-model CI-V audit"):
/// Vd tops out at 16 V on all three radios; Id at 4 A on the IC-705 and 25 A on the IC-7300 and
/// IC-7300MK2. Rated output is 10 W (IC-705) and 100 W (IC-7300 family). The S-meter bar gives S1-S9 the
/// first 60 % of its length and S9+1..+60 dB the rest, like the radios' own bar meter.
/// </remarks>
public static class MeterBars
{
    /// The part of the S-meter bar that S0..S9 fills; above S9 the rest covers +0..+60 dB.
    public const double SNineFraction = 0.6;

    /// Highest supply voltage on the Vd scale (all three radios).
    public const double VdFullScaleVolts = 16.0;

    /// The S-meter bar length for an S-unit reading (0..9) and, at S9, the dB over S9.
    public static double SMeter(int sUnits, double dbOverS9)
    {
        if (sUnits < 9) return Clamp(sUnits / 9.0 * SNineFraction);
        return Clamp(SNineFraction + Clamp(dbOverS9 / 60.0) * (1 - SNineFraction));
    }

    /// Output power: the snapshot already gives percent of the radio's rated power.
    public static double Power(double percent) => Clamp(percent / 100.0);

    /// SWR: 1:1 is empty, 1.5 a quarter, 2:1 under half, 3:1 two-thirds, 5:1 or worse full.
    public static double Swr(double ratio)
    {
        if (double.IsNaN(ratio) || ratio <= 1) return 0;
        if (ratio <= 1.5) return (ratio - 1) / 0.5 * 0.25;
        if (ratio <= 2) return 0.25 + (ratio - 1.5) / 0.5 * 0.20;
        if (ratio <= 3) return 0.45 + (ratio - 2) * 0.22;
        if (ratio <= 5) return 0.67 + (ratio - 3) / 2 * 0.33;
        return 1;
    }

    /// ALC: the snapshot gives 0..100 % of the radio's ALC zone.
    public static double Alc(double percent) => Clamp(percent / 100.0);

    /// Supply voltage (Vd) against the 16 V scale.
    public static double SupplyVoltage(double volts) => Clamp(volts / VdFullScaleVolts);

    /// Drain current (Id) against the model's own full scale.
    public static double Current(double amps, RadioModel model) => Clamp(amps / CurrentFullScaleAmps(model));

    /// Full scale of the Id meter in amperes: 4 A on the IC-705, 25 A on the IC-7300 family.
    public static double CurrentFullScaleAmps(RadioModel model) => model == RadioModel.IC705 ? 4.0 : 25.0;

    /// Rated RF output in watts: 10 W on the IC-705, 100 W on the IC-7300 family.
    public static int RatedPowerWatts(RadioModel model) => model == RadioModel.IC705 ? 10 : 100;

    /// The three labels printed under a bar (left, middle, right) for each transmit meter.
    public static (string Low, string Mid, string High) ScaleLabels(TxMeter meter, RadioModel model) => meter switch
    {
        TxMeter.Power => ("0", $"{RatedPowerWatts(model) / 2} W", $"{RatedPowerWatts(model)} W"),
        TxMeter.Swr => ("1", "2", "∞"),
        TxMeter.Alc => ("0", "", "ALC zone"),
        TxMeter.SupplyVoltage => ("0", "8 V", "16 V"),
        TxMeter.Current => ("0", $"{CurrentFullScaleAmps(model) / 2:0.#} A", $"{CurrentFullScaleAmps(model):0} A"),
        _ => ("", "", ""),
    };

    /// The bar length for one transmit meter from a snapshot.
    public static double Fraction(TxMeter meter, MeterSnapshot s, RadioModel model) => meter switch
    {
        TxMeter.Power => Power(s.RfPowerPercent),
        TxMeter.Swr => Swr(s.SwrRatio),
        TxMeter.Alc => Alc(s.AlcLevel),
        TxMeter.SupplyVoltage => SupplyVoltage(s.SupplyVoltage),
        TxMeter.Current => Current(s.CurrentDraw, model),
        _ => 0,
    };

    /// The reading shown beside the bar, in the meter's own unit.
    public static string ReadingText(TxMeter meter, MeterSnapshot s, RadioModel model) => meter switch
    {
        TxMeter.Power => $"{s.RfPowerPercent * RatedPowerWatts(model) / 100.0:0.#} W ({s.RfPowerPercent:0} %)",
        TxMeter.Swr => $"{s.SwrRatio:0.0}:1",
        TxMeter.Alc => $"{s.AlcLevel:0} %",
        TxMeter.SupplyVoltage => $"{s.SupplyVoltage:0.0} V",
        TxMeter.Current => $"{s.CurrentDraw:0.0} A",
        _ => "",
    };

    /// <summary>
    /// The S scale's marks for a needle meter, on the same 0..1 positions as the S bar (S1-S9 in the first
    /// 60 %, then +20 / +40 / +60 dB). Marks past S9 are "hot" (drawn red).
    /// </summary>
    public static IReadOnlyList<MeterTick> SScaleTicks { get; } = new[]
    {
        new MeterTick("1", SMeter(1, 0)), new MeterTick("3", SMeter(3, 0)), new MeterTick("5", SMeter(5, 0)),
        new MeterTick("7", SMeter(7, 0)), new MeterTick("9", SMeter(9, 0)),
        new MeterTick("+20", SMeter(9, 20), true), new MeterTick("+40", SMeter(9, 40), true),
        new MeterTick("+60", SMeter(9, 60), true),
    };

    /// <summary>
    /// The marks for one transmit meter's scale on a needle meter (Jim, 2026-12-24: a real radio's meter
    /// face carries a scale for each reading). Each mark sits where that value puts the bar, through the
    /// same functions as the bars, so the needle and the bar always agree. The values are already in real
    /// units (MeterDecoder turns the radio's raw 0-255 readings into watts, volts and amps with each
    /// radio's own calibration points), so equal steps in watts, volts or amps are equal steps here; only
    /// SWR is spread unevenly, as on a real SWR meter. SWR from 3:1 is marked hot, the program's own warning.
    /// </summary>
    public static IReadOnlyList<MeterTick> Ticks(TxMeter meter, RadioModel model)
    {
        switch (meter)
        {
            case TxMeter.Power:
            {
                int rated = RatedPowerWatts(model);
                int step = rated <= 10 ? 2 : 25;
                var list = new List<MeterTick>();
                for (int w = 0; w <= rated; w += step) list.Add(new MeterTick(w.ToString(), Power(w * 100.0 / rated)));
                return list;
            }
            case TxMeter.Swr:
                return new[]
                {
                    new MeterTick("1", Swr(1)), new MeterTick("1.5", Swr(1.5)), new MeterTick("2", Swr(2)),
                    new MeterTick("3", Swr(3), true), new MeterTick("∞", 1, true),
                };
            case TxMeter.Alc:
                return new[] { new MeterTick("0", 0), new MeterTick("50%", Alc(50)), new MeterTick("100%", Alc(100)) };
            case TxMeter.SupplyVoltage:
            {
                var list = new List<MeterTick>();
                for (int v = 0; v <= 16; v += 4) list.Add(new MeterTick(v.ToString(), SupplyVoltage(v)));
                return list;
            }
            case TxMeter.Current:
            {
                double full = CurrentFullScaleAmps(model);
                double step = full <= 4 ? 1 : 5;
                var list = new List<MeterTick>();
                for (double a = 0; a <= full + 1e-9; a += step) list.Add(new MeterTick(a.ToString("0"), Current(a, model)));
                return list;
            }
            default:
                return Array.Empty<MeterTick>();
        }
    }

    /// The short name printed at the start of a meter's scale ("PO W", "SWR", "ALC", "Vd V", "Id A").
    public static string ScaleName(TxMeter meter) => meter switch
    {
        TxMeter.Power => "PO W",
        TxMeter.Swr => "SWR",
        TxMeter.Alc => "ALC",
        TxMeter.SupplyVoltage => "Vd V",
        TxMeter.Current => "Id A",
        _ => "",
    };

    /// One plain sentence on what the meter measures, shown under it so nobody has to look it up.
    public static string Description(TxMeter meter) => meter switch
    {
        TxMeter.Power => "PO: the power going out to the antenna, in watts.",
        TxMeter.Swr => "SWR: how well the antenna takes the power. 1 is perfect; 3 or more is too high.",
        TxMeter.Alc => "ALC: how hard the radio is holding the audio back. Keep it inside the radio's ALC zone.",
        // Vd / Id wording from Icom's own IC-705 Basic manual (German edition, 2020-08-04, p.32: "Zeigt die
        // Drain-Spannung / Drain-Stromstärke der Endverstärker-MOS-FETs an"), in plain words.
        TxMeter.SupplyVoltage => "Vd: the voltage on the final amplifier transistors while you transmit (the supply voltage reaching them).",
        TxMeter.Current => "Id: the current the final amplifier transistors draw while you transmit, in amps. The whole radio draws a little more.",
        _ => "",
    };

    private static double Clamp(double v) => double.IsNaN(v) ? 0 : (v < 0 ? 0 : (v > 1 ? 1 : v));
}

/// One mark on a needle meter's scale: its label, where it sits (0..1, the same as the bar), and whether
/// it is in the red part of the scale.
public sealed record MeterTick(string Label, double At, bool Hot = false);

/// The transmit-side meters the Console layout's second bar can show.
public enum TxMeter
{
    Power,
    Swr,
    Alc,
    SupplyVoltage,
    Current,
}
