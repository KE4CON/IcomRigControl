namespace IcomRigControl.CivEngine;

/// <summary>
/// Feld-Hell (classic Hellschreiber) mode parameters. Feld-Hell is a "fuzzy"/facsimile text
/// mode: each character is painted as a dot raster, 14 rows tall, scanned one column at a time,
/// on-off keying a single audio tone. The receiver just draws the pixels it hears, so a human
/// reads the text off a scrolling raster — there is no character decoder and no error
/// correction, which is why it stays legible by eye in conditions that defeat "digital" modes.
///
/// Timing is grounded in fldigi (src/feld/feld.cxx, MODE_FELDHELL): 17.5 columns/second, 14 rows
/// per column, so 245 pixels/second (the Feld-Hell "245 baud"); the default font cell is 7
/// columns wide → 2.5 characters/second. The pixel on/off edges are raised-cosine shaped over
/// ~4 ms (fldigi's default "hard keying 0") to keep the signal inside ~245 Hz. See CLAUDE.md.
/// </summary>
public sealed class FeldHellProfile
{
    /// Columns transmitted per second (fldigi feldcolumnrate for MODE_FELDHELL).
    public const double ColumnRate = 17.5;
    /// Raster rows per column (fldigi FELD_COLUMN_LEN).
    public const int ColumnRows = 14;
    /// Pixels (raster elements) per second = ColumnRows * ColumnRate = 245.
    public const double PixelRate = ColumnRows * ColumnRate;
    /// Raised-cosine rise/fall time for a pixel edge, seconds (fldigi hardkeying 0 ≈ 4 ms).
    public const double EdgeRiseSec = 0.004;

    /// Audio tone (Hz) the OOK carrier sits on. 1500 Hz is fldigi's default Feld-Hell pitch.
    public double CenterHz { get; }

    public FeldHellProfile(double centerHz = 1500.0)
    {
        CenterHz = centerHz;
    }

    /// Audio samples per pixel at the given sample rate (≈180 at 44100).
    public double SamplesPerPixel(int sampleRate) => sampleRate / PixelRate;

    public static readonly FeldHellProfile Default = new();
}
