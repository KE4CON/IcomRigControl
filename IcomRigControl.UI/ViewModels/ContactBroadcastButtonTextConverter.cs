using Avalonia.Data.Converters;
using System;
using System.Globalization;

namespace IcomRigControl.UI.ViewModels;

/// Dedicated on/off label for the "broadcast my logged QSOs to other loggers" toggle.
public static class ContactBroadcastButtonTextConverter
{
    public static readonly ContactBroadcastButtonTextConverterInstance Instance = new();
}

public class ContactBroadcastButtonTextConverterInstance : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool isOn = value is bool b && b;
        return isOn ? "Broadcast QSOs: ON" : "Broadcast QSOs: OFF";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
