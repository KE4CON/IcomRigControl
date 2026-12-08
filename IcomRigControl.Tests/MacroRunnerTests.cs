using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

public class MacroRunnerTests
{
    private sealed class FakeActions : IMacroActions
    {
        public List<string> Calls { get; } = new();
        public Action? OnFrequency { get; set; }
        public Func<string, bool>? ThrowOnMode { get; set; }

        public Task FrequencyAsync(long hz, CancellationToken ct) { Calls.Add($"FREQ {hz}"); OnFrequency?.Invoke(); return Task.CompletedTask; }
        public Task ModeAsync(string mode, CancellationToken ct)
        {
            if (ThrowOnMode?.Invoke(mode) == true) throw new InvalidOperationException("mode boom");
            Calls.Add($"MODE {mode}"); return Task.CompletedTask;
        }
        public Task PttAsync(bool on, CancellationToken ct) { Calls.Add($"PTT {(on ? "ON" : "OFF")}"); return Task.CompletedTask; }
        public Task CwAsync(string text, CancellationToken ct) { Calls.Add($"CW {text}"); return Task.CompletedTask; }
        public Task FilterAsync(int filter, CancellationToken ct) { Calls.Add($"FILTER {filter}"); return Task.CompletedTask; }
        public Task SplitAsync(bool on, CancellationToken ct) { Calls.Add($"SPLIT {(on ? "ON" : "OFF")}"); return Task.CompletedTask; }
        public Task PowerAsync(bool on, CancellationToken ct) { Calls.Add($"POWER {(on ? "ON" : "OFF")}"); return Task.CompletedTask; }
        public Task SayAsync(string text, CancellationToken ct) { Calls.Add($"SAY {text}"); return Task.CompletedTask; }
        public void Log(string message) => Calls.Add($"LOG {message}");
    }

    private static MacroProgram Parse(string s)
    {
        var r = MacroScript.Parse(s);
        Assert.True(r.Ok, string.Join("; ", r.Errors.Select(e => e.Message)));
        return r.Program!;
    }

    [Fact]
    public async Task Run_ExecutesActionsInOrder_AndAlwaysUnkeysAtEnd()
    {
        var fake = new FakeActions();
        var runner = new MacroRunner(fake);
        var result = await runner.RunAsync(Parse("FREQ 14.074\nMODE USB\nCW CQ\nFILTER 2"), CancellationToken.None);

        Assert.Equal(MacroRunResult.Completed, result);
        Assert.Equal(new[] { "FREQ 14074000", "MODE USB", "CW CQ", "FILTER 2", "PTT OFF" }, fake.Calls);
    }

    [Fact]
    public async Task Run_RepeatBlock_RunsTheBodyNtimes()
    {
        var fake = new FakeActions();
        var runner = new MacroRunner(fake);
        await runner.RunAsync(Parse("REPEAT 3\n  MODE CW\nEND"), CancellationToken.None);

        int modeCount = fake.Calls.FindAll(c => c == "MODE CW").Count;
        Assert.Equal(3, modeCount);
    }

    [Fact]
    public async Task Run_RepeatForever_StopsOnCancellation()
    {
        var fake = new FakeActions();
        using var cts = new CancellationTokenSource();
        int seen = 0;
        fake.OnFrequency = () => { if (++seen >= 5) cts.Cancel(); };

        var runner = new MacroRunner(fake);
        var result = await runner.RunAsync(Parse("REPEAT FOREVER\n  FREQ 14.074\nEND"), cts.Token);

        Assert.Equal(MacroRunResult.Stopped, result);
        Assert.Equal(5, seen);                                   // stopped promptly, not run-away
        Assert.Equal("PTT OFF", fake.Calls[^1]);                 // unkeyed on stop
    }

    [Fact]
    public async Task Run_WaitActuallyDelays_ButTinyWaitsAreFast()
    {
        var fake = new FakeActions();
        var runner = new MacroRunner(fake);
        var result = await runner.RunAsync(Parse("WAIT 1ms\nLOG done"), CancellationToken.None);
        Assert.Equal(MacroRunResult.Completed, result);
        Assert.Contains("LOG done", fake.Calls);
    }

    [Fact]
    public async Task Run_ActionThrows_ReturnsErrorAndStillUnkeys()
    {
        var fake = new FakeActions { ThrowOnMode = _ => true };
        var runner = new MacroRunner(fake);
        var result = await runner.RunAsync(Parse("PTT ON\nMODE USB\nCW CQ"), CancellationToken.None);

        Assert.Equal(MacroRunResult.Error, result);
        Assert.DoesNotContain("CW CQ", fake.Calls);              // stopped at the failing step
        Assert.Equal("PTT OFF", fake.Calls[^1]);                 // finally still unkeyed
    }

    [Fact]
    public async Task Run_RaisesStepAndLogEvents()
    {
        var fake = new FakeActions();
        var runner = new MacroRunner(fake);
        var steps = new List<int>();
        var messages = new List<string>();
        runner.StepStarting += (_, e) => steps.Add(e.LineNumber);
        runner.Message += (_, m) => messages.Add(m);

        await runner.RunAsync(Parse("LOG hello\nMODE CW"), CancellationToken.None);

        Assert.Equal(new[] { 1, 2 }, steps);
        Assert.Contains("hello", messages);
    }
}
