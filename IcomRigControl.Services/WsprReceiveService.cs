using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;

namespace IcomRigControl.Services;

/// <summary>
/// Live WSPR reader. WSPR transmissions start one second into an even UTC minute and run ≈110.6 s,
/// so — unlike the streaming digital-mode readers — this service captures the radio's receive audio,
/// waits for an even-minute boundary, collects one whole transmission's worth of audio, then runs
/// the heavy <see cref="WsprReceiver"/> decode OFF the capture thread and raises any spot it finds.
/// It repeats every even minute. Resilient: a bad window is caught and recorded, never thrown to the
/// capture thread. Receive-only — it never touches the Transceiver. See CLAUDE.md WSPR.
/// </summary>
public class WsprReceiveService
{
    private readonly IAudioCapture _capture;
    private readonly WsprProfile _profile;
    private readonly int _sampleRate;
    private readonly bool _alignToEvenMinute;
    private readonly int _targetSamples;
    private readonly object _lock = new();

    private List<float>? _window;
    private bool _collecting;
    private DateTime _windowStartUtc;
    private DateTime _startUtc;
    private long _totalSamples;
    private int _decoding; // 0/1 guard so only one decode runs at a time

    public bool IsReceiving { get; private set; }
    public string? LastError { get; private set; }

    /// Raised when a WSPR transmission decodes to a spot.
    public event EventHandler<WsprDecode>? SpotDecoded;

    /// Raised with a short human status line (collecting / decoding / idle).
    public event EventHandler<string>? StatusChanged;

    public WsprReceiveService(IAudioCapture capture, WsprProfile profile,
        int sampleRateHz = 44100, bool alignToEvenMinute = true)
    {
        _capture = capture;
        _profile = profile;
        _sampleRate = sampleRateHz;
        _alignToEvenMinute = alignToEvenMinute;
        // One transmission plus a few seconds of margin for start jitter and the dt search.
        _targetSamples = (int)Math.Round((WsprProfile.TransmissionSeconds + 4.0) * sampleRateHz);
    }

    public void Start(string? deviceName = null)
    {
        Stop();
        lock (_lock)
        {
            _startUtc = DateTime.UtcNow;
            _totalSamples = 0;
            if (_alignToEvenMinute) { _collecting = false; _window = null; }
            else { _collecting = true; _window = new List<float>(_targetSamples); }
        }
        _capture.SamplesCaptured += OnSamplesCaptured;
        _capture.Start(_sampleRate, deviceName);
        IsReceiving = true;
        StatusChanged?.Invoke(this, _alignToEvenMinute
            ? "Listening — waiting for the next even UTC minute…"
            : "Listening…");
    }

    private void OnSamplesCaptured(object? sender, short[] samples)
    {
        try
        {
            DateTime chunkStart, chunkEnd;
            lock (_lock)
            {
                chunkStart = _startUtc.AddSeconds(_totalSamples / (double)_sampleRate);
                _totalSamples += samples.Length;
                chunkEnd = _startUtc.AddSeconds(_totalSamples / (double)_sampleRate);
            }

            var audio = new float[samples.Length];
            for (int i = 0; i < samples.Length; i++) audio[i] = samples[i] / 32768f;

            float[]? ready = null;
            DateTime readyStart = default;
            lock (_lock)
            {
                if (_alignToEvenMinute && !_collecting)
                {
                    DateTime boundary = NextEvenMinuteBoundary(chunkStart);
                    if (boundary <= chunkEnd)
                    {
                        _collecting = true;
                        _window = new List<float>(_targetSamples);
                        _windowStartUtc = boundary;
                        int off = (int)Math.Round((boundary - chunkStart).TotalSeconds * _sampleRate);
                        off = Math.Clamp(off, 0, audio.Length);
                        for (int i = off; i < audio.Length; i++) _window.Add(audio[i]);
                        StatusChanged?.Invoke(this, $"Collecting the {boundary:HH:mm} UTC window…");
                    }
                }
                else if (_window is not null)
                {
                    _window.AddRange(audio);
                }

                if (_collecting && _window is not null && _window.Count >= _targetSamples)
                {
                    ready = _window.ToArray();
                    readyStart = _windowStartUtc;
                    _window = null;
                    _collecting = !_alignToEvenMinute ? true : false;
                    if (!_alignToEvenMinute) _window = new List<float>(_targetSamples);
                }
            }

            if (ready is not null) LaunchDecode(ready, readyStart);
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
        }
    }

    private void LaunchDecode(float[] audio, DateTime windowStartUtc)
    {
        if (Interlocked.CompareExchange(ref _decoding, 1, 0) != 0) return; // a decode is still running
        StatusChanged?.Invoke(this, "Decoding…");
        _ = Task.Run(() =>
        {
            try
            {
                WsprDecode? d = DecodeWindow(audio);
                StatusChanged?.Invoke(this, d is null
                    ? $"No WSPR decoded in the {windowStartUtc:HH:mm} UTC window."
                    : $"Decoded {d.Message} in the {windowStartUtc:HH:mm} UTC window.");
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
            }
            finally
            {
                Interlocked.Exchange(ref _decoding, 0);
            }
        });
    }

    /// <summary>
    /// Decode one captured transmission window, raising <see cref="SpotDecoded"/> if a spot is
    /// found. Public so it is directly testable with known audio; the live path calls it off-thread.
    /// </summary>
    public WsprDecode? DecodeWindow(float[] audio)
    {
        WsprDecode? d = WsprReceiver.Decode(audio, _sampleRate, _profile);
        if (d is not null) SpotDecoded?.Invoke(this, d);
        return d;
    }

    public void Stop()
    {
        _capture.SamplesCaptured -= OnSamplesCaptured;
        try { _capture.Stop(); } catch { }
        lock (_lock) { _window = null; _collecting = false; }
        IsReceiving = false;
    }

    /// The first even-minute boundary strictly after <paramref name="t"/> (UTC).
    private static DateTime NextEvenMinuteBoundary(DateTime t)
    {
        var b = new DateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute, 0, DateTimeKind.Utc);
        if (b <= t) b = b.AddMinutes(1);
        while (b.Minute % 2 != 0) b = b.AddMinutes(1);
        return b;
    }
}
