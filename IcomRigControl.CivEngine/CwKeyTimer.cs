using System;
using System.Collections.Generic;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Turns a stream of key-down / key-up transition timestamps into keyed tone on/off
/// segments (<see cref="CwSegment"/>) — the "straight key" input path for the CW SENDING
/// trainer. The caller reports each press and release with the current elapsed time (a
/// stopwatch in seconds); this records the duration of each completed key-down (a dit or
/// dah) and each completed key-up (a gap), ready to be graded by <see cref="CwSendGrader"/>
/// through the very same <see cref="MorseDecoder"/> the receive reader uses.
///
/// Pure timing logic — no audio, no DSP, no UI — so a whole "sending" attempt can be
/// reconstructed from a hand-built list of timestamps and asserted exactly in a unit test.
/// Repeated same-state transitions (key auto-repeat fires KeyDown over and over while a
/// key is held) are ignored, so only true edges become segments.
/// </summary>
public sealed class CwKeyTimer
{
    private readonly List<CwSegment> _segments = new();
    private bool _started;
    private bool _down;
    private double _lastEdgeSec;

    /// Records a key press at the given elapsed time (seconds). The first edge of an
    /// attempt simply starts the clock; later edges close the preceding segment.
    public void KeyDown(double atSeconds) => Edge(true, atSeconds);

    /// Records a key release at the given elapsed time (seconds).
    public void KeyUp(double atSeconds) => Edge(false, atSeconds);

    private void Edge(bool down, double atSeconds)
    {
        if (!_started)
        {
            // Begin on the first real key-down; a stray leading key-up is nothing to time.
            if (!down) return;
            _started = true;
            _down = true;
            _lastEdgeSec = atSeconds;
            return;
        }

        if (down == _down) return; // auto-repeat / duplicate edge — not a transition

        double dur = atSeconds - _lastEdgeSec;
        if (dur > 0) _segments.Add(new CwSegment(_down, dur));
        _down = down;
        _lastEdgeSec = atSeconds;
    }

    /// The completed on/off segments so far. If the key is currently down (the student
    /// is mid-element), that final tone is not yet closed — it closes on the next KeyUp.
    public IReadOnlyList<CwSegment> Segments => _segments;

    /// True once at least one key-down has been seen.
    public bool HasKeying => _started && _segments.Count > 0;

    /// Clears everything for a fresh attempt.
    public void Reset()
    {
        _segments.Clear();
        _started = false;
        _down = false;
        _lastEdgeSec = 0;
    }
}
