using Avalonia.Data.Converters;
using System;
using System.Globalization;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>Renders a Radiogram as its one-line summary for the message-log list.</summary>
public static class RadiogramDescribeConverter
{
    public static readonly RadiogramDescribeConverterInstance Instance = new();
}

public class RadiogramDescribeConverterInstance : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is Radiogram r ? NtsRadiogram.Describe(r) : "";

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Renders a Radiogram's preamble line for the message-log list (monospace sub-line).</summary>
public static class RadiogramPreambleConverter
{
    public static readonly RadiogramPreambleConverterInstance Instance = new();
}

public class RadiogramPreambleConverterInstance : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is Radiogram r ? NtsRadiogram.Preamble(r) : "";

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
