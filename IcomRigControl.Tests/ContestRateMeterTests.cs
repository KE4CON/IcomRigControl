using System;
using System.Collections.Generic;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class ContestRateMeterTests
{
    private static QsoRecord At(DateTime utc) =>
        new("W1AW", 14.074, "20M", "USB", utc, "59", "59");

    [Fact]
    public void EmptyLog_IsAllZeros()
    {
        var r = ContestRateMeter.Compute(new List<QsoRecord>(), DateTime.UtcNow);

        Assert.Equal(0, r.TotalQsos);
        Assert.Equal(0, r.Last10MinQsos);
        Assert.Equal(0.0, r.Last10MinRatePerHour);
        Assert.Equal(0, r.Last60MinQsos);
        Assert.Equal(0.0, r.OverallRatePerHour);
        Assert.Equal(0, r.BestHourQsos);
        Assert.Null(r.FirstQsoUtc);
        Assert.Null(r.LastQsoUtc);
    }

    [Fact]
    public void WindowsAndRates_AreComputedFromTimestamps()
    {
        var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var qsos = new List<QsoRecord>
        {
            At(now.AddMinutes(-2)),   // in last 10 + last 60
            At(now.AddMinutes(-5)),   // in last 10 + last 60
            At(now.AddMinutes(-8)),   // in last 10 + last 60
            At(now.AddMinutes(-30)),  // in last 60
            At(now.AddMinutes(-55)),  // in last 60
            At(now.AddMinutes(-90)),  // older
            At(now.AddMinutes(-120)), // first QSO, 2 hours ago
        };

        var r = ContestRateMeter.Compute(qsos, now);

        Assert.Equal(7, r.TotalQsos);
        Assert.Equal(3, r.Last10MinQsos);
        Assert.Equal(18.0, r.Last10MinRatePerHour);   // 3 × 6
        Assert.Equal(5, r.Last60MinQsos);
        Assert.Equal(3.5, r.OverallRatePerHour, 3);   // 7 QSOs over 2 hours
        // Best 60-min sliding window is the one starting at -55 min: it holds the
        // -55, -30, -8, -5, -2 QSOs = 5.
        Assert.Equal(5, r.BestHourQsos);
        Assert.Equal(now.AddMinutes(-120), r.FirstQsoUtc);
        Assert.Equal(now.AddMinutes(-2), r.LastQsoUtc);
    }

    [Fact]
    public void SingleQso_ReportsCountAsRate_NoDivideByTinyElapsed()
    {
        var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var r = ContestRateMeter.Compute(new List<QsoRecord> { At(now) }, now);

        Assert.Equal(1, r.TotalQsos);
        Assert.Equal(1, r.Last10MinQsos);
        Assert.Equal(1, r.Last60MinQsos);
        Assert.Equal(1, r.BestHourQsos);
        // Elapsed is ~0, so overall falls back to the raw count rather than exploding.
        Assert.Equal(1.0, r.OverallRatePerHour);
    }

    [Fact]
    public void FutureTimestamps_AreIgnoredForTrailingWindows_ButCountInTotal()
    {
        var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var qsos = new List<QsoRecord>
        {
            At(now.AddMinutes(-3)),
            At(now.AddMinutes(5)), // clock-skewed into the future
        };

        var r = ContestRateMeter.Compute(qsos, now);

        Assert.Equal(2, r.TotalQsos);
        Assert.Equal(1, r.Last10MinQsos); // the future one is excluded
        Assert.Equal(1, r.Last60MinQsos);
    }

    [Fact]
    public void UnsortedInput_ProducesSameResult()
    {
        var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var inOrder = new List<QsoRecord> { At(now.AddMinutes(-30)), At(now.AddMinutes(-20)), At(now.AddMinutes(-10)) };
        var shuffled = new List<QsoRecord> { At(now.AddMinutes(-10)), At(now.AddMinutes(-30)), At(now.AddMinutes(-20)) };

        var a = ContestRateMeter.Compute(inOrder, now);
        var b = ContestRateMeter.Compute(shuffled, now);

        Assert.Equal(a.FirstQsoUtc, b.FirstQsoUtc);
        Assert.Equal(a.LastQsoUtc, b.LastQsoUtc);
        Assert.Equal(a.BestHourQsos, b.BestHourQsos);
        Assert.Equal(a.Last60MinQsos, b.Last60MinQsos);
    }
}
