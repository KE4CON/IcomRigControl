using Avalonia.Data.Converters;
using System;
using System.Globalization;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>Renders an AlertRule as its one-line description for the list UI.</summary>
public static class AlertRuleDescribeConverter
{
    public static readonly AlertRuleDescribeConverterInstance Instance = new();
}

public class AlertRuleDescribeConverterInstance : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is AlertRule r ? AlertRules.Describe(r) : "";

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Friendly label for an AlertMetric in a ComboBox ("SWR", "Supply voltage", …).</summary>
public static class AlertMetricLabelConverter
{
    public static readonly AlertMetricLabelConverterInstance Instance = new();
}

public class AlertMetricLabelConverterInstance : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is AlertMetric m ? AlertRules.MetricLabel(m) : "";

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Friendly label for an AlertOp in a ComboBox ("at or above ≥", "at or below ≤").</summary>
public static class AlertOpLabelConverter
{
    public static readonly AlertOpLabelConverterInstance Instance = new();
}

public class AlertOpLabelConverterInstance : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is AlertOp op
            ? (op == AlertOp.AtOrAbove ? "at or above  ≥" : "at or below  ≤")
            : "";

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>Enabled → "Disable" / disabled → "Enable" for the per-row toggle button.</summary>
public static class AlertRuleToggleTextConverter
{
    public static readonly AlertRuleToggleTextConverterInstance Instance = new();
}

public class AlertRuleToggleTextConverterInstance : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is AlertRule r ? (r.Enabled ? "Disable" : "Enable") : "Enable";

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
