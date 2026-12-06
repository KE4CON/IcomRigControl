using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// Highlights an FT8 Traffic row that is a CQ (IsCq) with a soft gold background so
/// stations looking for a contact stand out; every other row stays the base dark row
/// color. Dedicated to the FT8 Traffic monitor so it isn't shared with any other
/// toggle/row visual (house rule).
/// </summary>
public class Ft8CqRowBrushConverter : IValueConverter
{
    public static readonly Ft8CqRowBrushConverter Instance = new();

    private static readonly IBrush Cq = new SolidColorBrush(Color.FromRgb(0x3a, 0x33, 0x12));
    private static readonly IBrush Plain = new SolidColorBrush(Color.FromRgb(0x0d, 0x0d, 0x0d));

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is bool b && b ? Cq : Plain;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
