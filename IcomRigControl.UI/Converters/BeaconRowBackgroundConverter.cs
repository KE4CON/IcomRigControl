using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// Highlights the NCDXF beacon row that is transmitting right now (IsCurrent) with a
/// soft gold background; every other row stays transparent. Dedicated to the beacon
/// monitor so it isn't shared with any other toggle/row visual (house rule).
/// </summary>
public class BeaconRowBackgroundConverter : IValueConverter
{
    public static readonly BeaconRowBackgroundConverter Instance = new();

    private static readonly IBrush Current = new SolidColorBrush(Color.FromRgb(0x3a, 0x33, 0x12));
    private static readonly IBrush Idle = Brushes.Transparent;

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is bool b && b ? Current : Idle;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
