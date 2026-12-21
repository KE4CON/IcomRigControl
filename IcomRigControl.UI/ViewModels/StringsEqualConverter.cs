using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// MultiBinding converter: true when the first two values are equal strings (case-insensitive, both
/// non-empty). The Console layout uses it to light up the band and mode button the radio is on: each
/// button's own label against the panel's current band or mode (a per-row lookup, so a MultiBinding).
/// </summary>
public sealed class StringsEqualConverter : IMultiValueConverter
{
    public static readonly StringsEqualConverter Instance = new();

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Count < 2) return false;
        string? a = values[0]?.ToString(), b = values[1]?.ToString();
        return !string.IsNullOrEmpty(a) && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
