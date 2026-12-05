using System;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using IcomRigControl.CivEngine;

namespace IcomRigControl.UI;

/// <summary>
/// Loads an image file from disk and converts it to an <see cref="SstvImage"/> sized exactly to
/// the chosen SSTV mode's width × lines. The source is scaled to FIT (preserving aspect ratio)
/// and centered on a black background — "letterboxed" — so a photo of any shape transmits without
/// distortion, matching what SSTV software like MMSSTV does. Avalonia does the decode + scale
/// (so it handles PNG/JPG/BMP/GIF uniformly); we then read the pixels back as BGRA and repack
/// them into the SSTV image's 24-bit RGB buffer.
/// </summary>
public static class SstvImageLoader
{
    /// <summary>
    /// Decode <paramref name="path"/>, fit-and-center it into a <paramref name="mode"/>-sized
    /// frame, and return it as an <see cref="SstvImage"/>. Throws if the file cannot be decoded.
    /// </summary>
    public static SstvImage Load(string path, SstvMode mode)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("No image path.", nameof(path));
        using var source = new Bitmap(path);
        return Fit(source, mode);
    }

    /// <summary>Scale <paramref name="source"/> to fit, centered on black, into the mode frame.</summary>
    public static SstvImage Fit(Bitmap source, SstvMode mode)
    {
        int w = mode.Width, h = mode.Lines;

        // Fit the source inside w×h preserving aspect ratio (letterbox).
        double srcW = source.PixelSize.Width, srcH = source.PixelSize.Height;
        double scale = Math.Min(w / srcW, h / srcH);
        double dw = srcW * scale, dh = srcH * scale;
        double dx = (w - dw) / 2.0, dy = (h - dh) / 2.0;

        // Render the scaled source onto a black w×h surface.
        var rtb = new RenderTargetBitmap(new PixelSize(w, h), new Vector(96, 96));
        using (var ctx = rtb.CreateDrawingContext())
        {
            ctx.FillRectangle(Brushes.Black, new Rect(0, 0, w, h));
            ctx.DrawImage(source,
                new Rect(0, 0, srcW, srcH),
                new Rect(dx, dy, dw, dh));
        }

        return FromBgraBitmap(rtb, w, h);
    }

    /// <summary>
    /// Build a displayable bitmap of an <see cref="SstvImage"/> so the operator sees EXACTLY what
    /// will be transmitted (already fit-and-letterboxed to the mode frame). Pixels are written as
    /// BGRA8888.
    /// </summary>
    public static Bitmap ToPreviewBitmap(SstvImage img)
    {
        int w = img.Width, h = img.Height;
        var wb = new WriteableBitmap(new PixelSize(w, h), new Vector(96, 96),
            PixelFormat.Bgra8888, AlphaFormat.Opaque);
        using (var fb = wb.Lock())
        {
            int stride = fb.RowBytes;
            var row = new byte[stride];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var (r, g, b) = img.GetPixel(x, y);
                    int i = x * 4;
                    row[i] = (byte)b; row[i + 1] = (byte)g; row[i + 2] = (byte)r; row[i + 3] = 255;
                }
                Marshal.Copy(row, 0, fb.Address + y * stride, stride);
            }
        }
        return wb;
    }

    /// <summary>Read a w×h bitmap's pixels (BGRA8888) back into an SSTV RGB image.</summary>
    private static SstvImage FromBgraBitmap(RenderTargetBitmap rtb, int w, int h)
    {
        int stride = w * 4;
        int size = stride * h;
        var buffer = Marshal.AllocHGlobal(size);
        try
        {
            rtb.CopyPixels(new PixelRect(0, 0, w, h), buffer, size, stride);
            var bytes = new byte[size];
            Marshal.Copy(buffer, bytes, 0, size);
            var img = new SstvImage(w, h);
            for (int y = 0; y < h; y++)
            {
                int row = y * stride;
                for (int x = 0; x < w; x++)
                {
                    int i = row + x * 4;
                    byte b = bytes[i], g = bytes[i + 1], r = bytes[i + 2]; // BGRA
                    img.SetPixel(x, y, r, g, b);
                }
            }
            return img;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }
}
