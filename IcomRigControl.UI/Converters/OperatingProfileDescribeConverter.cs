using Avalonia.Data.Converters;
using System;
using System.Globalization;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>Renders an OperatingProfile as its one-line description for the list UI.</summary>
public static class OperatingProfileDescribeConverter
{
    public static readonly OperatingProfileDescribeConverterInstance Instance = new();
}

public class OperatingProfileDescribeConverterInstance : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is OperatingProfile p ? OperatingProfiles.Describe(p) : "";

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
