using Avalonia.Data.Converters;
using System;
using System.Globalization;

namespace IcomRigControl.UI.ViewModels;

/// Dedicated on/off label for the "push logged QSOs to the QRZ.com logbook" toggle.
public static class QrzUploadButtonTextConverter
{
    public static readonly QrzUploadButtonTextConverterInstance Instance = new();
}

public class QrzUploadButtonTextConverterInstance : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool isOn = value is bool b && b;
        return isOn ? "Upload to QRZ logbook: ON" : "Upload to QRZ logbook: OFF";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
