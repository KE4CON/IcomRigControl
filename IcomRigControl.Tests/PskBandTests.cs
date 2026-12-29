using System;
using System.Collections.Generic;
using System.Linq;
using IcomRigControl.CivEngine;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// Reading every PSK signal at once: finding them, reading them, and not listing what is not there.
public class PskBandTests
{
    private const int Rate = 11025; // the reader's own working rate, so the tests run quickly
    private const double NoiseLevel = 0.01;

    private static float[] Noise(double seconds, Random random, double level = NoiseLevel)
    {
        var audio = new float[(int)(seconds * Rate)];
        for (int i = 0; i < audio.Length; i++)
            audio[i] = (float)(level * Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(2 * Math.PI * random.NextDouble()));
        return audio;
    }

    /// Adds a signal this many dB stronger than the noise in a channel as wide as its symbol rate.
    private static void AddSignal(float[] band, PskProfile speed, double hz, double db, string text, double startSeconds = 0, int rate = Rate)
    {
        float[] signal = PskModulator.Modulate(text, speed with { CenterFrequencyHz = hz }, rate, 1);
        double noise = NoiseLevel * NoiseLevel / (rate / 2.0) * speed.BaudRate;
        double gain = Math.Sqrt(noise * Math.Pow(10, db / 10) / signal.Average(x => (double)x * x));
        int at = (int)(startSeconds * rate);
        for (int i = 0; i < signal.Length && at + i < band.Length; i++) band[at + i] += (float)(gain * signal[i]);
    }

    private static string Message(int n) => string.Concat(Enumerable.Repeat($"cq cq de k{n}test ", 6));

    [Theory]
    [InlineData("PSK31", 31)]
    [InlineData("PSK63", 18)]
    public void ReadsEightSignalsAtOnce_StrongAndWeak(string speedName, double seconds)
    {
        var speed = PskProfile.Find(speedName);
        var (hz, db) = (new[] { 400, 610.4, 820, 1100, 1333.3, 2000, 2400, 2850 }, new[] { 20.0, 11, 30, 12, 40, 14, 12, 25 });
        var band = Noise(seconds, new Random(1));
        for (int i = 0; i < hz.Length; i++) AddSignal(band, speed, hz[i], db[i], Message(i), 0.3 * i);

        var reader = new PskBand(speed, Rate);
        reader.Feed(band);

        Assert.Equal(hz.Length, reader.Signals.Count);
        for (int i = 0; i < hz.Length; i++)
        {
            var signal = reader.Signals[i]; // listed from the lowest tone up
            Assert.InRange(signal.FrequencyHz, hz[i] - 0.3 * speed.BaudRate, hz[i] + 0.3 * speed.BaudRate);
            Assert.Contains($"de k{i}test cq cq de k{i}test", signal.Text);
        }
    }

    [Fact]
    public void KeepsTheStartOfTheMessage()
    {
        var band = Noise(20, new Random(2));
        AddSignal(band, PskProfile.Bpsk31, 1200, 20, "first words count " + Message(1), 3);
        var reader = new PskBand(PskProfile.Bpsk31, Rate);
        reader.Feed(band);
        Assert.Contains("first words count", Assert.Single(reader.Signals).Text);
    }

    [Fact]
    public void WorksAtTheSoundCardsRate()
    {
        const int cardRate = 44100;
        var band = new float[14 * cardRate];
        var random = new Random(3);
        for (int i = 0; i < band.Length; i++) band[i] = (float)(NoiseLevel * (random.NextDouble() - 0.5));
        AddSignal(band, PskProfile.Bpsk31, 700, 25, Message(1), 0, cardRate);
        AddSignal(band, PskProfile.Bpsk31, 2900, 25, Message(2), 0, cardRate);
        var reader = new PskBand(PskProfile.Bpsk31, cardRate);
        reader.Feed(band);
        Assert.Equal(2, reader.Signals.Count);
        Assert.Contains("de k2test cq", reader.Signals[1].Text);
    }

    [Theory]
    [InlineData("PSK31")]
    [InlineData("PSK63")]
    public void PlainNoiseAndSteadyTones_ListNothing(string speedName)
    {
        var band = Noise(40, new Random(4));
        for (int i = 0; i < band.Length; i++)
            band[i] += (float)(0.1 * Math.Cos(2 * Math.PI * 900 * i / Rate) + 0.02 * Math.Cos(2 * Math.PI * 1711 * i / Rate));
        var reader = new PskBand(PskProfile.Find(speedName), Rate);
        reader.Feed(band);
        Assert.Empty(reader.Signals);
    }

    [Fact]
    public void AStationThatComesBack_KeepsItsLine_AndAnOldLineGoes()
    {
        var random = new Random(5);
        var reader = new PskBand(PskProfile.Bpsk31, Rate);
        var over = Noise(24, random);
        AddSignal(over, PskProfile.Bpsk31, 1500, 20, Message(1));
        reader.Feed(over);
        reader.Feed(Noise(15, random));
        int id = Assert.Single(reader.Signals).Id;
        Assert.False(reader.Signals[0].IsHeard);
        Assert.InRange(reader.Signals[0].QuietSeconds, 10, 40);

        var next = Noise(24, random);
        AddSignal(next, PskProfile.Bpsk31, 1503, 20, Message(7));
        reader.Feed(next);
        var line = Assert.Single(reader.Signals);
        Assert.Equal(id, line.Id);
        Assert.Contains("k1test", line.Text);
        Assert.Contains("k7test", line.Text);

        reader.Feed(Noise(PskBand.KeepSeconds + 30, random));
        Assert.Empty(reader.Signals);
    }

    [Fact]
    public void Clear_EmptiesTheList_AndASignalStillSendingComesBack()
    {
        var band = Noise(40, new Random(6));
        AddSignal(band, PskProfile.Bpsk31, 1000, 20, Message(1) + Message(2) + Message(3));
        var reader = new PskBand(PskProfile.Bpsk31, Rate);
        reader.Feed(band[..(20 * Rate)]);
        Assert.Single(reader.Signals);
        reader.Clear();
        Assert.Empty(reader.Signals);
        reader.Feed(band[(20 * Rate)..]);
        Assert.Single(reader.Signals);
    }

    [Fact]
    public void QpskIsRefused() => Assert.Throws<ArgumentException>(() => new PskBand(PskProfile.Qpsk31, Rate));

    [Fact]
    public void Finder_GivesTheToneAndIgnoresTheEdges()
    {
        var band = Noise(6, new Random(7));
        AddSignal(band, PskProfile.Bpsk31, 1234.5, 30, Message(1));
        var finder = new PskBandFinder(31.25, Rate, 200, 3000);
        finder.Feed(band);
        var found = finder.Find()[0]; // strongest first; noise may add weak ones, which print nothing
        Assert.InRange(found.FrequencyHz, 1231, 1238);
        Assert.True(finder.IsCopy(1234.5 + 31, found));
        Assert.DoesNotContain(finder.Find().Skip(1), f => Math.Abs(f.FrequencyHz - found.FrequencyHz) < 45);
    }

    // ── The service and the list lines ───────────────────────────────────

    private sealed class FakeCapture : IAudioCapture
    {
        public event EventHandler<short[]>? SamplesCaptured;
        public bool IsCapturing { get; private set; }
        public void Start(int sampleRateHz, string? deviceName = null) => IsCapturing = true;
        public void Stop() => IsCapturing = false;
        public List<string> GetAvailableDevices() => new();
        public void Give(float[] audio) =>
            SamplesCaptured?.Invoke(this, Array.ConvertAll(audio, a => (short)(Math.Clamp(a, -1, 1) * 32767)));
    }

    [Fact]
    public void Service_RaisesTheListAndStops()
    {
        var capture = new FakeCapture();
        var service = new PskBandService(capture, PskProfile.Bpsk31, Rate);
        IReadOnlyList<PskBandLine> latest = Array.Empty<PskBandLine>();
        int updates = 0;
        service.Updated += (_, lines) => { latest = lines; updates++; };
        service.Start();
        var band = Noise(15, new Random(8));
        AddSignal(band, PskProfile.Bpsk31, 900, 25, Message(3));
        foreach (var piece in band.Chunk(Rate / 10)) capture.Give(piece);

        Assert.InRange(updates, 25, 31); // about twice a second
        var line = Assert.Single(latest);
        Assert.True(line.IsCallingCq);
        Assert.Null(service.LastError);

        service.Stop();
        capture.Give(band);
        Assert.InRange(updates, 25, 31);
        Assert.False(service.IsReceiving);
    }

    [Theory]
    [InlineData("cq cq de k1abc", 0, true)]
    [InlineData("tnx for cq answer", 0, true)] // the word alone counts; the operator reads the rest
    [InlineData("73 de k1abc", 0, false)]
    [InlineData("cqd scqx", 0, false)]
    [InlineData("cq cq de k1abc", 90, false)]
    public void CallingCq_NeedsTheWord_Lately(string text, double quiet, bool calling) =>
        Assert.Equal(calling, new PskBandLine(1, 1000, false, quiet, text).IsCallingCq);

    [Fact]
    public void Tail_IsTheEndOnOneLine()
    {
        var line = new PskBandLine(1, 1000, true, 0, "one\n two  three\r\nfour");
        Assert.Equal("one two three four", line.Tail(50));
        Assert.Equal("…ree four", line.Tail(9));
    }
}
