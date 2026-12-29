using System;
using System.Linq;
using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// The full set of SSTV picture types, and the receiver on signals like the ones on the air: in
/// noise, off frequency, and from a sender whose clock differs from ours.
/// </summary>
public class SstvModesTests
{
    private const int Rate = 44100;
    private static readonly (int R, int G, int B)[] Bars =
        { (230, 230, 230), (210, 40, 40), (40, 190, 50), (40, 60, 210), (200, 180, 40), (20, 20, 20) };

    // Name, VIS code, size and transmission time as printed in the Dayton paper.
    [Theory]
    [InlineData(SstvModeId.MartinM1, 44, 320, 256, 114.3)]
    [InlineData(SstvModeId.MartinM2, 40, 320, 256, 58.06)]
    [InlineData(SstvModeId.ScottieS1, 60, 320, 256, 109.6)]
    [InlineData(SstvModeId.ScottieS2, 56, 320, 256, 71.1)]
    [InlineData(SstvModeId.ScottieDx, 76, 320, 256, 268.9)]
    [InlineData(SstvModeId.Robot36, 8, 320, 240, 36)]
    [InlineData(SstvModeId.Robot72, 12, 320, 240, 72)]
    [InlineData(SstvModeId.Pd50, 93, 320, 256, 49.7)]
    [InlineData(SstvModeId.Pd90, 99, 320, 256, 90.0)]
    [InlineData(SstvModeId.Pd120, 95, 640, 496, 126.1)]
    [InlineData(SstvModeId.Pd160, 98, 512, 400, 160.9)]
    [InlineData(SstvModeId.Pd180, 96, 640, 496, 187.1)]
    [InlineData(SstvModeId.Pd240, 97, 640, 496, 248.0)]
    [InlineData(SstvModeId.Pd290, 94, 800, 616, 288.7)]
    [InlineData(SstvModeId.PasokonP3, 113, 640, 496, 203)]
    [InlineData(SstvModeId.PasokonP5, 114, 640, 496, 304.6)]
    [InlineData(SstvModeId.PasokonP7, 115, 640, 496, 406.1)]
    [InlineData(SstvModeId.WraaseSc2180, 55, 320, 256, 182)]
    public void Mode_MatchesThePublishedTable(SstvModeId id, int vis, int width, int lines, double seconds)
    {
        var mode = SstvMode.Get(id);
        Assert.Equal((vis, width, lines), (mode.VisCode, mode.Width, mode.Lines));
        Assert.InRange(mode.ImageSeconds, seconds - 0.1, seconds + 0.1);
    }

    [Fact]
    public void EveryModeIsOfferedOnce_WithItsOwnVisCode()
    {
        Assert.Equal(Enum.GetValues<SstvModeId>().OrderBy(id => id), SstvMode.All.Select(m => m.Id).OrderBy(id => id));
        Assert.Equal(SstvMode.All.Count, SstvMode.All.Select(m => m.VisCode).Distinct().Count());
    }

    public static TheoryData<SstvModeId> AllModes()
    {
        var data = new TheoryData<SstvModeId>();
        foreach (var mode in SstvMode.All) data.Add(mode.Id);
        return data;
    }

    [Theory]
    [MemberData(nameof(AllModes))]
    public void EveryMode_IsRecognized_AndShowsTheRightColors_ThroughNoise(SstvModeId id)
    {
        var mode = SstvMode.Get(id);
        float[] audio = OnAir(Start(BarPicture(mode), id, scans: 24), snrDb: 10, seed: 3);

        var result = SstvReceiver.Decode(audio, Rate);

        Assert.True(result.Found);
        Assert.Equal(id, result.Mode);
        Assert.InRange(result.LinesDecoded, 22 * mode.RowsPerScan, 24 * mode.RowsPerScan);
        for (int bar = 0; bar < Bars.Length; bar++) AssertBar(result.Image!, bar, rows: 20, tolerance: 14);
    }

    [Fact]
    public void Pd_KeepsBothRowsOfEachScanApart()
    {
        var mode = SstvMode.Get(SstvModeId.Pd90);
        var picture = Paint(mode, (_, y) => y % 2 == 0 ? (200, 200, 200) : (60, 60, 60));
        var image = SstvReceiver.Decode(OnAir(Start(picture, mode.Id, 12)), Rate).Image!;
        for (int y = 0; y < 20; y++) Assert.InRange(image.GetPixel(160, y).G, y % 2 == 0 ? 190 : 50, y % 2 == 0 ? 210 : 70);
    }

    [Fact]
    public void Robot72_ColorsEveryLineByItself()
    {
        var mode = SstvMode.Get(SstvModeId.Robot72);
        var picture = Paint(mode, (_, y) => y % 2 == 0 ? (200, 40, 40) : (40, 40, 200));
        var image = SstvReceiver.Decode(OnAir(Start(picture, mode.Id, 12)), Rate).Image!;
        for (int y = 0; y < 10; y++)
        {
            var (r, _, b) = image.GetPixel(160, y);
            Assert.True(y % 2 == 0 ? r > b + 100 : b > r + 100, $"row {y}: red {r}, blue {b}");
        }
    }

    [Theory]
    [InlineData(80)]
    [InlineData(-80)]
    public void MistunedSignal_StillHasTheRightColors(double offsetHz)
    {
        var mode = SstvMode.ScottieS1;
        float[] audio = OnAir(Shift(Start(BarPicture(mode), mode.Id, 20), offsetHz), snrDb: 15);

        var vis = SstvVisDecoder.Detect(audio, Rate);
        Assert.True(vis.Found);
        Assert.InRange(vis.OffsetHz, offsetHz - 4, offsetHz + 4);
        var image = SstvReceiver.Decode(audio, Rate).Image!;
        for (int bar = 0; bar < Bars.Length; bar++) AssertBar(image, bar, rows: 16, tolerance: 14);
    }

    [Fact]
    public void SenderWithADifferentClock_DoesNotMakeThePictureSlant()
    {
        // One part in a thousand would push the last line of this picture over by 36 seconds x 0.001
        // = 36 ms, over a third of its width.
        var mode = SstvMode.Robot36;
        var picture = Paint(mode, (x, _) => x < mode.Width / 2 ? (230, 230, 230) : (20, 20, 20));
        float[] audio = OnAir(SstvModulator.Modulate(picture, mode.Id, (int)(Rate * 1.001)), snrDb: 12);

        var vis = SstvVisDecoder.Detect(audio, Rate);
        int from = vis.ScanStartSample - Rate / 20;
        var reader = new SstvPictureReader(mode, Rate, 0.05, vis.OffsetHz);
        reader.Add(audio.AsSpan(from));
        reader.Finish();

        Assert.Equal(mode.Lines, reader.RowsReady);
        Assert.InRange(reader.ClockError, 0.0009, 0.0011);
        var image = reader.Draw();
        foreach (int y in new[] { 1, 60, 120, 180, 238 })
        {
            int edge = Enumerable.Range(0, mode.Width).First(x => image.GetPixel(x, y).G < 125);
            Assert.InRange(edge, mode.Width / 2 - 4, mode.Width / 2 + 4);
        }
    }

    [Fact]
    public void Picture_IsTheSame_HoweverTheAudioArrives()
    {
        var mode = SstvMode.Get(SstvModeId.MartinM2);
        float[] audio = OnAir(Start(BarPicture(mode), mode.Id, 16), snrDb: 8);
        var vis = SstvVisDecoder.Detect(audio, Rate);
        int from = vis.ScanStartSample - Rate / 20;
        var whole = new SstvPictureReader(mode, Rate, 0.05, vis.OffsetHz);
        whole.Add(audio.AsSpan(from));
        var pieces = new SstvPictureReader(mode, Rate, 0.05, vis.OffsetHz);
        for (int at = from; at < audio.Length; at += 777)
            pieces.Add(audio.AsSpan(at, Math.Min(777, audio.Length - at)));

        Assert.Equal(whole.RowsReady, pieces.RowsReady);
        var (a, b) = (whole.Draw(), pieces.Draw());
        for (int y = 0; y < whole.RowsReady; y++)
            for (int x = 0; x < mode.Width; x++)
                Assert.Equal(a.GetPixel(x, y), b.GetPixel(x, y));
    }

    [Fact]
    public void Vis_IsHeardInHeavyNoise_WithTheFirstToneCutOff()
    {
        float[] body = Start(BarPicture(SstvMode.Get(SstvModeId.Pd120)), SstvModeId.Pd120, 1);
        var vis = SstvVisDecoder.Detect(OnAir(body[(int)(0.25 * Rate)..], snrDb: 0, seed: 11), Rate);
        Assert.True(vis.Found);
        Assert.Equal(SstvModeId.Pd120, vis.Mode);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void NoiseAlone_IsNotTakenForAPicture(int seed)
    {
        Assert.False(SstvVisDecoder.Detect(OnAir(new float[20 * Rate], snrDb: 0, seed: seed), Rate).Found);
    }

    private static SstvImage Paint(SstvMode mode, Func<int, int, (int R, int G, int B)> color)
    {
        var image = new SstvImage(mode.Width, mode.Lines);
        for (int y = 0; y < mode.Lines; y++)
            for (int x = 0; x < mode.Width; x++)
            {
                var (r, g, b) = color(x, y);
                image.SetPixel(x, y, r, g, b);
            }
        return image;
    }

    private static SstvImage BarPicture(SstvMode mode) => Paint(mode, (x, _) => Bars[x * Bars.Length / mode.Width]);

    // The header and the first scans of a transmission.
    private static float[] Start(SstvImage picture, SstvModeId id, int scans)
    {
        var mode = SstvMode.Get(id);
        double seconds = SstvDemodulator.VisHeaderSeconds + mode.ImageSeconds * (scans + 0.1) / mode.Scans;
        return SstvModulator.Modulate(picture, id, Rate)[..(int)(seconds * Rate)];
    }

    private static void AssertBar(SstvImage image, int bar, int rows, double tolerance)
    {
        double r = 0, g = 0, b = 0;
        int n = 0, width = image.Width / Bars.Length;
        for (int y = 2; y < rows; y++)
            for (int x = bar * width + width / 4; x < bar * width + 3 * width / 4; x++)
            {
                var (pr, pg, pb) = image.GetPixel(x, y);
                r += pr; g += pg; b += pb; n++;
            }
        var want = Bars[bar];
        Assert.InRange(r / n, want.R - tolerance, want.R + tolerance);
        Assert.InRange(g / n, want.G - tolerance, want.G + tolerance);
        Assert.InRange(b / n, want.B - tolerance, want.B + tolerance);
    }

    // Half a second of nothing in front, then noise of a given strength in a 250 to 2850 Hz channel.
    private static float[] OnAir(float[] signal, double snrDb = 60, int seed = 7)
    {
        var audio = new float[Rate / 2 + signal.Length];
        signal.CopyTo(audio, Rate / 2);
        double power = 0.8 * 0.8 / 2 / Math.Pow(10, snrDb / 10);
        double perSample = Math.Sqrt(power * (Rate / 2.0) / 2600);   // the same density, over the whole spectrum
        var random = new Random(seed);
        for (int i = 0; i < audio.Length; i++)
        {
            double gauss = Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble());
            audio[i] = (float)(0.3 * (audio[i] + perSample * gauss));
        }
        return audio;
    }

    // Moves every tone by the same number of hertz, as mistuning in SSB does.
    private static float[] Shift(float[] signal, double hz)
    {
        var baseband = new SstvBaseband(Rate, 0, Rate);
        baseband.Add(signal);
        baseband.Add(new float[Rate / 100]);
        var shifted = new float[baseband.Count];
        for (int i = 0; i < shifted.Length; i++)
        {
            var (sin, cos) = Math.SinCos(2 * Math.PI * (SstvBaseband.CenterHz + hz) * i / Rate);
            shifted[i] = (float)(2 * (baseband.Re(i) * cos - baseband.Im(i) * sin));
        }
        return shifted;
    }
}
