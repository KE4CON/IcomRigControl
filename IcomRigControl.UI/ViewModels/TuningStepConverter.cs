using Avalonia.Data.Converters;
using System;
using System.Globalization;

namespace IcomRigControl.UI.ViewModels;

/// Lights the tuning-dial step-size radio button whose ConverterParameter (in Hz)
/// matches the current TuningStepHz. OneWay only — clicking a radio button sends
/// its value through SetTuningStepCommand, so there's no ConvertBack.
public static class TuningStepConverter
{
    public static readonly TuningStepConverterInstance Instance = new();
}

public class TuningStepConverterInstance : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        long current = value switch
        {
            long l => l,
            int i => i,
            _ => 0,
        };
        if (parameter is string s && long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out long want))
            return current == want;
        return false;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
