using System.Text;

namespace IcomRigControl.CivEngine;

/// <summary>
/// The strength of evenly spaced tones over the last symbol, kept up to date sample by sample (a sliding
/// Fourier transform). Shared by the receivers of modes that send one tone at a time.
/// </summary>
internal sealed class ToneBank
{
    private readonly double[] _re, _im, _cos, _sin, _cosEnd, _sinEnd, _last;
    private int _next;

    private readonly int _neighbor;
    private readonly double _edges;

    /// With <paramref name="edges"/> above 0 the ends of the symbol count for less, by a raised cosine that
    /// needs the tone one symbol rate (<paramref name="neighbor"/> steps) to each side.
    public ToneBank(double lowestHz, double stepHz, int count, int sampleRate, int symbolLength, int neighbor = 0, double edges = 0)
    {
        _neighbor = neighbor;
        _edges = edges / 2;
        _re = new double[count];
        _im = new double[count];
        _cos = new double[count];
        _sin = new double[count];
        _cosEnd = new double[count];
        _sinEnd = new double[count];
        _last = new double[symbolLength];
        for (int i = 0; i < count; i++)
        {
            double turn = 2 * Math.PI * (lowestHz + i * stepHz) / sampleRate;
            (_sin[i], _cos[i]) = Math.SinCos(turn);
            (_sinEnd[i], _cosEnd[i]) = Math.SinCos(turn * symbolLength);
        }
    }

    public void Add(double sample)
    {
        double oldest = _last[_next];
        _last[_next] = sample;
        _next = (_next + 1) % _last.Length;
        for (int i = 0; i < _re.Length; i++)
        {
            double re = _re[i] * _cos[i] - _im[i] * _sin[i] + sample - oldest * _cosEnd[i];
            _im[i] = _re[i] * _sin[i] + _im[i] * _cos[i] - oldest * _sinEnd[i];
            _re[i] = re;
        }
    }

    public void ReadMagnitudes(double[] magnitudes)
    {
        for (int i = _neighbor; i < _re.Length - _neighbor; i++)
        {
            double re = _re[i], im = _im[i];
            if (_edges > 0)
            {
                re -= _edges * (_re[i - _neighbor] + _re[i + _neighbor]);
                im -= _edges * (_im[i - _neighbor] + _im[i + _neighbor]);
            }
            magnitudes[i] = Math.Sqrt(re * re + im * im);
        }
    }
}

/// <summary>
/// Finds where each symbol starts. Exactly on a symbol one tone holds all the energy; in between, two
/// share it. The purity (strongest tone over all of them) therefore peaks once a symbol.
/// </summary>
internal sealed class SymbolClock
{
    public const int Slots = 32; // looks per symbol
    private const double AveragingSymbols = 24;

    private double _cos, _sin;
    private long _next = Slots;

    /// True when a symbol has just ended.
    public bool Tick(long slot, double purity)
    {
        (double sin, double cos) = Math.SinCos(2 * Math.PI * (slot % Slots) / Slots);
        const double weight = 1 / (AveragingSymbols * Slots);
        _cos += weight * (purity * cos - _cos);
        _sin += weight * (purity * sin - _sin);
        if (slot < _next) return false;

        int start = (int)Math.Round(Math.Atan2(_sin, _cos) / (2 * Math.PI) * Slots);
        int shift = (int)(((start - slot) % Slots + Slots + Slots / 2) % Slots) - Slots / 2;
        _next = slot + Slots + shift;
        return true;
    }
}

/// One way of reading the signal: how well it fits, and the characters it read.
internal abstract class Reading(int offset)
{
    /// Which tuning step this is.
    public int Offset => offset;
    public double Score { get; protected set; }

    /// What readings are compared by.
    public virtual double Rank => Score;
    public Queue<(long Slot, byte Character, double Fit, double Score)> Characters { get; } = new();
}

/// What the fit reads on plain noise, and the lowest fit at which text is shown (quiet, and with the last
/// bit of reach).
internal readonly record struct FitLevels(double Noise, double Normal, double Weak, double Perfect);

/// <summary>
/// Prints from the reading that fits best. Characters wait until the fit, an average, has caught up with
/// them, so the start of a message is not lost and noise before it is not printed.
/// </summary>
internal sealed class BestReading(Reading[] readings, Reading start, FitLevels levels, long holdSlots, long bitSlots, double? switchAt = null)
{
    private long _printedUpTo, _skipUpTo;
    private bool _afterReturn, _atLineStart = true;

    public Reading Best { get; private set; } = start;
    public bool WeakSignals { get; set; }
    public bool IsCopying => Best.Score >= Squelch;
    private double Squelch => WeakSignals ? levels.Weak : levels.Normal;

    /// 0 on plain noise, 10 for a perfect signal.
    public double Strength => 10 * Math.Max(0, Best.Score - levels.Noise) / (levels.Perfect - levels.Noise);

    /// Noise just before or after a strong signal fits far worse than the signal does; a weak signal and
    /// noise are too alike to tell apart this way, so there nothing is dropped.
    private double LowestFit(double score) => levels.Noise + 0.25 * (score - levels.Noise) - 0.08;

    public void Print(long slot, StringBuilder text)
    {
        Reading top = readings.MaxBy(r => r.Rank)!;
        if (top.Rank > Best.Rank + (switchAt ?? (levels.Normal - levels.Noise) / 2))
        {
            Best = top;
            _skipUpTo = _printedUpTo + 2 * bitSlots; // what the other reading already printed
        }

        long due = slot - holdSlots;
        while (Best.Characters.TryPeek(out var next) && next.Slot <= due)
        {
            Best.Characters.Dequeue();
            // The fit now covers the start of a message, the fit back then its end.
            double score = Math.Max(Best.Score, next.Score);
            if (score < Squelch || next.Fit < LowestFit(score) || next.Slot <= _skipUpTo) continue;
            _printedUpTo = next.Slot;
            Append(next.Character, text);
        }
        foreach (Reading reading in readings)
            while (reading.Characters.TryPeek(out var old) && old.Slot <= due) reading.Characters.Dequeue();
    }

    /// Each message starts and ends with returns; only one of them moves to a new line.
    private void Append(byte c, StringBuilder text)
    {
        bool newLine = c == '\r' ? !_atLineStart : c == '\n' && !_afterReturn;
        _afterReturn = c == '\r';
        if (newLine) { text.Append('\n'); _atLineStart = true; }
        else if (c is >= 32 and not 127 or (byte)'\b') { text.Append((char)c); _atLineStart = false; }
    }
}

/// <summary>
/// The error correction and character code MFSK and THOR have in common: pairs of soft bits in, text out.
/// </summary>
internal sealed class CodedReading(int offset) : Reading(offset)
{
    private const double ScoreBits = 32; // averaging time of the fit
    private const double FitBits = 8;    // and of each character's own fit

    private readonly MfskCode.Viterbi _viterbi = new();
    private readonly double[] _fits = new double[MfskCode.Viterbi.Traceback];
    private int _fitNext;
    private double _fit;
    private float _previous;
    private int _bits = 1;

    public void Add(float bit, bool completesPair, long slot)
    {
        if (completesPair)
        {
            int text = _viterbi.Decode(_previous, bit, out float agreement);
            Score += (agreement - Score) / ScoreBits;
            double fitThen = _fits[_fitNext]; // when this text bit was received
            _fits[_fitNext] = _fit += (agreement - _fit) / FitBits;
            _fitNext = (_fitNext + 1) % _fits.Length;
            _bits = _bits << 1 | text;
            if ((_bits & 7) == 1) // 00 ends a character, 1 starts the next
            {
                if (MfskVaricode.Decode(_bits >> 1) is { } c) Characters.Enqueue((slot, c, fitThen, Score));
                _bits = 1;
            }
            else if (_bits > 1 << 20) _bits = 1 << 19; // idle: no character is this long
        }
        _previous = bit;
    }
}
