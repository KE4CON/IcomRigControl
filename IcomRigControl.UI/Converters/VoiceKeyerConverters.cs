using Avalonia.Data.Converters;
using System;
using System.Globalization;

namespace IcomRigControl.UI.ViewModels;

/// <summary>Record-button text: "Stop ●" while recording, "Record" otherwise.</summary>
public static class VoiceKeyerRecordButtonConverter
{
    public static readonly VoiceKeyerRecordButtonConverterInstance Instance = new();
}

public class VoiceKeyerRecordButtonConverterInstance : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? "Stop ●" : "Record";

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Recording-status text for a message row: recorded vs. not yet.</summary>
public static class VoiceKeyerHasRecordingConverter
{
    public static readonly VoiceKeyerHasRecordingConverterInstance Instance = new();
}

public class VoiceKeyerHasRecordingConverterInstance : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? "✓ recorded" : "(not recorded)";

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
