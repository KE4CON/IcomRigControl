using Avalonia.Data.Converters;
using System;
using System.Globalization;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>Renders a go-kit channel as its one-line description for the channel list.</summary>
public static class GoKitChannelDescribeConverter
{
    public static readonly GoKitChannelDescribeConverterInstance Instance = new();
}

public class GoKitChannelDescribeConverterInstance : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is GoKitChannel c ? GoKit.DescribeChannel(c) : "";

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
