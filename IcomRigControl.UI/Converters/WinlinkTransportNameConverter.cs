using Avalonia.Data.Converters;
using System;
using System.Globalization;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>Renders a <see cref="WinlinkTransport"/> as its friendly name for the transport picker.</summary>
public static class WinlinkTransportNameConverter
{
    public static readonly WinlinkTransportNameConverterInstance Instance = new();
}

public class WinlinkTransportNameConverterInstance : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is WinlinkTransport t ? WinlinkTransports.DisplayName(t) : "";

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
