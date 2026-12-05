namespace IcomRigControl.CivEngine;

/// <summary>
/// SSTV color ↔ audio-frequency conversions, GROUNDED VERBATIM on JL Barber (N7CXI),
/// "Proposal for SSTV Mode Specifications" (Dayton 2000), Appendix A (RGB) and Appendix B
/// (Y, R-Y, B-Y) — never guessed. The scan brightness range 0..255 maps linearly onto the
/// 1500 Hz (black) .. 2300 Hz (white) audio range.
///
/// Appendix A:  Frequency = 1500 + (ColorByte * 3.1372549);  ColorByte = (Freq - 1500) / 3.1372549
/// Appendix B:  Y  = 16.0  + (.003906 * ( 65.738*R + 129.057*G +  25.064*B))
///              RY = 128.0 + (.003906 * (112.439*R -  94.154*G -  18.285*B))
///              BY = 128.0 + (.003906 * (-37.945*R -  74.494*G + 112.439*B))
///   inverse:   R  = .003906 * (298.082*(Y-16) + 408.583*(RY-128))
///              G  = .003906 * (298.082*(Y-16) - 100.291*(BY-128) - 208.120*(RY-128))
///              B  = .003906 * (298.082*(Y-16) + 516.411*(BY-128))
/// </summary>
public static class SstvColor
{
    public const double BlackHz = 1500.0;
    public const double WhiteHz = 2300.0;
    /// 800 Hz span / 255 steps = 3.1372549 Hz per color byte (the spec's constant).
    public const double HzPerByte = 3.1372549;

    /// <summary>Audio frequency (Hz) for a 0..255 brightness/chroma byte.</summary>
    public static double FreqForByte(double colorByte) => BlackHz + colorByte * HzPerByte;

    /// <summary>0..255 brightness/chroma byte for an audio frequency (Hz), clamped.</summary>
    public static int ByteForFreq(double freqHz)
    {
        double v = (freqHz - BlackHz) / HzPerByte;
        return v < 0 ? 0 : v > 255 ? 255 : (int)System.Math.Round(v);
    }

    /// <summary>Non-linear RGB (0..255 each) → (Y, R-Y, B-Y), each scaled 0..255 (Appendix B).</summary>
    public static (double Y, double Ry, double By) RgbToYRyBy(int r, int g, int b)
    {
        double y = 16.0 + (0.003906 * (65.738 * r + 129.057 * g + 25.064 * b));
        double ry = 128.0 + (0.003906 * (112.439 * r - 94.154 * g - 18.285 * b));
        double by = 128.0 + (0.003906 * (-37.945 * r - 74.494 * g + 112.439 * b));
        return (y, ry, by);
    }

    /// <summary>(Y, R-Y, B-Y) (0..255 each) → non-linear RGB (0..255 each), clamped (Appendix B inverse).</summary>
    public static (int R, int G, int B) YRyByToRgb(double y, double ry, double by)
    {
        double r = 0.003906 * (298.082 * (y - 16.0) + 408.583 * (ry - 128.0));
        double g = 0.003906 * (298.082 * (y - 16.0) - 100.291 * (by - 128.0) - 208.120 * (ry - 128.0));
        double b = 0.003906 * (298.082 * (y - 16.0) + 516.411 * (by - 128.0));
        return (Clamp(r), Clamp(g), Clamp(b));
    }

    private static int Clamp(double v) => v < 0 ? 0 : v > 255 ? 255 : (int)System.Math.Round(v);
}
