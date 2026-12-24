using Avalonia.Data.Converters;
using Avalonia.Media;
using System;
using System.Globalization;
using System.Linq;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>The plain-language priority label for a check-in's priority (e.g. "EMERGENCY").</summary>
public static class NetPriorityLabelConverter
{
    public static readonly NetPriorityLabelConverterInstance Instance = new();
}

public class NetPriorityLabelConverterInstance : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is CheckInPriority p ? NetLog.PriorityLabel(p) : "";

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>A color for the priority badge: red Emergency, amber Priority, blue Welfare, gray Routine.</summary>
public static class NetPriorityBrushConverter
{
    public static readonly NetPriorityBrushConverterInstance Instance = new();
}

public class NetPriorityBrushConverterInstance : IValueConverter
{
    private static readonly IBrush Emergency = new SolidColorBrush(Color.Parse("#7a1a1a"));
    private static readonly IBrush Priority = new SolidColorBrush(Color.Parse("#6a4a10"));
    private static readonly IBrush Welfare = new SolidColorBrush(Color.Parse("#1a3a5a"));
    private static readonly IBrush Routine = new SolidColorBrush(Color.Parse("#2a2a2a"));

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is CheckInPriority p
            ? p switch
            {
                CheckInPriority.Emergency => Emergency,
                CheckInPriority.Priority => Priority,
                CheckInPriority.Welfare => Welfare,
                _ => Routine,
            }
            : Routine;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>The "called" button's label — "Mark called" when waiting, "✓ Called" once acknowledged.</summary>
public static class NetAckTextConverter
{
    public static readonly NetAckTextConverterInstance Instance = new();
}

public class NetAckTextConverterInstance : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? "✓ Called" : "Mark called";

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>A one-line secondary description of a check-in: time, name/location, traffic, comment.</summary>
public static class NetCheckInSummaryConverter
{
    public static readonly NetCheckInSummaryConverterInstance Instance = new();
}

public class NetCheckInSummaryConverterInstance : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not NetCheckIn c) return "";
        var parts = new System.Collections.Generic.List<string>
        {
            c.TimeUtc.ToString("HHmm", CultureInfo.InvariantCulture) + "Z",
        };
        var who = new System.Collections.Generic.List<string>();
        if (!string.IsNullOrWhiteSpace(c.Name)) who.Add(c.Name.Trim());
        if (!string.IsNullOrWhiteSpace(c.Location)) who.Add(c.Location.Trim());
        if (!string.IsNullOrWhiteSpace(c.County)) who.Add(c.County.Trim());
        if (!string.IsNullOrWhiteSpace(c.State)) who.Add(c.State.Trim());
        if (who.Count > 0) parts.Add(string.Join(", ", who));
        if (c.HasTraffic) parts.Add("TRAFFIC");
        if (!string.IsNullOrWhiteSpace(c.Comment)) parts.Add(c.Comment.Trim());
        return string.Join("  ·  ", parts);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// The plain-language label for any of the Net Control choices — status, role, sort order or
/// priority — used by the pickers and menus ("Short time", "Net control", "Calling order", …).
/// A role of None reads "No role" here, so the menu has a way back.
/// </summary>
public static class NetChoiceLabelConverter
{
    public static readonly NetChoiceLabelConverterInstance Instance = new();
}

public class NetChoiceLabelConverterInstance : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        CheckInStatus s => NetLog.StatusLabel(s),
        NetRole.None => "No role",
        NetRole r => NetLog.RoleLabel(r),
        NetSortOrder o => NetLog.SortLabel(o),
        CheckInPriority p => NetLog.PriorityLabel(p),
        _ => "",
    };

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// The second line of a station in the address book: where it is and how often it has been
/// on your nets, e.g. "Maryville, Blount County, TN · 12 nets, last 2026-12-23".
/// </summary>
public static class StationLineConverter
{
    public static readonly StationLineConverterInstance Instance = new();
}

public class StationLineConverterInstance : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not NetRegular r) return "";
        var place = string.Join(", ", new[]
        {
            r.Location,
            string.IsNullOrWhiteSpace(r.County) ? "" : r.County.Trim() + " County",
            r.State,
        }.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v.Trim()));
        string seen = StationBookViewModel.Describe(r with { Edited = false, OnMemberList = false });
        if (seen.Length == 0) seen = "not on a net yet";
        return place.Length == 0 ? seen : $"{place} · {seen}";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
