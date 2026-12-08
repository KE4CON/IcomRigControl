using Avalonia.Data.Converters;
using System;
using System.Globalization;

namespace IcomRigControl.UI.ViewModels;

/// Dedicated on/off label for the "push logged QSOs to Cloudlog/Wavelog" toggle.
public static class CloudlogUploadButtonTextConverter
{
    public static readonly CloudlogUploadButtonTextConverterInstance Instance = new();
}

public class CloudlogUploadButtonTextConverterInstance : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool isOn = value is bool b && b;
        return isOn ? "Upload to Cloudlog/Wavelog: ON" : "Upload to Cloudlog/Wavelog: OFF";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
