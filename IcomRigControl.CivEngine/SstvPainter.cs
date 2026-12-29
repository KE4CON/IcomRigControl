using System;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Turns the scans of an SSTV picture back into colored rows: plain red/green/blue, Robot 72's
/// brightness and color on every line, Robot 36's pair of lines sharing their colors, and the PD
/// modes' two rows in one scan.
/// </summary>
internal sealed class SstvPainter
{
    private readonly SstvMode _mode;
    private readonly double[][] _channels;
    private readonly double[] _previousY;

    public SstvImage Image { get; }

    public SstvPainter(SstvMode mode)
    {
        _mode = mode;
        Image = new SstvImage(mode.Width, mode.Lines);
        _channels = new double[Enum.GetValues<SstvChannel>().Length][];
        for (int i = 0; i < _channels.Length; i++) _channels[i] = new double[mode.Width];
        _previousY = new double[mode.Width];
    }

    /// <summary>One scan's values (0..255) for one component, left to right.</summary>
    public void SetScan(SstvChannel channel, double[] values) => values.CopyTo(_channels[(int)channel], 0);

    /// <summary>Paints what the scan completed. Robot 36 paints both rows of a pair on the second.</summary>
    public void FinishScan(int scan)
    {
        if (!_mode.IsColorYRyBy)
        {
            var (red, green, blue) = (Channel(SstvChannel.Red), Channel(SstvChannel.Green), Channel(SstvChannel.Blue));
            for (int x = 0; x < _mode.Width; x++)
                Image.SetPixel(x, scan, (int)Math.Round(red[x]), (int)Math.Round(green[x]), (int)Math.Round(blue[x]));
        }
        else if (_mode.RowsPerScan == 2)
        {
            PaintRow(2 * scan, Channel(SstvChannel.Y));
            PaintRow(2 * scan + 1, Channel(SstvChannel.Y2));
        }
        else if (!_mode.ChromaAlternates)
        {
            PaintRow(scan, Channel(SstvChannel.Y));
        }
        else if ((scan & 1) == 0)
        {
            Channel(SstvChannel.Y).CopyTo(_previousY, 0);
        }
        else
        {
            PaintRow(scan - 1, _previousY);
            PaintRow(scan, Channel(SstvChannel.Y));
        }
    }

    private double[] Channel(SstvChannel channel) => _channels[(int)channel];

    private void PaintRow(int row, double[] y)
    {
        var (ry, by) = (Channel(SstvChannel.Ry), Channel(SstvChannel.By));
        for (int x = 0; x < _mode.Width; x++)
        {
            var (r, g, b) = SstvColor.YRyByToRgb(y[x], ry[x], by[x]);
            Image.SetPixel(x, row, r, g, b);
        }
    }
}
