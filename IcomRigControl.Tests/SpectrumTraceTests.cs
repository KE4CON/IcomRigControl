using IcomRigControl.CivEngine;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Peak-hold: a sweep raises the peak immediately; quiet sweeps let it sag slowly by the
/// decay rate but never below the live level, never below zero; reset clears it; a changed
/// bin count resizes it. Pure/stateful, no UI.
/// </summary>
public class SpectrumTraceTests
{
    [Fact]
    public void FirstSweep_SetsThePeakToTheSweep()
    {
        var t = new SpectrumTrace();
        t.Push(new[] { 100, 50, 0 });
        Assert.Equal(new[] { 100, 50, 0 }, t.Peak);
    }

    [Fact]
    public void QuietSweeps_DecayTheHeldPeakSlowly_NotInstantly()
    {
        var t = new SpectrumTrace { DecayPerSweep = 2 };
        t.Push(new[] { 100, 50 });
        t.Push(new[] { 10, 10 });   // below the held peak → decays by 2, not down to 10
        Assert.Equal(new[] { 98, 48 }, t.Peak);
    }

    [Fact]
    public void ALiveLevelAboveTheDecayedPeak_RaisesItImmediately()
    {
        var t = new SpectrumTrace { DecayPerSweep = 5 };
        t.Push(new[] { 40 });
        t.Push(new[] { 200 });   // new maximum wins at once
        Assert.Equal(200, t.Peak[0]);
    }

    [Fact]
    public void Peak_NeverGoesBelowZero()
    {
        var t = new SpectrumTrace { DecayPerSweep = 50 };
        t.Push(new[] { 30 });
        for (int i = 0; i < 10; i++) t.Push(new[] { 0 });
        Assert.Equal(0, t.Peak[0]);
    }

    [Fact]
    public void Reset_ClearsThePeak()
    {
        var t = new SpectrumTrace();
        t.Push(new[] { 100, 100 });
        t.Reset();
        Assert.All(t.Peak, v => Assert.Equal(0, v));
    }

    [Fact]
    public void ChangedBinCount_ResizesAndResets()
    {
        var t = new SpectrumTrace();
        t.Push(new[] { 100, 100, 100 });
        t.Push(new[] { 10, 20 });            // different length → fresh buffer
        Assert.Equal(2, t.Peak.Count);
        Assert.Equal(new[] { 10, 20 }, t.Peak);
    }

    [Fact]
    public void EmptySweep_IsIgnored()
    {
        var t = new SpectrumTrace();
        t.Push(new[] { 100 });
        t.Push(System.Array.Empty<int>());
        Assert.Equal(new[] { 100 }, t.Peak);
    }

    [Fact]
    public void ZeroDecay_HoldsTheMaxForever()
    {
        var t = new SpectrumTrace { DecayPerSweep = 0 };
        t.Push(new[] { 150 });
        for (int i = 0; i < 20; i++) t.Push(new[] { 0 });
        Assert.Equal(150, t.Peak[0]);
    }
}
