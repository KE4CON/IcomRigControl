using Avalonia.Data.Converters;
using System;
using System.Globalization;

namespace IcomRigControl.UI.ViewModels;

/// Dedicated label for the "Radio Controls" drawer toggle (its own converter,
/// per CLAUDE.md's ToggleButton rule). The collapsed label spells out that the
/// bar is clickable and which way it opens, so it's obvious the drawer expands —
/// a disclosure chevron (▸ closed / ▾ open) reinforces it.
public static class DrawerToggleTextConverter
{
    public static readonly DrawerToggleTextConverterInstance Instance = new();
}

public class DrawerToggleTextConverterInstance : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool expanded = value is bool b && b;
        return expanded
            ? "▾  Hide Radio Controls  ·  modes · bands · levels · functions"
            : "▸  Show Radio Controls  ·  modes · bands · levels · functions   —   click to expand";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
