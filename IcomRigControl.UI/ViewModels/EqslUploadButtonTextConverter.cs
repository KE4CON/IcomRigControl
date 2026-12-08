using Avalonia.Data.Converters;
using System;
using System.Globalization;

namespace IcomRigControl.UI.ViewModels;

/// Dedicated on/off label for the "push logged QSOs to eQSL.cc" toggle.
public static class EqslUploadButtonTextConverter
{
    public static readonly EqslUploadButtonTextConverterInstance Instance = new();
}

public class EqslUploadButtonTextConverterInstance : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool isOn = value is bool b && b;
        return isOn ? "Upload to eQSL.cc: ON" : "Upload to eQSL.cc: OFF";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
