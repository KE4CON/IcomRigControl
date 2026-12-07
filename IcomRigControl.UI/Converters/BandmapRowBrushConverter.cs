using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// Highlights the band-map row nearest the current dial frequency (IsNearVfo) with a
/// soft green background, so "where you are on the band" stands out; every other row
/// stays the base dark row color. Dedicated to the Band Map so it isn't shared with
/// any other toggle/row visual (house rule).
/// </summary>
public class BandmapRowBrushConverter : IValueConverter
{
    public static readonly BandmapRowBrushConverter Instance = new();

    private static readonly IBrush Near = new SolidColorBrush(Color.FromRgb(0x12, 0x33, 0x1a));
    private static readonly IBrush Plain = new SolidColorBrush(Color.FromRgb(0x0d, 0x0d, 0x0d));

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is bool b && b ? Near : Plain;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
