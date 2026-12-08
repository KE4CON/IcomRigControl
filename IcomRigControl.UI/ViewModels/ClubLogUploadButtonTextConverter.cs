using Avalonia.Data.Converters;
using System;
using System.Globalization;

namespace IcomRigControl.UI.ViewModels;

/// Dedicated on/off label for the "push logged QSOs to Club Log" toggle.
public static class ClubLogUploadButtonTextConverter
{
    public static readonly ClubLogUploadButtonTextConverterInstance Instance = new();
}

public class ClubLogUploadButtonTextConverterInstance : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool isOn = value is bool b && b;
        return isOn ? "Upload to Club Log: ON" : "Upload to Club Log: OFF";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
