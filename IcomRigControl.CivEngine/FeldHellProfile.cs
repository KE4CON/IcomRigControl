using System;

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

    /// Audio tone (Hz) the signal sits on, or the middle of the two tones. 1500 Hz is fldigi's default.
    public double CenterHz { get; }

    /// Which kind of Hell this is.
    public HellSetting Setting { get; }

    public FeldHellProfile(double centerHz = 1500.0, HellSetting? setting = null)
    {
        CenterHz = centerHz;
        Setting = setting ?? HellSetting.FeldHell;
    }

    /// Audio samples per pixel at the given sample rate (about 180 at 44100 for Feld-Hell).
    public double SamplesPerPixel(int sampleRate) => sampleRate / (ColumnRows * Setting.ColumnRate);

    public static readonly FeldHellProfile Default = new();
}

/// <summary>
/// One of the Hell modes. All paint the same 14-row columns; they differ in speed and in how a dot is
/// sent. Every number is from fldigi (src/feld/feld.cxx, feld::restart and send_symbol).
/// </summary>
/// <param name="ColumnRate">Columns per second.</param>
/// <param name="ShiftHz">0 = a dot is tone on, a gap is tone off. Otherwise the distance between two
/// tones: a dot is the lower one and a gap the upper one, on the upper sideband.</param>
/// <param name="SoftEdges">Tone on and off gently (4 ms). The two fast modes switch sharply, because
/// their dots are shorter than that.</param>
public sealed record HellSetting(string Name, double ColumnRate, double ShiftHz = 0, bool SoftEdges = true)
{
    public static readonly HellSetting FeldHell = new("Feld-Hell", 17.5);
    public static readonly HellSetting SlowHell = new("Slow Hell", 2.1875);
    public static readonly HellSetting HellX5 = new("Hell X5", 87.5, SoftEdges: false);
    public static readonly HellSetting HellX9 = new("Hell X9", 157.5, SoftEdges: false);
    public static readonly HellSetting FskHell245 = new("FSK Hell 245", 17.5, ShiftHz: 122.5);
    public static readonly HellSetting FskHell105 = new("FSK Hell 105", 17.5, ShiftHz: 55);
    public static readonly HellSetting Hell80 = new("Hell 80", 35, ShiftHz: 300);

    public static readonly HellSetting[] All = { FeldHell, SlowHell, HellX5, HellX9, FskHell245, FskHell105, Hell80 };

    /// The setting with this name, or Feld-Hell when there is none.
    public static HellSetting Find(string? name) => Array.Find(All, s => s.Name == name) ?? FeldHell;

    public override string ToString() => Name;
}
