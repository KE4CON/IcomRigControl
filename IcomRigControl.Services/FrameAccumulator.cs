namespace IcomRigControl.Services;

/// <summary>
/// Reframes an arbitrary stream of captured PCM samples into fixed-size frames
/// for the codec. Audio devices hand back buffers of whatever size they like;
/// Opus needs exactly FrameSize samples per encode. Add() buffers the input and
/// returns every complete frame it can form, keeping the remainder for next time.
/// Not thread-safe — call from a single producer (the capture callback).
///
/// Backed by a reusable array with a running count rather than a List with
/// per-frame GetRange/ToArray/RemoveRange: this runs on every capture buffer in
/// the live audio path, so it allocates only the frame arrays it must return
/// (one each) and compacts the leftover once per Add instead of shifting the
/// buffer down once per frame.
/// </summary>
public class FrameAccumulator
{
    private readonly int _frameSize;
    private short[] _buffer;
    private int _count;

    public FrameAccumulator(int frameSize)
    {
        _frameSize = frameSize;
        _buffer = new short[System.Math.Max(frameSize * 2, 1)];
    }

    public List<short[]> Add(short[] samples)
    {
        EnsureCapacity(_count + samples.Length);
        System.Array.Copy(samples, 0, _buffer, _count, samples.Length);
        _count += samples.Length;

        var frames = new List<short[]>();
        int consumed = 0;
        while (_count - consumed >= _frameSize)
        {
            var frame = new short[_frameSize];
            System.Array.Copy(_buffer, consumed, frame, 0, _frameSize);
            frames.Add(frame);
            consumed += _frameSize;
        }

        // Compact the unconsumed remainder to the front once, not per frame.
        if (consumed > 0)
        {
            int remaining = _count - consumed;
            if (remaining > 0) System.Array.Copy(_buffer, consumed, _buffer, 0, remaining);
            _count = remaining;
        }
        return frames;
    }

    private void EnsureCapacity(int needed)
    {
        if (_buffer.Length >= needed) return;
        int newLen = _buffer.Length * 2;
        while (newLen < needed) newLen *= 2;
        System.Array.Resize(ref _buffer, newLen);
    }
}
