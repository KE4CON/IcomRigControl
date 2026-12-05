using System.Collections.Generic;

namespace IcomRigControl.CivEngine;

/// <summary>The SSTV modes this app can transmit.</summary>
public enum SstvModeId { MartinM1, ScottieS1, Robot36 }

/// <summary>Which image component a scan element carries.</summary>
public enum SstvChannel { Red, Green, Blue, Y, Ry, By }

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
/// 1200 Hz, porch/separator = 1500 Hz (except Robot 36's 1900/2300 Hz chroma separators); the
/// scan brightness range is 1500 Hz (black) .. 2300 Hz (white), per <see cref="SstvColor"/>.
/// </summary>
public sealed class SstvMode
{
    public SstvModeId Id { get; }
    public string DisplayName { get; }
    public int VisCode { get; }
    public int Width { get; }
    public int Lines { get; }
    public bool IsColorYRyBy { get; }   // true = Robot 36 (Y/R-Y/B-Y); false = RGB

    private readonly System.Func<int, IReadOnlyList<SstvElement>> _buildLine;

    private SstvMode(SstvModeId id, string name, int vis, int width, int lines, bool yryby,
        System.Func<int, IReadOnlyList<SstvElement>> buildLine)
    {
        Id = id; DisplayName = name; VisCode = vis; Width = width; Lines = lines;
        IsColorYRyBy = yryby; _buildLine = buildLine;
    }

    /// <summary>The ordered elements of scan line <paramref name="line"/> (0-based).</summary>
    public IReadOnlyList<SstvElement> Line(int line) => _buildLine(line);

    public static SstvMode Get(SstvModeId id) => id switch
    {
        SstvModeId.MartinM1 => MartinM1,
        SstvModeId.ScottieS1 => ScottieS1,
        SstvModeId.Robot36 => Robot36,
        _ => throw new System.ArgumentOutOfRangeException(nameof(id)),
    };

    public static readonly IReadOnlyList<SstvMode> All = new[] { MartinM1Mode(), ScottieS1Mode(), Robot36Mode() };
    public static SstvMode MartinM1 { get; } = All[0];
    public static SstvMode ScottieS1 { get; } = All[1];
    public static SstvMode Robot36 { get; } = All[2];

    // ---- Martin M1 (Dayton paper, MARTIN MODES) ----------------------------------------
    // VIS 44, RGB, scan order G,B,R, 256 lines, 320 px, scan 146.432 ms (.4576 ms/px).
    // Per line: sync 4.862 ms@1200, porch 0.572 ms@1500, G, sep 0.572@1500, B, sep, R, sep.
    private static SstvMode MartinM1Mode()
    {
        const double scan = 146.432;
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
        return new SstvMode(SstvModeId.MartinM1, "Martin M1", 44, 320, 256, false, _ => line);
    }

    // ---- Scottie S1 (Dayton paper, SCOTTIE MODES) --------------------------------------
    // VIS 60, RGB, scan order G,B,R, 256 lines, 320 px, scan 138.240 ms (.4320 ms/px).
    // The FIRST line only begins with a 9.0 ms@1200 "starting" sync pulse; the regular sync
    // (9.0 ms@1200) sits BETWEEN the Blue and Red scans, not at the line break. Per line
    // (steps 2-8): sep 1.5@1500, G, sep 1.5@1500, B, sync 9.0@1200, porch 1.5@1500, R.
    private static SstvMode ScottieS1Mode()
    {
        const double scan = 138.240;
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
        return new SstvMode(SstvModeId.ScottieS1, "Scottie S1", 60, 320, 256, false,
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
            l => (l & 1) == 0 ? even : odd);
    }
}
