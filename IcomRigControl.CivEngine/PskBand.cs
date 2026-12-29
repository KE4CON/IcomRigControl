using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace IcomRigControl.CivEngine;

/// <summary>One signal on the band and what it has said.</summary>
public sealed class PskBandSignal
{
    // Enough for the last few overs of a contact; older text is dropped.
    internal const int MaxText = 4000;

    private readonly StringBuilder _text = new();

    internal PskBandSignal(int id, double hz) { Id = id; FrequencyHz = hz; }

    /// Stays the same for as long as the signal is listed.
    public int Id { get; }
    /// The audio tone, in Hz.
    public double FrequencyHz { get; internal set; }
    /// Seconds since a letter was last read.
    public double QuietSeconds { get; internal set; }
    public bool IsHeard { get; internal set; }
    public string Text => _text.ToString();

    internal PskDecoder? Reader;
    internal double ReaderHz;       // where the reader was started
    internal double UnheardSeconds; // since the reader last heard the signal
    internal double CopySeconds;    // for how long it has looked like another signal's edge
    internal int Letters;
    internal readonly Queue<(double At, string Text)> Held = new();
    internal double HeldClock;

    internal void NewLine() => _text.Append('\n');

    internal void Add(string text)
    {
        _text.Append(text);
        QuietSeconds = 0;
        Letters += text.Count(char.IsLetterOrDigit);
        if (_text.Length > MaxText) _text.Remove(0, _text.Length - MaxText);
    }
}

/// <summary>
/// Reads every BPSK signal of one speed in the audio at the same time. PskBandFinder finds them; each gets
/// a PskDecoder of its own, which is first given the last few seconds again, so the start of the
/// message is not lost. A signal is listed once it has printed a few letters. When it stops, its line
/// stays for a while, and a station that comes back on the same tone carries on in the same line.
/// </summary>
public sealed class PskBand
{
    /// The most signals read at once, so a crowded band cannot overload a small computer.
    public const int MaxSignals = 40;
    /// How long a line stays after its last letter.
    public const double KeepSeconds = 180;

    private const double WorkRate = 11_025;    // audio up to 3 kHz needs no more
    private const double LookSeconds = 0.25;   // how often the list is brought up to date
    private const double ReplaySeconds = 5;    // longer than the finder needs at PSK31
    private const double AfcShare = 0.3;       // at half the symbol rate a reader can lock onto the wrong tone
    private const double HoldSymbols = 48;     // how long the squelch takes to notice that a signal has gone
    private const double CopySeconds = 1.5;    // how long to be sure that a line is another signal's edge
    private const double LetGoSeconds = 6;     // a reader with nothing to read is closed
    private const int LettersToList = 6;       // noise prints a few now and then
    private const double SameSignalHz = 12;    // a station that comes back this near is the same one

    private readonly double _baud, _low, _high;
    private readonly int _factor, _rate;
    private readonly double[] _lowPass;
    private readonly float[] _tail;            // the last input samples, for the low-pass filter
    private int _tailAt, _untilNext;
    private readonly List<float> _block = new();
    private readonly float[] _past;            // the last ReplaySeconds
    private long _pastCount;
    private readonly PskBandFinder _finder;
    private readonly List<PskBandSignal> _signals = new();
    private int _nextId = 1;

    /// <param name="profile">The speed to look for; BPSK only. Its center is not used.</param>
    public PskBand(PskProfile profile, int sampleRateHz = 44100, double lowHz = 200, double highHz = 3000)
    {
        if (profile.Qpsk) throw new ArgumentException("Only the BPSK modes can be read many at once.", nameof(profile));
        _baud = profile.BaudRate;
        _low = lowHz;
        _high = highHz;
        _factor = Math.Max(1, (int)(sampleRateHz / WorkRate));
        _rate = sampleRateHz / _factor;
        _lowPass = MakeLowPass(_factor);
        _tail = new float[_lowPass.Length];
        _untilNext = _factor;
        _past = new float[(int)(ReplaySeconds * _rate)];
        _finder = new PskBandFinder(_baud, _rate, lowHz, highHz);
    }

    /// The signals that have printed something, lowest tone first.
    public IReadOnlyList<PskBandSignal> Signals =>
        _signals.Where(s => s.Letters >= LettersToList).OrderBy(s => s.FrequencyHz).ToList();

    /// Feeds a chunk of audio (-1..1).
    public void Feed(float[] samples)
    {
        int blockLength = (int)(LookSeconds * _rate);
        foreach (float s in samples)
        {
            _tail[_tailAt] = s;
            if (++_tailAt == _tail.Length) _tailAt = 0;
            if (--_untilNext > 0) continue;
            _untilNext = _factor;
            double sum = 0;
            for (int i = 0, j = _tailAt; i < _lowPass.Length; i++)
            {
                sum += _tail[j] * _lowPass[i];
                if (++j == _tail.Length) j = 0;
            }
            _block.Add((float)sum);
            if (_block.Count < blockLength) continue;
            TakeBlock(_block.ToArray());
            _block.Clear();
        }
    }

    /// Forgets everything heard so far.
    public void Clear() => _signals.Clear();

    private void TakeBlock(float[] block)
    {
        double seconds = block.Length / (double)_rate;
        foreach (float s in block) _past[_pastCount++ % _past.Length] = s;

        foreach (var signal in _signals)
        {
            signal.QuietSeconds += seconds;
            if (signal.Reader is null) continue;
            Read(signal, block);
            signal.UnheardSeconds = signal.IsHeard ? 0 : signal.UnheardSeconds + seconds;
            if (signal.UnheardSeconds >= LetGoSeconds) signal.Reader = null;
        }
        _signals.RemoveAll(s => s.Reader is null && (s.Letters < LettersToList || s.QuietSeconds > KeepSeconds));

        _finder.Feed(block);
        var found = _finder.Find();
        DropCopies(found, seconds);
        foreach (var f in found) Follow(f.FrequencyHz);
        DropDoubles();
    }

    /// Letters are held for a moment and thrown away if the signal turns out to be gone: the squelch
    /// needs that long to close, and what is read in the meantime is noise.
    private void Read(PskBandSignal signal, float[] audio)
    {
        string text = signal.Reader!.Feed(audio);
        double seconds = audio.Length / (double)_rate;
        signal.IsHeard = signal.Reader.HearsSignal;
        if (!signal.IsHeard)
        {
            signal.Held.Clear();
            return;
        }
        signal.FrequencyHz = signal.ReaderHz + signal.Reader.CarrierOffsetHz;
        signal.HeldClock += seconds;
        if (text.Length > 0) signal.Held.Enqueue((signal.HeldClock, text));
        while (signal.Held.TryPeek(out var first) && signal.HeldClock - first.At >= HoldSymbols / _baud)
            signal.Add(signal.Held.Dequeue().Text);
    }

    private void Follow(double hz)
    {
        if (hz < _low || hz > _high) return;
        if (_signals.Any(s => s.Reader is not null && Math.Abs(s.FrequencyHz - hz) < _baud)) return;
        if (_signals.Count(s => s.Reader is not null) >= MaxSignals) return;

        var signal = _signals.Where(s => s.Reader is null && Math.Abs(s.FrequencyHz - hz) < SameSignalHz)
                             .MinBy(s => Math.Abs(s.FrequencyHz - hz));
        bool back = signal is not null;
        if (signal is null) _signals.Add(signal = new PskBandSignal(_nextId++, hz));
        else signal.NewLine();

        signal.FrequencyHz = signal.ReaderHz = hz;
        signal.UnheardSeconds = 0;
        signal.Reader = new PskDecoder(new PskProfile(hz, _baud), _rate, afcLimitHz: _baud * AfcShare);
        // A station that was listed a moment ago must not have its last words read twice.
        double replay = back ? Math.Min(ReplaySeconds, signal.QuietSeconds) : ReplaySeconds;
        // Fed in the usual pieces, so letters are held and let go as they would have been.
        foreach (float[] piece in Past((int)(replay * _rate)).Chunk((int)(LookSeconds * _rate))) Read(signal, piece);
    }

    /// Before a signal's middle is clear a reader can start on its edge. Once the finder knows better, it goes.
    private void DropCopies(List<PskFound> found, double seconds)
    {
        foreach (var s in _signals)
        {
            bool copy = s.Reader is not null
                && !found.Any(f => Math.Abs(f.FrequencyHz - s.FrequencyHz) < _baud * AfcShare)
                && found.Any(f => _finder.IsCopy(s.FrequencyHz, f));
            s.CopySeconds = copy ? s.CopySeconds + seconds : 0;
        }
        _signals.RemoveAll(s => s.CopySeconds >= CopySeconds);
    }

    /// Two readers can drift onto one signal; the one that has read less goes.
    private void DropDoubles()
    {
        for (int i = _signals.Count - 1; i >= 0; i--)
            if (_signals[i].Reader is not null && _signals.Any(o => o != _signals[i] && o.Reader is not null &&
                    Math.Abs(o.FrequencyHz - _signals[i].FrequencyHz) < _baud / 2 &&
                    (o.Letters, -o.Id).CompareTo((_signals[i].Letters, -_signals[i].Id)) > 0))
                _signals.RemoveAt(i);
    }

    private float[] Past(int count)
    {
        count = (int)Math.Min(count, Math.Min(_pastCount, _past.Length));
        var audio = new float[count];
        for (int i = 0; i < count; i++) audio[i] = _past[(_pastCount - count + i) % _past.Length];
        return audio;
    }

    /// Keeps everything up to 3 kHz and removes what would fold down onto it (Hamming-windowed sinc).
    private static double[] MakeLowPass(int factor)
    {
        if (factor == 1) return new[] { 1.0 };
        int half = 6 * factor;
        var taps = new double[2 * half + 1];
        for (int i = -half; i <= half; i++)
        {
            double x = (double)i / factor; // cut-off at half the new sample rate
            double sinc = x == 0 ? 1 : Math.Sin(Math.PI * x) / (Math.PI * x);
            taps[i + half] = sinc * (0.54 + 0.46 * Math.Cos(Math.PI * i / half));
        }
        double sum = taps.Sum();
        for (int i = 0; i < taps.Length; i++) taps[i] /= sum;
        return taps;
    }
}
