using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// Maps a <see cref="BandOpening"/> to a traffic-light brush for the propagation
/// forecast (now-ratings chips and the 24-hour outlook cells): Good=green, Fair=amber,
/// Poor=orange, Closed=dark gray. Dedicated to the propagation forecast so it isn't
/// shared with any other row/cell visual (house rule).
/// </summary>
public class BandOpeningBrushConverter : IValueConverter
{
    public static readonly BandOpeningBrushConverter Instance = new();

    private static readonly IBrush Good = new SolidColorBrush(Color.FromRgb(0x00, 0xcc, 0x70));
    private static readonly IBrush Fair = new SolidColorBrush(Color.FromRgb(0xdd, 0xaa, 0x33));
    private static readonly IBrush Poor = new SolidColorBrush(Color.FromRgb(0xcc, 0x66, 0x33));
    private static readonly IBrush Closed = new SolidColorBrush(Color.FromRgb(0x3a, 0x3a, 0x3a));

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is BandOpening o ? o switch
        {
            BandOpening.Good => Good,
            BandOpening.Fair => Fair,
            BandOpening.Poor => Poor,
            _ => Closed,
        } : Closed;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
