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
/// it keeps only a few seconds of audio; once it has one it hands all further audio to a
/// <see cref="SstvPictureReader"/>, and raises <see cref="ImageProgress"/> as more lines scroll in
/// — then <see cref="ImageComplete"/> when the whole frame has arrived, after which it hunts for
/// the next VIS.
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

    private SstvPictureReader? _reader;   // the picture being received; null while waiting for a VIS
    private int _lastProgressLines;
    private long _arrived;               // samples captured since Start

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
            _reader = null;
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
            _arrived += samples.Length;

            // While waiting for a VIS (it lasts ~1 s), keep only a short pre-roll. While a picture
            // is being received every tick empties the buffer, so nothing may be dropped here.
            if (_reader is null)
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
                if (_reader is { } reader) ReadTick(reader); else AcquireTick();
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
            }
        }
    }

    // Look for a VIS header in the current pre-roll and, if there is one, start its picture.
    private void AcquireTick()
    {
        float[] work;
        long arrivedBefore;
        lock (_bufferLock)
        {
            if (_buffer.Count < _sampleRate) return; // need ~1 s
            work = _buffer.ToArray();
            arrivedBefore = _arrived;
        }

        var vis = SstvVisDecoder.Detect(work, _sampleRate);
        if (!vis.Found) return;

        int from = Math.Clamp(vis.ScanStartSample - (int)(SstvReceiver.LeadInSec * _sampleRate), 0, work.Length);
        var reader = new SstvPictureReader(SstvMode.Get(vis.Mode), _sampleRate,
            (vis.ScanStartSample - from) / (double)_sampleRate, vis.OffsetHz);
        reader.Add(work.AsSpan(from));
        lock (_bufferLock)
        {
            // What arrived since the snapshot stays for the next tick.
            int unread = (int)Math.Min(_buffer.Count, _arrived - arrivedBefore);
            _buffer.RemoveRange(0, _buffer.Count - unread);
            _lastProgressLines = 0;
            _reader = reader;
        }
        VisDetected?.Invoke(this, vis.Mode);
    }

    // Hand the newly arrived audio to the picture and report progress / completion.
    private void ReadTick(SstvPictureReader reader)
    {
        float[] work;
        lock (_bufferLock)
        {
            work = _buffer.ToArray();
            _buffer.Clear();
        }
        reader.Add(work);

        int lines = reader.RowsReady, total = reader.Mode.Lines;
        if (lines <= _lastProgressLines) return;
        _lastProgressLines = lines;
        var progress = new SstvProgress(reader.Mode.Id, reader.Draw(), lines, total);
        ImageProgress?.Invoke(this, progress);
        if (lines < total) return;

        ImageComplete?.Invoke(this, progress);
        lock (_bufferLock)
        {
            // The last piece may already hold the start of the next picture's header.
            _buffer.InsertRange(0, work);
            _lastProgressLines = 0;
            _reader = null;
        }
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
        lock (_bufferLock) { _buffer.Clear(); _reader = null; _lastProgressLines = 0; }
    }
}
