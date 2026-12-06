using System;
using System.Collections.Generic;
using IcomRigControl.CivEngine;

namespace IcomRigControl.Services;

/// <summary>
/// The sound-card input path for the CW SENDING trainer: listens to the operator keying a
/// real straight key or paddle (into a code-practice oscillator, or the radio's CW sidetone
/// with the key down into the rig's audio) and turns it into keyed on/off segments with the
/// same <see cref="CwToneDetector"/> the receive reader uses. When the operator pauses for a
/// configurable quiet period after sending something, the accumulated segments are raised as
/// one finished attempt for <see cref="CwSendGrader"/> to mark — the Morserino-style "send it
/// and I'll tell you what I heard" loop.
///
/// The pause that ends an attempt is detected from elapsed captured audio, not from a gap
/// segment: the tone detector only emits an off-segment when the NEXT key-down arrives, so a
/// trailing silence would otherwise never surface. We track how much audio has gone by since
/// the last keyed element and finish the attempt once that exceeds the quiet window.
///
/// Resilient: a bad audio chunk is caught and recorded, never thrown to the capture thread
/// (CLAUDE.md rule). Pure grading lives in CivEngine; this only does capture + segmentation.
/// </summary>
public class CwSendTrainerService
{
    private readonly IAudioCapture _capture;
    private readonly double _pitchHz;
    private readonly int _sampleRate;
    private readonly double _quietSeconds;
    private readonly object _lock = new();

    private CwToneDetector? _detector;
    private readonly List<CwSegment> _segments = new();
    private bool _sawTone;
    private double _totalSec;         // audio seconds seen since Start
    private double _lastActivitySec;  // _totalSec at the most recent keyed element

    public bool IsListening { get; private set; }
    public string? LastError { get; private set; }

    /// The CW pitch (Hz) the tone detector keys on — set this to the sidetone/oscillator tone.
    public double PitchHz => _pitchHz;

    /// Raised when an attempt finishes (the operator sent something and then paused). Carries
    /// a snapshot of the keyed segments, ready for CwSendGrader.Grade.
    public event EventHandler<IReadOnlyList<CwSegment>>? AttemptFinished;

    /// <param name="quietSeconds">How long a silence after keying ends an attempt.</param>
    public CwSendTrainerService(IAudioCapture capture, double pitchHz = 600,
                                int sampleRateHz = 44100, double quietSeconds = 1.5)
    {
        _capture = capture;
        _pitchHz = pitchHz;
        _sampleRate = sampleRateHz;
        _quietSeconds = quietSeconds;
    }

    public void Start(string? deviceName = null)
    {
        Stop();
        lock (_lock)
        {
            _detector = new CwToneDetector(_pitchHz, _sampleRate);
            _segments.Clear();
            _sawTone = false;
            _totalSec = 0;
            _lastActivitySec = 0;
        }
        _capture.SamplesCaptured += OnSamples;
        _capture.Start(_sampleRate, deviceName);
        IsListening = true;
    }

    private void OnSamples(object? sender, short[] samples)
    {
        try
        {
            var audio = new float[samples.Length];
            for (int i = 0; i < samples.Length; i++) audio[i] = samples[i] / 32768f;

            IReadOnlyList<CwSegment>? finished = null;
            lock (_lock)
            {
                if (_detector is null) return;

                bool sawSegmentThisChunk = false;
                foreach (var seg in _detector.Feed(audio))
                {
                    _segments.Add(seg);
                    if (seg.On) _sawTone = true;
                    sawSegmentThisChunk = true;
                }
                if (sawSegmentThisChunk) _lastActivitySec = _totalSec;

                _totalSec += audio.Length / (double)_sampleRate;

                // Attempt ends when at least one tone was heard and then it has been quiet
                // for the whole window.
                if (_sawTone && _totalSec - _lastActivitySec >= _quietSeconds)
                {
                    finished = new List<CwSegment>(_segments);
                    _segments.Clear();
                    _sawTone = false;
                    _lastActivitySec = _totalSec;
                }
            }

            if (finished is not null) AttemptFinished?.Invoke(this, finished);
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
        }
    }

    /// Discards any partially-keyed attempt without grading it.
    public void ResetAttempt()
    {
        lock (_lock)
        {
            _segments.Clear();
            _sawTone = false;
            _lastActivitySec = _totalSec;
        }
    }

    public void Stop()
    {
        _capture.SamplesCaptured -= OnSamples;
        try { _capture.Stop(); } catch { }
        lock (_lock)
        {
            _detector = null;
            _segments.Clear();
            _sawTone = false;
            _totalSec = 0;
            _lastActivitySec = 0;
        }
        IsListening = false;
    }
}
