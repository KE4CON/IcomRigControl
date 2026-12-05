using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// One bar in a simple bar chart. The pixel length is precomputed in the view-model
/// (against that chart's own maximum), so the view just binds Width/Height to it — no
/// chart library and no layout math in XAML.
/// </summary>
public sealed record ChartBar(string Label, int Count, double Length);

/// <summary>
/// The Logbook Analytics dashboard: totals, band/mode breakdowns, QSOs-over-time,
/// active hours (UTC), and DXCC-entity growth, computed from this app's own QSO log
/// (the backup of record) by the pure <see cref="LogAnalytics"/> engine.
/// </summary>
public partial class LogAnalyticsViewModel : ViewModelBase
{
    private readonly QsoLogger _qsoLogger;

    // The longest a horizontal bar can be, and the tallest a vertical (hour) bar.
    private const double HBarMax = 280;
    private const double VBarMax = 90;

    [ObservableProperty] private int _totalQsos;
    [ObservableProperty] private int _uniqueCallsigns;
    [ObservableProperty] private int _dxccEntities;
    [ObservableProperty] private int _statesWorked;
    [ObservableProperty] private int _gridsWorked;
    [ObservableProperty] private string _dateRange = "";
    [ObservableProperty] private string _summary = "";
    [ObservableProperty] private string _busiestHour = "";

    public ObservableCollection<ChartBar> ByBand { get; } = new();
    public ObservableCollection<ChartBar> ByMode { get; } = new();
    public ObservableCollection<ChartBar> ByYear { get; } = new();
    public ObservableCollection<ChartBar> ByHour { get; } = new();        // 24 vertical bars
    public ObservableCollection<ChartBar> EntityGrowth { get; } = new();
    public ObservableCollection<ChartBar> TopEntities { get; } = new();

    public LogAnalyticsViewModel(QsoLogger qsoLogger)
    {
        _qsoLogger = qsoLogger;
        Refresh();
    }

    [RelayCommand]
    private void Refresh()
    {
        AnalyticsReport r = LogAnalytics.Analyze(_qsoLogger.Qsos);

        TotalQsos = r.TotalQsos;
        UniqueCallsigns = r.UniqueCallsigns;
        DxccEntities = r.DxccEntities;
        StatesWorked = r.StatesWorked;
        GridsWorked = r.GridsWorked;

        DateRange = r is { FirstQso: { } f, LastQso: { } l }
            ? $"{f:yyyy-MM-dd} → {l:yyyy-MM-dd}"
            : "no contacts yet";
        Summary = r.TotalQsos == 0
            ? "No QSOs in this app's log yet. Log a contact (or import an ADIF) and come back."
            : $"{r.TotalQsos:N0} QSOs from this app's log.";

        // Busiest hour, phrased in both UTC and the operator's local time.
        if (r.TotalQsos > 0)
        {
            int peak = 0;
            for (int h = 1; h < 24; h++) if (r.ByUtcHour[h] > r.ByUtcHour[peak]) peak = h;
            int localHour = DateTime.Today.AddHours(peak).ToLocalTime().Hour;
            BusiestHour = $"Busiest hour: {peak:00}:00 UTC ({localHour:00}:00 local) — {r.ByUtcHour[peak]:N0} QSOs";
        }
        else BusiestHour = "";

        FillHorizontal(ByBand, r.ByBand);
        FillHorizontal(ByMode, r.ByMode);
        FillHorizontal(ByYear, r.ByYear.Select(y => new CategoryCount(y.Year.ToString(), y.Count)).ToList());
        FillHorizontal(TopEntities, r.TopEntities);
        FillHorizontal(EntityGrowth,
            r.EntityGrowthByYear.Select(y => new CategoryCount(y.Year.ToString(), y.Count)).ToList());
        FillVertical(ByHour, r.ByUtcHour);
    }

    private static void FillHorizontal(ObservableCollection<ChartBar> target, IReadOnlyList<CategoryCount> source)
    {
        target.Clear();
        int max = source.Count == 0 ? 0 : source.Max(c => c.Count);
        foreach (CategoryCount c in source)
            target.Add(new ChartBar(c.Label, c.Count, BarLength(c.Count, max, HBarMax)));
    }

    private static void FillVertical(ObservableCollection<ChartBar> target, IReadOnlyList<int> hourly)
    {
        target.Clear();
        int max = hourly.Count == 0 ? 0 : hourly.Max();
        for (int h = 0; h < hourly.Count; h++)
            target.Add(new ChartBar($"{h:00}", hourly[h], BarLength(hourly[h], max, VBarMax)));
    }

    // Proportional length; a non-zero count always shows at least a sliver so it's visible.
    private static double BarLength(int count, int max, double maxPixels)
    {
        if (max <= 0 || count <= 0) return count <= 0 ? 0 : 2;
        return Math.Max(2.0, maxPixels * count / max);
    }
}
