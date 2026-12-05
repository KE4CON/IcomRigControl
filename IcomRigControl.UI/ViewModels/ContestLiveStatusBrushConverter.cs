using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// Colors the QSO Logger's live contest status line from two booleans
/// [IsDupe, IsNewMultiplier]: red for a duplicate, gold for a new multiplier,
/// green otherwise (a plain new station). Dedicated to this status line — not
/// shared with any other converter, per the project's converter rules.
/// </summary>
public sealed class ContestLiveStatusBrushConverter : IMultiValueConverter
{
    public static readonly ContestLiveStatusBrushConverter Instance = new();

    private static readonly IBrush Dupe = new SolidColorBrush(Color.Parse("#ff5555"));
    private static readonly IBrush NewMultiplier = new SolidColorBrush(Color.Parse("#ffcc33"));
    private static readonly IBrush NewStation = new SolidColorBrush(Color.Parse("#00ff88"));

    public object Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        bool isDupe = values.Count > 0 && values[0] is true;
        bool isNewMult = values.Count > 1 && values[1] is true;
        if (isDupe) return Dupe;
        if (isNewMult) return NewMultiplier;
        return NewStation;
    }
}
