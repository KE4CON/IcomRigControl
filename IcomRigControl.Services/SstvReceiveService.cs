using IcomRigControl.CivEngine;

namespace IcomRigControl.Services;

/// <summary>
/// A decoded SSTV image (or partial image) handed to the UI: the mode, the picture so far, how
/// many of its scan lines are filled in, and the mode's total line count.
/// </summary>
public readonly record struct SstvProgress(SstvModeId Mode, SstvImage Image, int LinesDecoded, int TotalLines);

/// <summary>
/// Live SSTV receiver: runs an IAudioCapture on the radio's RX audio, buffers it, and
/// periodically looks for a VIS header (<see cref="SstvVisDecoder"/>). Before a header is found
/// it keeps only a few seconds of audio; once it locks onto one it freezes the buffer front,
/// re-decodes the growing audio each tick with <see cref="SstvReceiver"/>, and raises
/// <see cref="ImageProgress"/> as more lines scroll in — then <see cref="ImageComplete"/> when the
/// whole frame has arrived, after which it trims the finished image and hunts for the next VIS.
/// Resilient: decode errors are recorded, never thrown to the capture thread. Receive-only — it
/// never touches the Transceiver. See CLAUDE.md SSTV.
/// </summary>
public class SstvReceiveService
{
    private readonly IAudioCapture _capture;
    private readonly int _sampleRate;
    private readonly int _processIntervalMs;

    private readonly List<float> _buffer = new();
    private readonly object _bufferLock = new();

    private bool _locked;
    private SstvModeId _mode;
    private int _scanStartSample;     // index into the (frozen) buffer where the image's scan starts
    private int _lastProgressLines;
    private int _imageDurSamples;

    private CancellationTokenSource? _cts;
    private Task? _processTask;

    public bool IsReceiving { get; private set; }
    public string? LastError { get; private set; }

    /// Raised when a VIS header is locked and the mode is known (before any lines decode).
    public event EventHandler<SstvModeId>? VisDetected;

    /// Raised each tick while a frame is filling in, with the image decoded so far.
    public event EventHandler<SstvProgress>? ImageProgress;

    /// Raised once when a full frame has been received.
    public event EventHandler<SstvProgress>? ImageComplete;

    public SstvReceiveService(IAudioCapture capture, int sampleRateHz = 44100, int processIntervalMs = 1000)
    {
        _capture = capture;
        _sampleRate = sampleRateHz;
        _processIntervalMs = processIntervalMs;
    }

    public void Start(string? deviceName = null)
    {
        Stop();
        lock (_bufferLock)
        {
            _buffer.Clear();
            _locked = false;
            _lastProgressLines = 0;
        }
        _capture.SamplesCaptured += OnSamplesCaptured;
        _capture.Start(_sampleRate, deviceName);
        _cts = new CancellationTokenSource();
        _processTask = Task.Run(() => ProcessLoopAsync(_cts.Token));
        IsReceiving = true;
    }

    private void OnSamplesCaptured(object? sender, short[] samples)
    {
        lock (_bufferLock)
        {
            _buffer.EnsureCapacity(_buffer.Count + samples.Length);
            foreach (short s in samples) _buffer.Add(s / 32768f);

            // Before a VIS is locked, keep only a short pre-roll (the VIS burst is ~1 s). Once
            // locked we stop trimming so the growing image audio stays anchored at _scanStartSample.
            if (!_locked)
            {
                int cap = _sampleRate * 6;
                if (_buffer.Count > cap) _buffer.RemoveRange(0, _buffer.Count - cap);
            }
        }
    }

    private async Task ProcessLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try { await Task.Delay(_processIntervalMs, ct); }
            catch (OperationCanceledException) { break; }

            try
            {
                if (!LockedTick()) AcquireTick();
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
            }
        }
    }

    // Not yet locked: look for a VIS header in the current pre-roll and, if found, lock onto it.
    private void AcquireTick()
    {
        float[] work;
        lock (_bufferLock)
        {
            if (_locked || _buffer.Count < _sampleRate) return; // need ~1 s
            work = _buffer.ToArray();
        }

        var vis = SstvVisDecoder.Detect(work, _sampleRate);
        if (!vis.Found) return;

        // Anchor the scan start relative to the buffer END, so front-trimming between the snapshot
        // and here can't invalidate it, then freeze the front by setting _locked.
        int tailFromEnd = work.Length - vis.ScanStartSample;
        var mode = SstvMode.Get(vis.Mode);
        lock (_bufferLock)
        {
            _scanStartSample = _buffer.Count - tailFromEnd;
            if (_scanStartSample < 0) _scanStartSample = 0;
            _mode = vis.Mode;
            _imageDurSamples = (int)Math.Round(SstvReceiver.ImageDurationSec(mode) * _sampleRate);
            _lastProgressLines = 0;
            _locked = true;
        }
        VisDetected?.Invoke(this, vis.Mode);
    }

    // Locked: re-decode the growing audio and report progress / completion. Returns false if not
    // locked (so the caller runs an acquire tick instead).
    private bool LockedTick()
    {
        float[] work;
        int scanStart;
        SstvModeId modeId;
        lock (_bufferLock)
        {
            if (!_locked) return false;
            work = _buffer.ToArray();
            scanStart = _scanStartSample;
            modeId = _mode;
        }

        var mode = SstvMode.Get(modeId);
        var (img, lines) = SstvReceiver.DecodeImage(work, _sampleRate, modeId, scanStart, mode.Lines);

        if (lines > _lastProgressLines)
        {
            _lastProgressLines = lines;
            ImageProgress?.Invoke(this, new SstvProgress(modeId, img, lines, mode.Lines));
        }

        if (lines >= mode.Lines)
        {
            ImageComplete?.Invoke(this, new SstvProgress(modeId, img, lines, mode.Lines));
            lock (_bufferLock)
            {
                int end = scanStart + _imageDurSamples;
                if (end > 0 && end < _buffer.Count) _buffer.RemoveRange(0, end);
                else _buffer.Clear();
                _locked = false;
                _lastProgressLines = 0;
            }
        }
        return true;
    }

    public void Stop()
    {
        _cts?.Cancel();
        _capture.SamplesCaptured -= OnSamplesCaptured;
        try { _capture.Stop(); } catch { }
        _cts?.Dispose();
        _cts = null;
        _processTask = null;
        IsReceiving = false;
        lock (_bufferLock) { _buffer.Clear(); _locked = false; _lastProgressLines = 0; }
    }
}
