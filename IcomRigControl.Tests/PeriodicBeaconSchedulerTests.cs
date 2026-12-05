using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

[Collection("SerialIo")]
public class PeriodicBeaconSchedulerTests
{
    [Fact]
    public void Start_SetsIsRunningTrue()
    {
        int callCount = 0;
        var scheduler = new PeriodicBeaconScheduler(() =>
        {
            callCount++;
            return Task.CompletedTask;
        });

        scheduler.Start(TimeSpan.FromMilliseconds(50));

        Assert.True(scheduler.IsRunning);
        scheduler.Stop();
    }

    [Fact]
    public void Stop_SetsIsRunningFalse()
    {
        var scheduler = new PeriodicBeaconScheduler(() => Task.CompletedTask);

        scheduler.Start(TimeSpan.FromMilliseconds(50));
        scheduler.Stop();

        Assert.False(scheduler.IsRunning);
    }

    [Fact]
    public async Task Start_CallsBeaconActionRepeatedlyAtInterval()
    {
        int callCount = 0;
        var scheduler = new PeriodicBeaconScheduler(() =>
        {
            Interlocked.Increment(ref callCount);
            return Task.CompletedTask;
        });

        scheduler.Start(TimeSpan.FromMilliseconds(50));
        // Poll with a generous timeout rather than a single fixed delay: a 50 ms
        // timer can be starved under full-suite/CI load, so wait for the firings
        // to accumulate (up to 5 s) instead of assuming a fixed window produced them.
        bool reached = await WaitForAsync(() => Volatile.Read(ref callCount) >= 2, TimeSpan.FromSeconds(5));
        scheduler.Stop();

        Assert.True(reached, $"Expected at least 2 calls within the timeout, got {callCount}");
    }

    private static async Task<bool> WaitForAsync(Func<bool> condition, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            if (condition()) return true;
            await Task.Delay(20);
        }
        return condition();
    }

    [Fact]
    public void Start_ZeroOrNegativeInterval_DoesNotStart()
    {
        var scheduler = new PeriodicBeaconScheduler(() => Task.CompletedTask);

        scheduler.Start(TimeSpan.Zero);

        Assert.False(scheduler.IsRunning);
    }

    [Fact]
    public async Task Stop_StopsFurtherFirings()
    {
        int callCount = 0;
        var scheduler = new PeriodicBeaconScheduler(() =>
        {
            callCount++;
            return Task.CompletedTask;
        });

        scheduler.Start(TimeSpan.FromMilliseconds(50));
        await Task.Delay(120);
        scheduler.Stop();

        int countAtStop = callCount;
        await Task.Delay(150); // give it time to fire again if it wrongly kept running

        Assert.Equal(countAtStop, callCount);
    }

    [Fact]
    public async Task Start_IfBeaconActionThrows_SchedulerKeepsRunning()
    {
        // A single failed beacon attempt (e.g. a transient audio device
        // error) should not silently kill future scheduled attempts —
        // matches this project's never-crash-the-loop pattern used
        // throughout (EmmcomBridge, RadioInfoUdpBroadcaster, etc.).
        int callCount = 0;
        var scheduler = new PeriodicBeaconScheduler(() =>
        {
            int n = Interlocked.Increment(ref callCount);
            if (n == 1) throw new InvalidOperationException("Simulated failure.");
            return Task.CompletedTask;
        });

        scheduler.Start(TimeSpan.FromMilliseconds(50));
        bool reached = await WaitForAsync(() => Volatile.Read(ref callCount) >= 2, TimeSpan.FromSeconds(5));
        scheduler.Stop();

        Assert.True(reached, $"Expected the scheduler to keep running after a failure, got {callCount} calls");
    }
}