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

    private static double Clamp(double v) => double.IsNaN(v) ? 0 : (v < 0 ? 0 : (v > 1 ? 1 : v));
}

/// The transmit-side meters the Console layout's second bar can show.
public enum TxMeter
{
    Power,
    Swr,
    Alc,
    SupplyVoltage,
    Current,
}
