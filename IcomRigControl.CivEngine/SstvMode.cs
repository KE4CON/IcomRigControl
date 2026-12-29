using System.Collections.Generic;

namespace IcomRigControl.CivEngine;

/// <summary>The SSTV modes this app can send and receive. Settings store the name, so never rename one.</summary>
public enum SstvModeId
{
    MartinM1, ScottieS1, Robot36,
    MartinM2, ScottieS2, ScottieDx, Robot72,
    Pd50, Pd90, Pd120, Pd160, Pd180, Pd240, Pd290,
    PasokonP3, PasokonP5, PasokonP7,
    WraaseSc2180,
}

/// <summary>
/// Which image component a scan element carries. <see cref="Y2"/> is the brightness of the SECOND
/// picture row in the PD modes, which send two rows in every scan line.
/// </summary>
public enum SstvChannel { Red, Green, Blue, Y, Ry, By, Y2 }

/// <summary>
/// One element of a scan line: either a fixed TONE (<see cref="IsScan"/> = false — a sync,
/// porch or separator pulse held at <see cref="Hz"/> for <see cref="Ms"/>) or a SCAN
/// (<see cref="IsScan"/> = true — <see cref="Channel"/> swept left→right across the whole
/// row over <see cref="Ms"/>, one frequency per pixel).
/// </summary>
public readonly record struct SstvElement(bool IsScan, double Ms, double Hz, SstvChannel Channel)
{
    public static SstvElement Tone(double ms, double hz) => new(false, ms, hz, SstvChannel.Y);
    public static SstvElement Scan(double ms, SstvChannel ch) => new(true, ms, 0, ch);
}

/// <summary>
/// An SSTV mode's structure and timing. ALL constants GROUNDED VERBATIM on JL Barber (N7CXI),
/// "Proposal for SSTV Mode Specifications" (Dayton 2000) — see each mode's remarks. Sync =
/// 1200 Hz, porch/separator = 1500 Hz (except the Robot modes' 1900/2300 Hz chroma separators); the
/// scan brightness range is 1500 Hz (black) .. 2300 Hz (white), per <see cref="SstvColor"/>.
/// </summary>
public sealed class SstvMode
{
    public SstvModeId Id { get; }
    public string DisplayName { get; }
    public int VisCode { get; }
    public int Width { get; }
    public int Lines { get; }
    public bool IsColorYRyBy { get; }   // true = Robot and PD (Y/R-Y/B-Y); false = RGB

    /// <summary>Picture rows carried by one scan on the air: 2 in the PD modes, otherwise 1.</summary>
    public int RowsPerScan { get; }

    /// <summary>How many scans (one sync pulse each) make up the picture.</summary>
    public int Scans => Lines / RowsPerScan;

    /// <summary>
    /// True for Robot 36 only: the two color-difference signals take turns, R-Y on even lines and
    /// B-Y on odd lines, so a pair of lines is needed to color either of them.
    /// </summary>
    public bool ChromaAlternates { get; }

    /// <summary>On-air time of the whole picture in seconds, without the VIS header.</summary>
    public double ImageSeconds { get; }

    private readonly System.Func<int, IReadOnlyList<SstvElement>> _buildLine;

    private SstvMode(SstvModeId id, string name, int vis, int width, int lines, bool yryby,
        System.Func<int, IReadOnlyList<SstvElement>> buildLine, int rowsPerScan = 1, bool chromaAlternates = false)
    {
        Id = id; DisplayName = name; VisCode = vis; Width = width; Lines = lines;
        IsColorYRyBy = yryby; _buildLine = buildLine;
        RowsPerScan = rowsPerScan; ChromaAlternates = chromaAlternates;

        double ms = 0;
        for (int scan = 0; scan < Scans; scan++)
            foreach (var element in buildLine(scan)) ms += element.Ms;
        ImageSeconds = ms / 1000.0;
    }

    /// <summary>
    /// The ordered elements of scan <paramref name="line"/> (0-based, 0 .. <see cref="Scans"/> - 1).
    /// One scan is one picture row, except in the PD modes where it is two.
    /// </summary>
    public IReadOnlyList<SstvElement> Line(int line) => _buildLine(line);

    public static SstvMode Get(SstvModeId id)
    {
        foreach (var mode in All)
            if (mode.Id == id) return mode;
        throw new System.ArgumentOutOfRangeException(nameof(id));
    }

    /// <summary>Every mode, by family, in the order the picker shows them.</summary>
    public static readonly IReadOnlyList<SstvMode> All = new[]
    {
        Martin(SstvModeId.MartinM1, "Martin M1", 44, 146.432),
        Martin(SstvModeId.MartinM2, "Martin M2", 40, 73.216),
        Scottie(SstvModeId.ScottieS1, "Scottie S1", 60, 138.240),
        Scottie(SstvModeId.ScottieS2, "Scottie S2", 56, 88.064),
        Scottie(SstvModeId.ScottieDx, "Scottie DX", 76, 345.6),
        Robot36Mode(),
        Robot72Mode(),
        Pd(SstvModeId.Pd50, "PD50", 93, 320, 256, 91.520),
        Pd(SstvModeId.Pd90, "PD90", 99, 320, 256, 170.240),
        Pd(SstvModeId.Pd120, "PD120", 95, 640, 496, 121.600),
        Pd(SstvModeId.Pd160, "PD160", 98, 512, 400, 195.584),
        Pd(SstvModeId.Pd180, "PD180", 96, 640, 496, 183.040),
        Pd(SstvModeId.Pd240, "PD240", 97, 640, 496, 244.480),
        Pd(SstvModeId.Pd290, "PD290", 94, 800, 616, 228.800),
        Pasokon(SstvModeId.PasokonP3, "Pasokon P3", 113, 4800),
        Pasokon(SstvModeId.PasokonP5, "Pasokon P5", 114, 3200),
        Pasokon(SstvModeId.PasokonP7, "Pasokon P7", 115, 2400),
        WraaseSc2180Mode(),
    };

    public static SstvMode MartinM1 { get; } = Get(SstvModeId.MartinM1);
    public static SstvMode ScottieS1 { get; } = Get(SstvModeId.ScottieS1);
    public static SstvMode Robot36 { get; } = Get(SstvModeId.Robot36);

    // ---- Martin M1, M2 (Dayton paper, MARTIN MODES) ------------------------------------
    // VIS 44 / 40, RGB, scan order G,B,R, 256 lines, 320 px, scan 146.432 ms (.4576 ms/px) /
    // 73.216 ms (.2288 ms/px). Per line: sync 4.862 ms@1200, porch 0.572 ms@1500, G, sep 0.572@1500, B, sep, R, sep.
    private static SstvMode Martin(SstvModeId id, string name, int vis, double scan)
    {
        var line = new SstvElement[]
        {
            SstvElement.Tone(4.862, 1200),
            SstvElement.Tone(0.572, 1500),
            SstvElement.Scan(scan, SstvChannel.Green),
            SstvElement.Tone(0.572, 1500),
            SstvElement.Scan(scan, SstvChannel.Blue),
            SstvElement.Tone(0.572, 1500),
            SstvElement.Scan(scan, SstvChannel.Red),
            SstvElement.Tone(0.572, 1500),
        };
        return new SstvMode(id, name, vis, 320, 256, false, _ => line);
    }

    // ---- Scottie S1, S2, DX (Dayton paper, SCOTTIE MODES) ------------------------------
    // VIS 60 / 56 / 76, RGB, scan order G,B,R, 256 lines, 320 px, scan 138.240 ms (.4320 ms/px)
    // / 88.064 ms (.2752 ms/px) / 345.6 ms (1.0800 ms/px).
    // The FIRST line only begins with a 9.0 ms@1200 "starting" sync pulse; the regular sync
    // (9.0 ms@1200) sits BETWEEN the Blue and Red scans, not at the line break. Per line
    // (steps 2-8): sep 1.5@1500, G, sep 1.5@1500, B, sync 9.0@1200, porch 1.5@1500, R.
    private static SstvMode Scottie(SstvModeId id, string name, int vis, double scan)
    {
        SstvElement[] regular =
        {
            SstvElement.Tone(1.5, 1500),
            SstvElement.Scan(scan, SstvChannel.Green),
            SstvElement.Tone(1.5, 1500),
            SstvElement.Scan(scan, SstvChannel.Blue),
            SstvElement.Tone(9.0, 1200),
            SstvElement.Tone(1.5, 1500),
            SstvElement.Scan(scan, SstvChannel.Red),
        };
        var first = new List<SstvElement>(regular.Length + 1) { SstvElement.Tone(9.0, 1200) };
        first.AddRange(regular);
        return new SstvMode(id, name, vis, 320, 256, false,
            l => l == 0 ? first : regular);
    }

    // ---- Robot 36 (Dayton paper, ROBOT 36 COLOR) ---------------------------------------
    // VIS 8, Y/R-Y/B-Y, 240 lines, 320 px. Y scan 88.0 ms (.275 ms/px), chroma 44 ms
    // (.1375 ms/px). Even lines carry R-Y, odd lines carry B-Y (each averaged over the
    // even/odd pair). Even line: sync 9@1200, porch 3@1500, Y, sep 4.5@1500, porch 1.5@1900,
    // R-Y. Odd line: sync 9@1200, porch 3@1500, Y, sep 4.5@2300, porch 1.5@1900, B-Y.
    private static SstvMode Robot36Mode()
    {
        const double y = 88.0, chroma = 44.0;
        SstvElement[] even =
        {
            SstvElement.Tone(9.0, 1200),
            SstvElement.Tone(3.0, 1500),
            SstvElement.Scan(y, SstvChannel.Y),
            SstvElement.Tone(4.5, 1500),
            SstvElement.Tone(1.5, 1900),
            SstvElement.Scan(chroma, SstvChannel.Ry),
        };
        SstvElement[] odd =
        {
            SstvElement.Tone(9.0, 1200),
            SstvElement.Tone(3.0, 1500),
            SstvElement.Scan(y, SstvChannel.Y),
            SstvElement.Tone(4.5, 2300),
            SstvElement.Tone(1.5, 1900),
            SstvElement.Scan(chroma, SstvChannel.By),
        };
        return new SstvMode(SstvModeId.Robot36, "Robot 36", 8, 320, 240, true,
            l => (l & 1) == 0 ? even : odd, chromaAlternates: true);
    }

    // ---- Robot 72 (Dayton paper, ROBOT 72 COLOR) ---------------------------------------
    // VIS 12, Y/R-Y/B-Y, 240 lines, 320 px. Every line carries its own colors: sync 9@1200,
    // porch 3@1500, Y 138 ms, sep 4.5@1500, porch 1.5@1900, R-Y 69 ms, sep 4.5@2300,
    // porch 1.5@1500, B-Y 69 ms.
    private static SstvMode Robot72Mode()
    {
        const double y = 138.0, chroma = 69.0;
        SstvElement[] line =
        {
            SstvElement.Tone(9.0, 1200),
            SstvElement.Tone(3.0, 1500),
            SstvElement.Scan(y, SstvChannel.Y),
            SstvElement.Tone(4.5, 1500),
            SstvElement.Tone(1.5, 1900),
            SstvElement.Scan(chroma, SstvChannel.Ry),
            SstvElement.Tone(4.5, 2300),
            SstvElement.Tone(1.5, 1500),
            SstvElement.Scan(chroma, SstvChannel.By),
        };
        return new SstvMode(SstvModeId.Robot72, "Robot 72", 12, 320, 240, true, _ => line);
    }

    // ---- PD modes (Dayton paper, PD MODES) ---------------------------------------------
    // Two picture rows in every scan: sync 20@1200, porch 2.08@1500, Y of the first row, R-Y
    // averaged over both rows, B-Y averaged over both rows, Y of the second row. All four
    // scans take the same time.
    private static SstvMode Pd(SstvModeId id, string name, int vis, int width, int lines, double scan)
    {
        SstvElement[] pair =
        {
            SstvElement.Tone(20.0, 1200),
            SstvElement.Tone(2.08, 1500),
            SstvElement.Scan(scan, SstvChannel.Y),
            SstvElement.Scan(scan, SstvChannel.Ry),
            SstvElement.Scan(scan, SstvChannel.By),
            SstvElement.Scan(scan, SstvChannel.Y2),
        };
        return new SstvMode(id, name, vis, width, lines, true, _ => pair, rowsPerScan: 2);
    }

    // ---- Pasokon P3, P5, P7 (Dayton paper, PASOKON "P" MODES) --------------------------
    // RGB, scan order R,G,B, 640x496. The paper gives rounded milliseconds and says the pixel
    // clock divides evenly into an RS-232 rate; the exact values are whole numbers of clock
    // ticks at 4800 / 3200 / 2400 per second: sync 25, porch 5, pixel 1 (P3: 5.208 / 1.042 /
    // .2083 ms, as printed). Per line: sync, porch, R, porch, G, porch, B, porch.
    private static SstvMode Pasokon(SstvModeId id, string name, int vis, double ticksPerSecond)
    {
        double tick = 1000.0 / ticksPerSecond;
        double sync = 25 * tick, porch = 5 * tick, scan = 640 * tick;
        SstvElement[] line =
        {
            SstvElement.Tone(sync, 1200),
            SstvElement.Tone(porch, 1500),
            SstvElement.Scan(scan, SstvChannel.Red),
            SstvElement.Tone(porch, 1500),
            SstvElement.Scan(scan, SstvChannel.Green),
            SstvElement.Tone(porch, 1500),
            SstvElement.Scan(scan, SstvChannel.Blue),
            SstvElement.Tone(porch, 1500),
        };
        return new SstvMode(id, name, vis, 640, 496, false, _ => line);
    }

    // ---- Wraase SC2-180 (Dayton paper, WRASSE SC2-180) ---------------------------------
    // VIS 55, RGB, scan order R,G,B, 256 lines, 320 px, scan 235.000 ms (.7344 ms/px). Per line:
    // sync 5.5225@1200, porch 0.5@1500, then the three colors with nothing between them.
    // SC2-120 is left out on purpose: the published descriptions of it disagree.
    private static SstvMode WraaseSc2180Mode()
    {
        const double scan = 235.0;
        SstvElement[] line =
        {
            SstvElement.Tone(5.5225, 1200),
            SstvElement.Tone(0.5, 1500),
            SstvElement.Scan(scan, SstvChannel.Red),
            SstvElement.Scan(scan, SstvChannel.Green),
            SstvElement.Scan(scan, SstvChannel.Blue),
        };
        return new SstvMode(SstvModeId.WraaseSc2180, "Wraase SC2-180", 55, 320, 256, false, _ => line);
    }
}
