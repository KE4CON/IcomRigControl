using Avalonia.Data.Converters;
using Avalonia.Media;
using System;
using System.Globalization;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// Green brush when the bound bool is true (ready / connected = good), red otherwise.
/// Dedicated to the Winlink window's readiness and session indicators; returns an IBrush
/// so it binds directly to Foreground/Fill.
/// </summary>
public static class WinlinkGoodBadBrushConverter
{
    public static readonly WinlinkGoodBadBrushConverterInstance Instance = new();
}

public class WinlinkGoodBadBrushConverterInstance : IValueConverter
{
    private static readonly IBrush Good = new SolidColorBrush(Color.Parse("#00ff88"));
    private static readonly IBrush Bad = new SolidColorBrush(Color.Parse("#ff6b6b"));

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is bool b && b ? Good : Bad;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
