namespace IcomRigControl.CivEngine;

/// <summary>
/// A plain 24-bit RGB image buffer the SSTV modulator reads from — no UI/bitmap dependency,
/// so the DSP layer stays free of Avalonia. The UI decodes/resizes a user's picture to the
/// mode's resolution and fills one of these. Row-major, 3 bytes (R,G,B) per pixel.
/// </summary>
public sealed class SstvImage
{
    public int Width { get; }
    public int Height { get; }
    private readonly byte[] _rgb; // length = Width*Height*3

    public SstvImage(int width, int height)
    {
        if (width <= 0 || height <= 0) throw new System.ArgumentOutOfRangeException(nameof(width));
        Width = width;
        Height = height;
        _rgb = new byte[width * height * 3];
    }

    /// <summary>Construct from an existing row-major RGB buffer (length must be width*height*3).</summary>
    public SstvImage(int width, int height, byte[] rgb)
    {
        if (rgb is null) throw new System.ArgumentNullException(nameof(rgb));
        if (rgb.Length != width * height * 3)
            throw new System.ArgumentException("rgb length must be width*height*3", nameof(rgb));
        Width = width;
        Height = height;
        _rgb = rgb;
    }

    public void SetPixel(int x, int y, int r, int g, int b)
    {
        int i = (y * Width + x) * 3;
        _rgb[i] = (byte)r;
        _rgb[i + 1] = (byte)g;
        _rgb[i + 2] = (byte)b;
    }

    public (int R, int G, int B) GetPixel(int x, int y)
    {
        // Clamp so a mode asking for a row/col just past the image edge still reads a valid
        // pixel (e.g. Robot 36 averaging the last line with a nonexistent next line).
        if (x < 0) x = 0; else if (x >= Width) x = Width - 1;
        if (y < 0) y = 0; else if (y >= Height) y = Height - 1;
        int i = (y * Width + x) * 3;
        return (_rgb[i], _rgb[i + 1], _rgb[i + 2]);
    }
}
