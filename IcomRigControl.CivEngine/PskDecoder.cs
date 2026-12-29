using System;
using System.Linq;
using System.Numerics;
using System.Text;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Streaming PSK decoder (BPSK and QPSK, 31.25 to 250 baud): turns audio into text.
///   1. An oscillator moves the audio tone down to zero frequency, and the result is averaged into
///      16 steps per symbol, smoothly enough that strong signals further away do not fold in.
///   2. A receive filter made for the transmitted pulse: of all filters that read one symbol without
///      any of its neighbors leaking in, it is the one that lets the least noise through. No neighbor
///      leaks in, so QPSK's 90-degree steps come out clean (a one-symbol average smears them to 45).
///   3. Symbol timing from the rise and fall of the loudness, averaged over many symbols.
///   4. Each symbol is compared with the one before, so the absolute phase does not matter. BPSK reads
///      the bit directly; QPSK goes through the Viterbi decoder.
///   5. Automatic frequency control (AFC) from the same comparison, with the data taken out by squaring
///      (BPSK) or the 4th power (QPSK). It lets go and returns to the center when there is no signal.
///   6. A squelch, so plain noise does not print as letters.
/// Checked against fldigi's own PSK code: see docs/internal/audit/FINDINGS.md (2026-12-29).
/// </summary>
public sealed class PskDecoder
{
    private const int Steps = 16;          // filter steps per symbol
    private const int Neighbors = 3;       // neighbors on each side that the filter keeps out
    private const double SteadyShare = 1.0 / 32; // smoothing of the signal measure and the AFC
    private const double TimingShare = 1.0 / 48;

    // Measured, not from a specification: see the findings entry named above.
    // On plain noise the signal measure stays under 0.35 (BPSK) and 0.81 (QPSK).
    private const double BpskOpens = 0.36, BpskCloses = 0.25;
    private const double QpskOpens = 0.82, QpskCloses = 0.78;

    private static readonly double[] Filter = MakeFilter();

    private readonly int _sampleRate;
    private readonly bool _qpsk, _afc;
    private readonly int _power;           // 2 for BPSK, 4 for QPSK
    private readonly double _center, _limit, _samplesPerStep, _samplesPerSymbol;

    private double _phase, _w;             // oscillator
    private Complex _sumA, _sumB, _sumC;   // the three steps being averaged at any moment
    private double _stepLeft;              // samples still to come in this step

    private readonly Complex[] _line = new Complex[Filter.Length]; // newest at _at
    private int _at;
    private readonly Complex[] _out = new Complex[4 * Steps];      // filtered steps
    private long _step = -1;
    private Complex _clock;                // loudness rise and fall at the symbol rate
    private double _next = Steps;          // step position of the next symbol

    private Complex _previous;
    private Complex _steady;               // data-free phase step, averaged: length 0..1 = how steady
    private double _loudness;
    private readonly QpskViterbi? _viterbi;
    private readonly PskVaricode.BitDecoder _letters = new();

    public PskDecoder(PskProfile? profile = null, int sampleRateHz = 44100, bool afc = true, double afcLimitHz = 20.0)
    {
        var p = profile ?? PskProfile.Bpsk31;
        _sampleRate = sampleRateHz;
        _qpsk = p.Qpsk;
        _afc = afc;
        _power = _qpsk ? 4 : 2;
        _center = _w = 2 * Math.PI * p.CenterFrequencyHz / sampleRateHz;
        _limit = 2 * Math.PI * afcLimitHz / sampleRateHz;
        _samplesPerSymbol = sampleRateHz / p.BaudRate;
        _stepLeft = _samplesPerStep = _samplesPerSymbol / Steps;
        if (_qpsk) _viterbi = new QpskViterbi();
    }

    /// Where the AFC is listening, in Hz away from the chosen center (for the tuning hint).
    public double CarrierOffsetHz => (_w - _center) * _sampleRate / (2 * Math.PI);

    /// How sure the decoder is that it hears this kind of signal, 0 to 1.
    public double SignalQuality => _qpsk ? _viterbi!.Quality : _steady.Magnitude;

    /// True while the squelch is open: letters print and the AFC follows the signal.
    public bool HearsSignal { get; private set; }

    /// Feeds a chunk of audio (-1..1). Returns any newly decoded text.
    public string Feed(float[] samples)
    {
        var text = new StringBuilder();
        foreach (float s in samples)
        {
            // Each step is averaged over three step lengths with a rounded weight (a quadratic B-spline). A
            // plain average lets a strong signal 500 Hz away (or 1000, 1500…) at PSK31 through as a false copy.
            double left = Math.Clamp(_stepLeft / _samplesPerStep, 0, 1), done = 1 - left;
            var value = new Complex(s * Math.Cos(_phase), -s * Math.Sin(_phase));
            _sumA += value * (0.5 * left * left);
            _sumB += value * (0.5 + left * done);
            _sumC += value * (0.5 * done * done);
            _phase += _w;
            if (_phase > Math.PI) _phase -= 2 * Math.PI;
            if (--_stepLeft > 0) continue;
            _stepLeft += _samplesPerStep;
            TakeStep(_sumA / _samplesPerStep, text);
            (_sumA, _sumB, _sumC) = (_sumB, _sumC, Complex.Zero);
        }
        return text.ToString();
    }

    private void TakeStep(Complex value, StringBuilder text)
    {
        _at = (_at + 1) % _line.Length;
        _line[_at] = value;
        Complex sum = Complex.Zero;
        for (int i = 0, j = _at; i < Filter.Length; i++) // the filter is symmetrical
        {
            sum += _line[j] * Filter[i];
            if (--j < 0) j = _line.Length - 1;
        }
        _step++;
        _out[_step % _out.Length] = sum;

        double size = sum.Real * sum.Real + sum.Imaginary * sum.Imaginary;
        _loudness += (size - _loudness) / (Steps * 32);
        if (_loudness > 0)
            _clock += (Complex.FromPolarCoordinates(Math.Min(size / _loudness, 4), -2 * Math.PI * (_step % Steps) / Steps) - _clock)
                      * (TimingShare / Steps);

        if (_step >= _next + 1) TakeSymbol(text);
    }

    private void TakeSymbol(StringBuilder text)
    {
        long whole = (long)Math.Floor(_next);
        double part = _next - whole;
        Complex symbol = _out[whole % _out.Length] * (1 - part) + _out[(whole + 1) % _out.Length] * part;

        // The next symbol is one symbol on, moved toward where the loudness peaks.
        double peak = -_clock.Phase * Steps / (2 * Math.PI);
        double off = Math.IEEERemainder(peak - _next, Steps);
        _next += Steps + 0.2 * off;

        Complex turn = symbol * Complex.Conjugate(_previous);
        _previous = symbol;
        double size = turn.Magnitude;
        if (size <= 0.003 * _loudness) return; // the signal has just stopped: only the filter's own tail is left

        // Take the data out of the phase step; what stays is the tuning error, times 2 or 4.
        Complex clean = Complex.Pow(turn / size, _power);
        _steady += (clean - _steady) * SteadyShare;
        HearsSignal = SignalQuality > (HearsSignal ? (_qpsk ? QpskCloses : BpskCloses) : (_qpsk ? QpskOpens : BpskOpens));
        if (_afc) FollowTuning();

        if (_qpsk)
        {
            if (_viterbi!.Feed(turn / Math.Max(size, _loudness)) is { } bit) Print(bit, text);
        }
        else Print(turn.Real > 0 ? 1 : 0, text);
    }

    private void FollowTuning()
    {
        if (HearsSignal)
        {
            double error = _steady.Phase / _power;
            double move = 0.08 * error;
            _w = Math.Clamp(_w + move / _samplesPerSymbol, _center - _limit, _center + _limit);
            // The average was taken before this move, so turn it by the same amount.
            _steady *= Complex.FromPolarCoordinates(1, -_power * move);
        }
        else _w += (_center - _w) * 0.02;
    }

    private void Print(int bit, StringBuilder text)
    {
        string letter = _letters.Push(bit);
        if (HearsSignal) text.Append(letter);
    }

    /// The receive filter: a mix of copies of the transmitted pulse, one symbol apart, chosen so that the
    /// result is 1 for the wanted symbol and 0 for each neighbor. Such a mix is the lowest-noise filter
    /// that does this.
    private static double[] MakeFilter() => MakeFilter(Steps);

    /// The same filter at another number of steps per symbol. Its length is 8 symbols, plus one step.
    internal static double[] MakeFilter(double stepsPerSymbol)
    {
        const int count = 2 * Neighbors + 1;
        int half = (int)((Neighbors + 1) * stepsPerSymbol);
        double Pulse(double step) =>
            Math.Abs(step) >= stepsPerSymbol ? 0 : 0.5 * (1 + Math.Cos(Math.PI * step / stepsPerSymbol));
        double Overlap(int apart) => Enumerable.Range(-half, 2 * half + 1).Sum(t => Pulse(t) * Pulse(t - apart * stepsPerSymbol));

        var rows = new double[count, count + 1];
        for (int r = 0; r < count; r++)
        {
            for (int c = 0; c < count; c++) rows[r, c] = Overlap(r - c);
            rows[r, count] = r == Neighbors ? 1 : 0;
        }
        for (int p = 0; p < count; p++) // solve by elimination; the matrix is well behaved, so no row swaps
            for (int r = 0; r < count; r++)
            {
                if (r == p) continue;
                double f = rows[r, p] / rows[p, p];
                for (int c = p; c <= count; c++) rows[r, c] -= f * rows[p, c];
            }

        var filter = new double[2 * half + 1];
        for (int t = -half; t <= half; t++)
            for (int k = 0; k < count; k++)
                filter[t + half] += rows[k, count] / rows[k, k] * Pulse(t - (k - Neighbors) * stepsPerSymbol);
        return filter;
    }

    /// Decodes a complete piece of audio in one go.
    public static string Decode(float[] audio, PskProfile? profile = null, int sampleRateHz = 44100, bool afc = true) =>
        new PskDecoder(profile, sampleRateHz, afc).Feed(audio);
}
