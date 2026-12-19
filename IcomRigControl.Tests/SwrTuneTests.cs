using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// A fake IC-7300 that ANSWERS the requests the Tune window sends (meters, the
/// RF power level, mode read 26 00 / 04) and remembers what was set (frequency,
/// mode, power, PTT), so the tune carrier and sweep can be tested end to end
/// against the real Transceiver. Replies are delivered inline from WriteAsync,
/// i.e. only after the request has been seen (QA.md).
/// </summary>
public sealed class FakeTuneRadio : ICivTransport
{
    private readonly object _lock = new();
    public bool IsOpen { get; private set; }
    public event EventHandler<byte[]>? DataReceived;

    public List<byte[]> Written { get; } = new();
    public long FrequencyHz { get; private set; } = 14_200_000;
    public byte ModeCode { get; private set; } = 0x01;       // USB
    public bool DataMode { get; private set; } = true;       // USB-D, like FT8
    public byte Filter { get; private set; } = 0x02;
    public int PowerRaw { get; private set; } = 255;         // 100 %
    public bool Ptt { get; private set; }

    public bool Answer26 { get; set; } = true;
    public bool AnswerModeAndLevel { get; set; } = true;
    public bool AnswerMeters { get; set; } = true;
    /// Raw 15 11 power reading while keyed (default: tracks the power setting).
    public Func<int, int>? PoRawWhileKeyed { get; set; }
    /// Raw 15 12 SWR reading as a function of frequency (default raw 0 = 1.0:1).
    public Func<long, int> SwrRawAt { get; set; } = _ => 0;

    public Task OpenAsync(CancellationToken ct = default) { IsOpen = true; return Task.CompletedTask; }
    public Task CloseAsync() { IsOpen = false; return Task.CompletedTask; }
    public ValueTask DisposeAsync() { IsOpen = false; return ValueTask.CompletedTask; }

    public List<byte[]> Snapshot() { lock (_lock) return Written.ToList(); }

    public Task WriteAsync(byte[] f, CancellationToken ct = default)
    {
        lock (_lock) Written.Add(f);
        // FE FE <to> <from> <cmd> ... FD
        byte cmd = f[4];
        int payload = f.Length - 6; // bytes between cmd and FD
        byte? sub = payload > 0 ? f[5] : null;
        switch (cmd)
        {
            case CivCommands.SetFrequency:
                FrequencyHz = BcdCodec.DecodeFrequency(f.AsSpan(5, 5));
                break;
            case CivCommands.SetMode:
                ModeCode = f[5]; DataMode = false; Filter = payload > 1 ? f[6] : (byte)1;
                break;
            case CivCommands.UnselVfoMode when sub == 0x00 && payload == 1:
                if (Answer26) Reply(CivCommands.UnselVfoMode, 0x00, ModeCode, DataMode ? (byte)1 : (byte)0, Filter);
                break;
            case CivCommands.UnselVfoMode when sub == 0x00 && payload == 4:
                ModeCode = f[6]; DataMode = f[7] == 1; Filter = f[8];
                break;
            case CivCommands.ReadMode:
                if (AnswerModeAndLevel) Reply(CivCommands.ReadMode, ModeCode, Filter);
                break;
            case CivCommands.SetReadLevel when sub == CivCommands.RfPower && payload == 1:
                if (AnswerModeAndLevel) Reply(CivCommands.SetReadLevel, new[] { CivCommands.RfPower }.Concat(BcdCodec.EncodeLevel(PowerRaw)).ToArray());
                break;
            case CivCommands.SetReadLevel when sub == CivCommands.RfPower && payload == 3:
                PowerRaw = BcdCodec.DecodeLevel(f.AsSpan(6, 2));
                break;
            case CivCommands.PttTunerStatus when sub == 0x00 && payload == 2:
                Ptt = f[6] == 0x01;
                break;
            case CivCommands.ReadMeter when AnswerMeters:
                int raw = sub switch
                {
                    CivCommands.MeterPower => Ptt ? (PoRawWhileKeyed?.Invoke(PowerRaw) ?? PowerRawToPoRaw(PowerRaw)) : 0,
                    CivCommands.MeterSwr => Ptt ? SwrRawAt(FrequencyHz) : 0,
                    _ => 0,
                };
                Reply(CivCommands.ReadMeter, new[] { sub!.Value }.Concat(BcdCodec.EncodeLevel(raw)).ToArray());
                break;
        }
        return Task.CompletedTask;
    }

    /// The Po meter reading for a power setting (50 % at raw 143, 100 % at 213).
    private static int PowerRawToPoRaw(int setting)
    {
        double pct = setting / 255.0 * 100.0;
        return (int)Math.Round(pct <= 50 ? pct / 50 * 143 : 143 + (pct - 50) / 50 * 70);
    }

    /// Send FE FE E0 94 cmd body... FD.
    private void Reply(byte cmd, params byte[] body)
    {
        var frame = new List<byte> { 0xFE, 0xFE, CivCommands.AddrController, CivCommands.Addr7300, cmd };
        frame.AddRange(body);
        frame.Add(0xFD);
        DataReceived?.Invoke(this, frame.ToArray());
    }
}

[Collection("SerialIo")]
public class SwrTransceiverTests
{
    private static async Task<(Transceiver, FakeTuneRadio)> Connect()
    {
        var radio = new FakeTuneRadio();
        var tx = new Transceiver(radio, RadioModel.IC7300);
        await tx.ConnectAsync();
        return (tx, radio);
    }

    private static async Task Until(Func<bool> cond, int ms = 5000)
    {
        var end = DateTime.UtcNow.AddMilliseconds(ms);
        while (!cond() && DateTime.UtcNow < end) await Task.Delay(10);
        Assert.True(cond());
    }

    [Fact]
    public async Task MeterSnapshot_CarriesThisCyclesSwr_NotThePreviousOnes()
    {
        // Regression (2026-12-19): the snapshot used to be built before any reply
        // arrived, so the very first one always showed the default 1.0.
        var (tx, radio) = await Connect();
        await tx.SetPttAsync(true);
        radio.SwrRawAt = _ => 80; // 2.0:1
        var first = new TaskCompletionSource<MeterSnapshot>();
        tx.MeterUpdated += (_, m) => first.TrySetResult(m);
        tx.StartPolling(TimeSpan.FromMilliseconds(200));
        var snap = await first.Task.WaitAsync(TimeSpan.FromSeconds(5));
        tx.StopPolling();
        Assert.Equal(2.0, snap.SwrRatio, 3);
    }

    [Fact]
    public async Task TunePolling_ReadsOnlyPowerAndSwr_ThenPutsTheNormalPollBack()
    {
        var (tx, radio) = await Connect();
        tx.StartPolling(TimeSpan.FromMilliseconds(500));
        var tune = tx.BeginTunePolling(TimeSpan.FromMilliseconds(20));
        Assert.Equal(MeterPollSet.Tune, tx.PollSet);
        await Task.Delay(150);
        int mark = radio.Snapshot().Count;
        await Task.Delay(150);
        var during = radio.Snapshot().Skip(mark).Where(f => f[4] == CivCommands.ReadMeter).Select(f => f[5]).ToList();
        Assert.NotEmpty(during);
        Assert.All(during, s => Assert.True(s == CivCommands.MeterPower || s == CivCommands.MeterSwr));

        tune.Dispose();
        Assert.Equal(MeterPollSet.All, tx.PollSet);
        Assert.Equal(TimeSpan.FromMilliseconds(500), tx.PollInterval);
        Assert.True(tx.IsPolling);
        tx.StopPolling();
    }

    [Fact]
    public async Task TunePolling_StopsAgainIfNothingWasPollingBefore()
    {
        var (tx, _) = await Connect();
        var tune = tx.BeginTunePolling(TimeSpan.FromMilliseconds(50));
        Assert.True(tx.IsPolling);
        tune.Dispose();
        Assert.False(tx.IsPolling);
        tune.Dispose(); // idempotent
    }

    [Fact]
    public async Task TunePolling_LeavesAPollSomeoneElseRestartedAlone()
    {
        var (tx, _) = await Connect();
        var tune = tx.BeginTunePolling(TimeSpan.FromMilliseconds(50));
        tx.StartPolling(TimeSpan.FromMilliseconds(400)); // e.g. a reconnect
        tune.Dispose();
        Assert.True(tx.IsPolling);
        Assert.Equal(TimeSpan.FromMilliseconds(400), tx.PollInterval);
        tx.StopPolling();
    }

    [Fact]
    public async Task ReadSwrNow_RaisesSwrMeasured_WithFrequencyAndPower()
    {
        var (tx, radio) = await Connect();
        await tx.SetFrequencyAsync(14_100_000);
        await tx.SetPttAsync(true);
        radio.SwrRawAt = _ => 48; // 1.5:1
        SwrReading? seen = null;
        tx.SwrMeasured += (_, r) => seen = r;
        var r = await tx.ReadSwrNowAsync(1000);
        Assert.NotNull(r);
        Assert.Equal(1.5, r!.Value.Swr, 3);
        Assert.Equal(14_100_000, r.Value.FrequencyHz);
        Assert.True(r.Value.PowerPercent > 50);
        Assert.True(r.Value.Transmitting);
        Assert.Equal(r, seen);
    }

    [Fact]
    public async Task ReadSwrNow_ReturnsNull_WhenTheRadioDoesNotAnswer()
    {
        var (tx, radio) = await Connect();
        radio.AnswerMeters = false;
        Assert.Null(await tx.ReadSwrNowAsync(100));
    }

    [Fact]
    public async Task QueryModeState_Reads26_AndRestoreWritesItBack()
    {
        var (tx, radio) = await Connect();
        var state = await tx.QueryModeStateAsync(1000);
        Assert.Equal(new OperatingModeState(0x01, true, 0x02, true), state);

        await tx.SetModeAsync("RTTY");
        Assert.Equal(0x04, radio.ModeCode);
        await tx.RestoreModeStateAsync(state!.Value);
        // FE FE 94 E0 26 00 01 01 02 FD
        Assert.Equal(new byte[] { 0xFE, 0xFE, 0x94, 0xE0, 0x26, 0x00, 0x01, 0x01, 0x02, 0xFD }, radio.Snapshot()[^1]);
        Assert.Equal("USB-D", tx.Mode);
    }

    [Fact]
    public async Task QueryModeState_FallsBackToThePlainModeRead()
    {
        var (tx, radio) = await Connect();
        radio.Answer26 = false;
        var state = await tx.QueryModeStateAsync(150);
        Assert.Equal(new OperatingModeState(0x01, false, 0x01, false), state);
    }

    [Fact]
    public async Task QueryLevel_ReturnsTheRawLevel()
    {
        var (tx, _) = await Connect();
        Assert.Equal(255, await tx.QueryLevelAsync(CivCommands.RfPower, 1000));
    }
}

public class SwrGuardTuneTests
{
    [Theory]
    [InlineData(false, 4.0, true)]   // normal keying at 4:1 trips
    [InlineData(true, 4.0, false)]   // capped low-power tune carrier at 4:1 does not
    [InlineData(true, 6.0, false)]
    [InlineData(false, 1.5, false)]
    public void Guard_DoesNotTripOnHighSwr_DuringACappedTuneCarrier(bool tuneActive, double swr, bool trips) =>
        Assert.Equal(trips, SwrProtection.ShouldTrip(true, true, swr, 3.0, tuneActive));
}

public class SwrTuneSessionTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 19, 1, 0, 0, TimeSpan.Zero);
    private static SwrReading R(double sec, long hz, double swr, double po = 10) =>
        new(T0.AddSeconds(sec), hz, swr, po, true);

    [Fact]
    public void ReceiveTimeReadings_AreIgnored()
    {
        var s = new SwrTuneSession();
        Assert.False(s.Add(R(0, 14_100_000, 1.0, po: 0)));
        Assert.Null(s.Best);
        Assert.Empty(s.History);
    }

    [Fact]
    public void Best_IsTheLowestSwr_AndWhereItWas()
    {
        var s = new SwrTuneSession();
        s.Add(R(0, 7_150_000, 3.2));
        s.Add(R(1, 7_160_000, 1.2));
        s.Add(R(2, 7_170_000, 1.9));
        Assert.Equal(1.2, s.Best!.Swr);
        Assert.Equal(7_160_000, s.Best.FrequencyHz);
        Assert.Equal(1.9, s.Latest!.Swr);
    }

    [Fact]
    public void History_KeepsOnlyTheWindow()
    {
        var s = new SwrTuneSession { HistoryWindow = TimeSpan.FromSeconds(10) };
        for (int i = 0; i <= 30; i++) s.Add(R(i, 14_100_000, 2.0));
        Assert.All(s.History, p => Assert.True(p.Time >= T0.AddSeconds(20)));
        Assert.Equal(11, s.History.Count);
    }

    [Fact]
    public void FrequencyCurve_IsSorted_BinsNearbyReadings_AndKeepsTheNewest()
    {
        var s = new SwrTuneSession();
        s.Add(R(0, 14_200_000, 2.0));
        s.Add(R(1, 14_100_000, 1.5));
        s.Add(R(2, 14_200_020, 1.1)); // same 100 Hz bin as 14.200000
        var curve = s.FrequencyCurve;
        Assert.Equal(2, curve.Count);
        Assert.Equal(14_100_000, curve[0].FrequencyHz);
        Assert.Equal(1.1, curve[1].Swr);
        Assert.Equal(1.1, s.CurveMinimum!.Swr);
    }

    [Fact]
    public void Reset_ForgetsEverything_ClearCurveKeepsTheTrace()
    {
        var s = new SwrTuneSession();
        s.Add(R(0, 14_100_000, 1.5));
        s.ClearFrequencyCurve();
        Assert.Empty(s.FrequencyCurve);
        Assert.Single(s.History);
        s.Reset();
        Assert.Empty(s.History);
        Assert.Null(s.Best);
    }
}

public class SwrToneTests
{
    [Theory]
    [InlineData(1.0, 1000)]
    [InlineData(1.5, 800)]
    [InlineData(2.0, 650)]
    [InlineData(3.0, 450)]
    [InlineData(6.0, 250)]
    [InlineData(9.9, 250)]
    [InlineData(0.5, 1000)]
    public void Pitch_FollowsTheBreakpoints(double swr, double hz) => Assert.Equal(hz, SwrTone.PitchHz(swr), 6);

    [Fact]
    public void Pitch_FallsSteadilyAsSwrRises()
    {
        double last = double.MaxValue;
        for (double swr = 1.0; swr <= 6.0; swr += 0.05)
        {
            double p = SwrTone.PitchHz(swr);
            Assert.True(p <= last);
            last = p;
        }
    }

    [Fact]
    public void Beep_HasTheRightLength_AndFadesInAndOut()
    {
        var b = SwrTone.Beep(800, 100, 48000);
        Assert.Equal(4800, b.Length);
        Assert.Equal(0f, b[0], 6);
        Assert.True(Math.Abs(b[^1]) < 0.01f);
        Assert.True(b.Max() <= 0.3f + 1e-6f);
    }
}

public class SwrSweepPlannerTests
{
    [Fact]
    public void Plan_SpreadsStepsEvenly_EndpointsIncluded()
    {
        var (plan, err) = SwrSweepPlanner.Plan(RadioModel.IC7300, 7_100_000, 7_200_000, 5);
        Assert.Null(err);
        Assert.Equal(new long[] { 7_100_000, 7_125_000, 7_150_000, 7_175_000, 7_200_000 }, plan!.FrequenciesHz);
        Assert.Equal("40m", plan.Band.Label);
    }

    [Theory]
    [InlineData(7_100_000, 7_200_000, 2)]           // too few steps
    [InlineData(7_100_000, 7_200_000, 42)]          // too many steps
    [InlineData(7_200_000, 7_100_000, 5)]           // backwards
    [InlineData(6_900_000, 7_100_000, 5)]           // starts out of band
    [InlineData(7_001_000, 7_100_000, 5)]           // inside the 5 kHz edge margin
    [InlineData(7_100_000, 7_299_000, 5)]           // stop inside the edge margin
    [InlineData(7_100_000, 14_100_000, 5)]          // crosses bands
    [InlineData(5_340_000, 5_400_000, 5)]           // 60 m is channelized — never
    [InlineData(14_100_000, 14_104_000, 21)]        // steps under 500 Hz apart
    public void Plan_RefusesUnsafeSweeps(long start, long stop, int steps)
    {
        var (plan, err) = SwrSweepPlanner.Plan(RadioModel.IC7300, start, stop, steps);
        Assert.Null(plan);
        Assert.False(string.IsNullOrWhiteSpace(err));
    }

    [Fact]
    public void TwoMetres_IsOnlyForTheIc705()
    {
        Assert.Null(SwrSweepPlanner.TransmitBandFor(RadioModel.IC7300, 146_000_000));
        Assert.Equal("2m", SwrSweepPlanner.TransmitBandFor(RadioModel.IC705, 146_000_000)!.Label);
    }

    [Fact]
    public void DefaultRange_StaysInsideTheBandMargins()
    {
        var r = SwrSweepPlanner.DefaultRange(RadioModel.IC7300, 7_020_000);
        Assert.Equal((7_005_000L, 7_070_000L), r);
        Assert.Null(SwrSweepPlanner.DefaultRange(RadioModel.IC7300, 9_000_000));
    }
}

[Collection("SerialIo")]
public class TuneCarrierControllerTests
{
    private static async Task<(Transceiver, FakeTuneRadio, TuneCarrierController)> Setup(long freq = 14_200_000)
    {
        var radio = new FakeTuneRadio();
        var tx = new Transceiver(radio, RadioModel.IC7300);
        await tx.ConnectAsync();
        await tx.SetFrequencyAsync(freq);
        var c = new TuneCarrierController(tx, RadioModel.IC7300)
        {
            SettleTime = TimeSpan.FromMilliseconds(20),
            StepGap = TimeSpan.FromMilliseconds(5),
            RetuneDelay = TimeSpan.FromMilliseconds(5),
            CheckInterval = TimeSpan.FromMilliseconds(20),
            ReplyTimeoutMs = 300,
        };
        return (tx, radio, c);
    }

    private static bool IsPttOn(byte[] f) => f[4] == CivCommands.PttTunerStatus && f.Length == 8 && f[6] == 0x01;

    [Fact]
    public void PowerCap_MapsPercentToTheRawLevel_AndClamps()
    {
        Assert.Equal(26, TuneCarrierController.PowerPercentToRaw(10));
        Assert.Equal(TuneCarrierController.PowerPercentToRaw(25), TuneCarrierController.PowerPercentToRaw(100));
        Assert.Equal(3, TuneCarrierController.PowerPercentToRaw(0));
    }

    [Fact]
    public async Task Carrier_LowersPowerBeforeKeying_UnkeysAtTheLimit_AndPutsEverythingBack()
    {
        var (tx, radio, c) = await Setup();
        bool capSeenWhileKeyed = false;
        tx.PttChanged += (_, on) => { if (on) capSeenWhileKeyed = tx.TuneCarrierPowerCapPercent == 10; };

        var outcome = await c.RunCarrierAsync(10, "RTTY", TimeSpan.FromMilliseconds(250));

        Assert.Equal(TuneOutcome.TimedOut, outcome);
        Assert.True(capSeenWhileKeyed);
        var frames = radio.Snapshot();
        int keyAt = frames.FindIndex(IsPttOn);
        int powerSetAt = frames.FindIndex(f => f[4] == CivCommands.SetReadLevel && f[5] == CivCommands.RfPower && f.Length == 9);
        int modeSetAt = frames.FindIndex(f => f[4] == CivCommands.SetMode && f[5] == 0x04);
        Assert.True(powerSetAt >= 0 && modeSetAt >= 0 && keyAt > powerSetAt && keyAt > modeSetAt);

        Assert.False(radio.Ptt);
        Assert.Equal(255, radio.PowerRaw);                       // power put back
        Assert.Equal((byte)0x01, radio.ModeCode);                // USB-D put back
        Assert.True(radio.DataMode);
        Assert.Equal((byte)0x02, radio.Filter);
        Assert.Null(tx.TuneCarrierPowerCapPercent);
        Assert.Null(c.RestoreProblem);
        Assert.False(c.IsBusy);
    }

    [Fact]
    public async Task Carrier_NeverKeys_WhenReceiveOnlyIsOn()
    {
        var (tx, radio, c) = await Setup();
        tx.TransmitInhibited = true;
        Assert.Equal(TuneOutcome.Inhibited, await c.RunCarrierAsync(10, "RTTY", TimeSpan.FromSeconds(1)));
        Assert.DoesNotContain(radio.Snapshot(), IsPttOn);
        Assert.Equal(255, radio.PowerRaw);
    }

    [Fact]
    public async Task Carrier_RefusesOutOfBand_AndOn60m()
    {
        var (_, radio, c) = await Setup(freq: 9_000_000);
        Assert.Equal(TuneOutcome.OutOfBand, await c.RunCarrierAsync(10, "RTTY", TimeSpan.FromSeconds(1)));
        var (_, radio60, c60) = await Setup(freq: 5_357_000);
        Assert.Equal(TuneOutcome.OutOfBand, await c60.RunCarrierAsync(10, "RTTY", TimeSpan.FromSeconds(1)));
        Assert.DoesNotContain(radio.Snapshot(), IsPttOn);
        Assert.DoesNotContain(radio60.Snapshot(), IsPttOn);
    }

    [Fact]
    public async Task Carrier_RefusesToStart_WhenItCouldNotPutTheRadioBack()
    {
        var (_, radio, c) = await Setup();
        radio.Answer26 = false;
        radio.AnswerModeAndLevel = false;
        Assert.Equal(TuneOutcome.NoReply, await c.RunCarrierAsync(10, "RTTY", TimeSpan.FromSeconds(1)));
        Assert.DoesNotContain(radio.Snapshot(), IsPttOn);
        Assert.Equal(255, radio.PowerRaw);
    }

    [Fact]
    public async Task Carrier_Unkeys_WhenThePowerMeterShowsNoRf()
    {
        var (_, radio, c) = await Setup();
        radio.PoRawWhileKeyed = _ => 0;
        Assert.Equal(TuneOutcome.NoCarrier, await c.RunCarrierAsync(10, "RTTY", TimeSpan.FromSeconds(5)));
        Assert.False(radio.Ptt);
    }

    [Fact]
    public async Task Carrier_Unkeys_WhenPowerRisesAboveTheCap()
    {
        var (_, radio, c) = await Setup();
        radio.PoRawWhileKeyed = _ => 213; // 100 %
        Assert.Equal(TuneOutcome.OverPower, await c.RunCarrierAsync(10, "RTTY", TimeSpan.FromSeconds(5)));
        Assert.False(radio.Ptt);
        Assert.Equal(255, radio.PowerRaw);
    }

    [Fact]
    public async Task Carrier_StopUnkeysAndRestores_AndASecondRunIsRefusedMeanwhile()
    {
        var (_, radio, c) = await Setup();
        var run = c.RunCarrierAsync(10, "AM", TimeSpan.FromSeconds(20));
        var end = DateTime.UtcNow.AddSeconds(5);
        while (!radio.Ptt && DateTime.UtcNow < end) await Task.Delay(10);
        Assert.True(radio.Ptt);
        Assert.Equal(TuneOutcome.Busy, await c.RunCarrierAsync(10, "AM", TimeSpan.FromSeconds(1)));
        c.Stop();
        Assert.Equal(TuneOutcome.Stopped, await run.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.False(radio.Ptt);
        Assert.Equal(255, radio.PowerRaw);
    }

    [Fact]
    public async Task Sweep_MeasuresEachStep_FindsTheDip_AndReturnsToTheStartFrequency()
    {
        var (tx, radio, c) = await Setup(freq: 7_150_000);
        // A sharp dip at 7.175 MHz: raw 0 (1.0:1) there, rising 40 raw per 25 kHz away.
        radio.SwrRawAt = hz => (int)Math.Min(240, Math.Abs(hz - 7_175_000) / 25_000.0 * 40);
        var (plan, _) = SwrSweepPlanner.Plan(RadioModel.IC7300, 7_100_000, 7_250_000, 7);
        var reported = new List<SwrPoint>();

        var (outcome, points) = await c.RunSweepAsync(plan!, 10, "RTTY", new SyncProgress(reported.Add));

        Assert.Equal(TuneOutcome.Completed, outcome);
        Assert.Equal(7, points.Count);
        Assert.Equal(points, reported);
        Assert.Equal(7_175_000, points.MinBy(p => p.Swr)!.FrequencyHz);
        Assert.Equal(1.0, points.Min(p => p.Swr), 3);
        Assert.Equal(7_150_000, radio.FrequencyHz);   // back where it started
        Assert.False(radio.Ptt);
        Assert.Equal(255, radio.PowerRaw);
        Assert.True(radio.DataMode);
        Assert.Null(tx.TuneCarrierPowerCapPercent);
        // Each step keyed exactly once, and unkeyed before the next retune.
        Assert.Equal(7, radio.Snapshot().Count(IsPttOn));
    }

    [Fact]
    public async Task Sweep_StopsWhenStopIsPressed_AndStillRestores()
    {
        var (_, radio, c) = await Setup(freq: 7_150_000);
        var (plan, _) = SwrSweepPlanner.Plan(RadioModel.IC7300, 7_100_000, 7_250_000, 41);
        var run = c.RunSweepAsync(plan!, 10, "RTTY", new SyncProgress(_ => c.Stop()));
        var (outcome, points) = await run.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(TuneOutcome.Stopped, outcome);
        Assert.True(points.Count < 41);
        Assert.False(radio.Ptt);
        Assert.Equal(7_150_000, radio.FrequencyHz);
    }

    private sealed class SyncProgress(Action<SwrPoint> report) : IProgress<SwrPoint>
    {
        public void Report(SwrPoint value) => report(value);
    }
}

public class SwrTuneSessionSweepTests
{
    [Fact]
    public void SweepPoints_GoOnTheCurve_NotTheTimeTrace()
    {
        var s = new SwrTuneSession();
        s.AddSweepPoint(new SwrPoint(DateTimeOffset.UtcNow, 7_150_000, 1.3, 10));
        Assert.Single(s.FrequencyCurve);
        Assert.Empty(s.History);
        Assert.Equal(1.3, s.Best!.Swr);
    }
}
