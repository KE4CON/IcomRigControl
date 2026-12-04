using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Streaming PSK31 (differential BPSK) decoder: turns audio into text. The chain is
/// the receive mirror of PskModulator —
///   1. an NCO downconverts the audio sub-carrier to complex baseband (I/Q);
///   2. a one-symbol boxcar low-pass acts as a matched-ish filter, giving one complex
///      value per input sample whose magnitude is large at a held symbol and dips
///      toward zero at a phase reversal;
///   3. a Gardner timing-error detector locks a symbol clock to that envelope (the
///      continuous idle reversals give it a strong pattern to lock onto) and samples
///      one complex value per symbol;
///   4. differential detection — Re(z[n] * conj(z[n-1])) &gt; 0 means "no phase change"
///      (a '1' bit), &lt; 0 means "reversal" (a '0' bit) — which is immune to a constant
///      phase offset, so the receiver doesn't need absolute carrier phase;
///   5. a gentle AFC nudges the NCO frequency to cancel residual carrier offset
///      (estimated from the squared differential, which removes the data modulation);
///   6. the bit stream is turned back into characters by watching for the "00"
///      Varicode delimiter (PskVaricode).
///
/// Stateful and streaming: feed it audio as it arrives; it keeps the unprocessed tail
/// and its loops' state between calls. See CLAUDE.md PSK31.
/// </summary>
public sealed class PskDecoder
{
    private readonly int _sampleRate;
    private readonly double _spb;          // samples per symbol (fractional)
    private readonly double _centerHz;
    private readonly bool _afc;
    private readonly double _afcLimitHz;
    /// FLL loop gain on the smoothed carrier-error estimate.
    public double AfcGain { get; set; } = 0.05;

    /// Current AFC-estimated carrier offset from the nominal center, in Hz (for a
    /// live tuning hint).
    public double CarrierOffsetHz => (_w - 2 * Math.PI * _centerHz / _sampleRate) * _sampleRate / (2 * Math.PI);

    // NCO (carrier) state.
    private double _ncoPhase;
    private double _w;                     // current carrier angular freq (rad/sample); AFC adjusts it

    // Boxcar matched filter (running complex sum over M samples).
    private readonly int _m;
    private readonly Complex[] _ring;
    private int _ringPos;
    private Complex _sum;
    private long _filled;

    // Filtered baseband buffer, absolute-indexed from _bufBase, for fractional sampling.
    private readonly List<Complex> _buf = new();
    private long _bufBase;                 // absolute index of _buf[0]
    private long _k;                       // absolute input-sample counter (post-filter)

    // Symbol timing.
    private double _symPos;                // absolute position (in filtered samples) of the next symbol center
    private bool _timingInit;
    private readonly double _timingGain;

    // Differential detection.
    private Complex _prevSym;
    private bool _havePrev;
    private double _freqErrAvg;            // smoothed AFC error (rad/symbol)

    // Varicode assembly.
    private char? _pendingBit;             // one-bit lookahead for the "00" delimiter
    private readonly StringBuilder _current = new();

    public PskDecoder(PskProfile? profile = null, int sampleRateHz = 44100,
                      bool afc = true, double afcLimitHz = 20.0, double timingGain = 0.02)
    {
        var p = profile ?? PskProfile.Bpsk31;
        _sampleRate = sampleRateHz;
        _spb = sampleRateHz / p.BaudRate;
        _centerHz = p.CenterFrequencyHz;
        _afc = afc;
        _afcLimitHz = afcLimitHz;
        _timingGain = timingGain;

        _w = 2 * Math.PI * _centerHz / sampleRateHz;
        _m = Math.Max(1, (int)Math.Round(_spb));
        _ring = new Complex[_m];
    }

    /// Feeds a chunk of float audio (-1..1). Returns any newly decoded text.
    public string Feed(float[] samples)
    {
        var outText = new StringBuilder();

        foreach (float s in samples)
        {
            // 1. Downconvert to complex baseband with the NCO.
            var z = new Complex(s * Math.Cos(_ncoPhase), -s * Math.Sin(_ncoPhase));
            _ncoPhase += _w;
            if (_ncoPhase > Math.PI) _ncoPhase -= 2 * Math.PI;
            else if (_ncoPhase < -Math.PI) _ncoPhase += 2 * Math.PI;

            // 2. Boxcar low-pass (running complex sum over one symbol).
            _sum += z - _ring[_ringPos];
            _ring[_ringPos] = z;
            _ringPos = (_ringPos + 1) % _m;
            if (_filled < _m) _filled++;
            Complex fy = _sum / _m;

            _buf.Add(fy);
            _k++;

            // Don't start timing until the filter is primed.
            if (_filled < _m) { TrimBuffer(); continue; }
            if (!_timingInit)
            {
                _symPos = (_k - 1) + _spb; // first center ~one symbol in; the loop refines it
                _timingInit = true;
            }

            // 3. When enough filtered samples exist past the next symbol center, sample it.
            while (_timingInit && _symPos + 1 < _k)
            {
                ProcessSymbol(outText);
                // Advance by one symbol; timing correction applied inside ProcessSymbol.
            }

            TrimBuffer();
        }

        return outText.ToString();
    }

    private void ProcessSymbol(StringBuilder outText)
    {
        // Gardner timing error needs the center, the previous center, and the midpoint
        // between them. All are at or before _symPos, which we've buffered.
        Complex center = SampleAt(_symPos);
        Complex prev = SampleAt(_symPos - _spb);
        Complex mid = SampleAt(_symPos - _spb * 0.5);

        // Gardner TED (works without carrier lock): pulls the midpoint onto the symbol
        // transition. Normalized by energy so the loop gain is signal-level independent.
        double e = (mid.Real * (center.Real - prev.Real)) + (mid.Imaginary * (center.Imaginary - prev.Imaginary));
        double norm = center.Magnitude * center.Magnitude + prev.Magnitude * prev.Magnitude + 1e-9;
        e /= norm;
        double adjust = _timingGain * e;
        if (adjust > 0.3 * _spb) adjust = 0.3 * _spb;
        else if (adjust < -0.3 * _spb) adjust = -0.3 * _spb;

        // 4. Differential detection against the previous symbol center.
        if (_havePrev)
        {
            Complex diff = center * Complex.Conjugate(_prevSym);
            char bit = diff.Real > 0 ? '1' : '0';
            PushBit(bit, outText);

            // 5. AFC: the squared differential removes the +/-180 data flips, leaving
            // twice the residual carrier rotation per symbol. Steer the NCO to null it.
            if (_afc)
            {
                // Squaring removes the +/-180 data flips; atan2 of the result is twice
                // the residual carrier rotation per symbol. Unambiguous only within
                // +/-pi (i.e. +/-1/4 cycle/symbol of offset, ~7.8 Hz at 31.25 baud) —
                // beyond that it aliases, which is the real pull-in limit of this method.
                Complex sq = diff * diff;
                double residual = 0.5 * Math.Atan2(sq.Imaginary, sq.Real); // rad/symbol
                _freqErrAvg += 0.1 * (residual - _freqErrAvg);
                _w += AfcGain * _freqErrAvg / _spb;
                double wCenter = 2 * Math.PI * _centerHz / _sampleRate;
                double wLimit = 2 * Math.PI * _afcLimitHz / _sampleRate;
                if (_w > wCenter + wLimit) _w = wCenter + wLimit;
                else if (_w < wCenter - wLimit) _w = wCenter - wLimit;
            }
        }
        _prevSym = center;
        _havePrev = true;

        _symPos += _spb - adjust;
    }

    // Linear interpolation of the filtered buffer at a fractional absolute position.
    private Complex SampleAt(double pos)
    {
        long i0 = (long)Math.Floor(pos);
        double frac = pos - i0;
        int a = (int)(i0 - _bufBase);
        if (a < 0) { a = 0; frac = 0; }
        if (a >= _buf.Count) a = _buf.Count - 1;
        int b = a + 1 < _buf.Count ? a + 1 : a;
        return _buf[a] * (1 - frac) + _buf[b] * frac;
    }

    // Drop filtered samples no loop will need again (anything well before the last
    // symbol center we still interpolate around).
    private void TrimBuffer()
    {
        long keepFrom = (long)Math.Floor(_symPos - 2 * _spb);
        long drop = keepFrom - _bufBase;
        if (drop > 256)
        {
            _buf.RemoveRange(0, (int)drop);
            _bufBase += drop;
        }
    }

    // Varicode re-assembly with one-bit lookahead: a "00" ends the current character.
    private void PushBit(char bit, StringBuilder outText)
    {
        if (_pendingBit == '0' && bit == '0')
        {
            // Delimiter reached: _current holds exactly the character's code bits.
            if (_current.Length > 0)
            {
                char? c = PskVaricode.Decode(_current.ToString());
                if (c is { } ch && ch != '\0') outText.Append(NormalizeChar(ch));
                _current.Clear();
            }
            _pendingBit = null; // consume both delimiter zeros
            return;
        }
        if (_pendingBit is { } pb) _current.Append(pb); // commit the earlier bit (it wasn't a delimiter)
        _pendingBit = bit;

        // Guard against runaway on noise: a valid varicode never exceeds 12 bits.
        if (_current.Length > 16) { _current.Clear(); _pendingBit = null; }
    }

    private static string NormalizeChar(char ch)
    {
        if (ch == '\r') return "";       // fold CR/LF to a single newline on LF
        if (ch == '\n') return "\n";
        if (char.IsControl(ch)) return ""; // drop other control codes
        return ch.ToString();
    }

    /// One-shot decode of a complete buffer — the offline form used by the
    /// modulate-&gt;decode round-trip test.
    public static string Decode(float[] audio, PskProfile? profile = null, int sampleRateHz = 44100,
                                bool afc = true)
    {
        var d = new PskDecoder(profile, sampleRateHz, afc);
        return d.Feed(audio);
    }
}
