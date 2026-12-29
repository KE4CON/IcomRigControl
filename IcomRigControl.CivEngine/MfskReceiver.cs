using System.Text;

namespace IcomRigControl.CivEngine;

/// <summary>
/// MFSK receiver. The tone detection and soft decisions follow fldigi (mfsk.cxx, softdecode); the search
/// is our own. MFSK needs tuning to a fraction of a tone, about 4 Hz for MFSK16, so this decodes at every
/// quarter-tone step within a few tones of the center at once and takes the text from the step where the
/// error correction fits best. Characters are held back until that fit has been judged, so the start of a
/// message is not lost and noise before it is not printed.
/// </summary>
public sealed class MfskReceiver : ITextModeReceiver
{
    private const int StepsPerTone = 4;
    private const int TonesEachWay = 4;
    private const int Slots = 32;           // looks per symbol
    private const double ScoreBits = 32;    // averaging time of the fit
    private const int HoldBits = 40;        // characters wait this long for it
    private const double FullScore = 2;     // a perfect signal

    /// What the fit reads on plain noise, and the lowest fit at which text is shown (quiet, and with the
    /// last bit of reach). Fewer tones fit noise better. Measured with 10 minutes of white noise each.
    private static (double Noise, double Normal, double Weak) Levels(int bitsPerSymbol) => bitsPerSymbol switch
    {
        3 => (0.58, 0.76, 0.68),
        4 => (0.33, 0.45, 0.40),
        _ => (0.20, 0.27, 0.235),
    };

    private readonly MfskProfile _p;
    private readonly RateConverter _converter;
    private readonly List<double> _input = new();

    // The strength of every quarter-tone step over the last symbol, kept up to date sample by sample
    private readonly double[] _re, _im, _cos, _sin, _cosEnd, _sinEnd, _magnitudes, _last;
    private int _lastNext, _sample;
    private long _slot;

    private readonly Lane[] _lanes;
    private readonly long _bitSlots;        // time of one text bit, in slots
    private readonly (double Noise, double Normal, double Weak) _levels;
    private Decoder _best;
    private long _printedUpTo, _skipUpTo;
    private bool _afterReturn, _atLineStart = true;

    public bool WeakSignals { get; set; }
    public bool IsCopying => _best.Score >= Squelch;
    public double SignalToNoise => 10 * Math.Max(0, _best.Score - _levels.Noise) / (FullScore - _levels.Noise);
    public double OffsetHz => (double)(_best.Lane.Offset - TonesEachWay * StepsPerTone) / StepsPerTone * _p.ToneSpacingHz;
    private double Squelch => WeakSignals ? _levels.Weak : _levels.Normal;

    /// Interleaver, error correction and holding time together.
    internal static double DelaySeconds(MfskProfile p) =>
        (p.BitsPerSymbol - 1) * p.InterleaveDepth * p.SymbolSeconds + (MfskCode.Viterbi.Traceback + HoldBits) / p.BitsPerSecond;

    public MfskReceiver(MfskProfile profile, int sampleRate = 44100)
    {
        profile.Validate();
        _p = profile;
        _levels = Levels(profile.BitsPerSymbol);
        _converter = new RateConverter(sampleRate, profile.BaseRate);
        _bitSlots = Math.Max(1, (long)(Slots / (profile.BitsPerSecond * profile.SymbolSeconds)));

        int steps = (profile.Tones - 1 + 2 * TonesEachWay) * StepsPerTone + 1;
        _re = new double[steps];
        _im = new double[steps];
        _cos = new double[steps];
        _sin = new double[steps];
        _cosEnd = new double[steps];
        _sinEnd = new double[steps];
        _magnitudes = new double[steps];
        _last = new double[profile.SymbolLength];
        double lowest = profile.CenterHz - profile.WidthHz / 2 - TonesEachWay * profile.ToneSpacingHz;
        for (int i = 0; i < steps; i++)
        {
            double turn = 2 * Math.PI * (lowest + i * profile.ToneSpacingHz / StepsPerTone) / profile.BaseRate;
            (_sin[i], _cos[i]) = Math.SinCos(turn);
            (_sinEnd[i], _cosEnd[i]) = Math.SinCos(turn * profile.SymbolLength);
        }

        _lanes = Enumerable.Range(0, 2 * TonesEachWay * StepsPerTone + 1).Select(i => new Lane(profile, i)).ToArray();
        _best = _lanes[TonesEachWay * StepsPerTone].Decoders[0];
    }

    public string Feed(ReadOnlySpan<float> audio)
    {
        var text = new StringBuilder();
        _converter.Process(audio, _input);
        int slotLength = _p.SymbolLength / Slots;
        foreach (double sample in _input)
        {
            AddSample(sample);
            if (++_sample < slotLength) continue;
            _sample = 0;
            _slot++;
            for (int i = 0; i < _magnitudes.Length; i++) _magnitudes[i] = Math.Sqrt(_re[i] * _re[i] + _im[i] * _im[i]);
            foreach (Lane lane in _lanes) lane.Process(_magnitudes, _slot);
            if (_slot % Slots == 0) Print(text);
        }
        _input.Clear();
        return text.ToString();
    }

    private void AddSample(double sample)
    {
        double oldest = _last[_lastNext];
        _last[_lastNext] = sample;
        _lastNext = (_lastNext + 1) % _last.Length;
        for (int i = 0; i < _re.Length; i++)
        {
            double re = _re[i] * _cos[i] - _im[i] * _sin[i] + sample - oldest * _cosEnd[i];
            _im[i] = _re[i] * _sin[i] + _im[i] * _cos[i] - oldest * _sinEnd[i];
            _re[i] = re;
        }
    }

    private void Print(StringBuilder text)
    {
        Decoder top = _lanes.SelectMany(lane => lane.Decoders).MaxBy(d => d.Score)!;
        if (top.Score > _best.Score + (_levels.Normal - _levels.Noise) / 2)
        {
            _best = top;
            _skipUpTo = _printedUpTo + 2 * _bitSlots; // what the other step already printed
        }

        long due = _slot - HoldBits * _bitSlots;
        while (_best.Characters.TryPeek(out var next) && next.Slot <= due)
        {
            _best.Characters.Dequeue();
            if (!IsCopying || next.Fit < LowestFit || next.Slot <= _skipUpTo) continue;
            _printedUpTo = next.Slot;
            Append(next.Character, text);
        }
        foreach (Lane lane in _lanes)
            foreach (Decoder decoder in lane.Decoders)
                while (decoder.Characters.TryPeek(out var old) && old.Slot <= due) decoder.Characters.Dequeue();
    }

    /// Noise just before or after a strong signal fits far worse than the signal does; a weak signal and
    /// noise are too alike to tell apart this way, so there nothing is dropped.
    private double LowestFit => _levels.Noise + 0.25 * (_best.Score - _levels.Noise) - 0.08;

    /// Each message starts and ends with returns; only one of them moves to a new line.
    private void Append(byte c, StringBuilder text)
    {
        bool newLine = c == '\r' ? !_atLineStart : c == '\n' && !_afterReturn;
        _afterReturn = c == '\r';
        if (newLine) { text.Append('\n'); _atLineStart = true; }
        else if (c is >= 32 and not 127 or (byte)'\b') { text.Append((char)c); _atLineStart = false; }
    }

    /// One tuning step: finds where each symbol starts and turns tones into soft bits.
    private sealed class Lane
    {
        private const double TimingSymbols = 24;
        private const int SteadyCarrier = 6; // the same tone more often than this is not text

        private readonly MfskProfile _p;
        private readonly MfskCode.Interleaver _interleaver;
        private readonly double[] _tones;
        private readonly float[] _soft;
        private readonly int[] _repeats;
        private double _timingCos, _timingSin;
        private long _nextSymbol = Slots;
        private bool _odd;

        public int Offset { get; }

        /// One decoder, or two where a symbol holds an odd number of bits and either pairing is possible.
        public Decoder[] Decoders { get; }

        public Lane(MfskProfile profile, int offset)
        {
            _p = profile;
            Offset = offset;
            _interleaver = new MfskCode.Interleaver(profile.BitsPerSymbol, profile.InterleaveDepth, receive: true);
            _tones = new double[profile.Tones];
            _soft = new float[profile.BitsPerSymbol];
            _repeats = new int[profile.Tones];
            Decoders = profile.BitsPerSymbol % 2 == 0 ? [new(this)] : [new(this), new(this)];
        }

        public void Process(double[] magnitudes, long slot)
        {
            double sum = 0, max = 0;
            int strongest = 0;
            for (int i = 0; i < _tones.Length; i++)
            {
                double m = _tones[i] = magnitudes[Offset + i * StepsPerTone];
                sum += m;
                if (m > max) { max = m; strongest = i; }
            }

            // Exactly on a symbol one tone holds all the energy; in between, two share it.
            double purity = sum > 1e-9 ? max / sum : 0;
            (double sin, double cos) = Math.SinCos(2 * Math.PI * (slot % Slots) / Slots);
            const double weight = 1 / (TimingSymbols * Slots);
            _timingCos += weight * (purity * cos - _timingCos);
            _timingSin += weight * (purity * sin - _timingSin);

            if (slot < _nextSymbol) return;
            Decide(sum, strongest, slot);
            int start = (int)Math.Round(Math.Atan2(_timingSin, _timingCos) / (2 * Math.PI) * Slots);
            int shift = (int)(((start - slot) % Slots + Slots + Slots / 2) % Slots) - Slots / 2;
            _nextSymbol = slot + Slots + shift;
        }

        private void Decide(double sum, int strongest, long slot)
        {
            for (int i = 1; i < _repeats.Length; i++) // tone 0 is the idle tone and may repeat
                _repeats[i] = Math.Clamp(_repeats[i] + (i == strongest ? 1 : -1), 0, SteadyCarrier + 1);

            Array.Clear(_soft);
            double average = sum / _tones.Length;
            for (int tone = 0; tone < _tones.Length; tone++)
            {
                double m = _repeats[tone] > SteadyCarrier ? average : tone == strongest ? 2 * _tones[tone] : _tones[tone];
                int value = MfskCode.ValueOf(tone);
                for (int bit = 0; bit < _soft.Length; bit++)
                    _soft[bit] += (float)((value >> _soft.Length - 1 - bit & 1) != 0 ? m : -m);
            }
            for (int bit = 0; bit < _soft.Length; bit++)
                _soft[bit] = sum > 1e-9 ? (float)Math.Clamp(_soft[bit] / sum, -1, 1) : 0;

            _interleaver.Process(_soft);
            foreach (float bit in _soft)
            {
                _odd = !_odd;
                // With two decoders, each takes every bit but starts its pairs on a different one.
                Decoders[0].Add(bit, !_odd, slot);
                if (Decoders.Length == 2) Decoders[1].Add(bit, _odd, slot);
            }
        }
    }

    /// Error correction and character code for one way of pairing the bits.
    private sealed class Decoder(Lane lane)
    {
        private readonly MfskCode.Viterbi _viterbi = new();
        private readonly double[] _fits = new double[MfskCode.Viterbi.Traceback]; // the last ones, a short average
        private int _fitNext;
        private float _previous;
        private int _bits = 1;
        private double _fit;

        public Lane Lane => lane;
        public double Score { get; private set; }
        public Queue<(long Slot, byte Character, double Fit)> Characters { get; } = new();

        public void Add(float bit, bool completesPair, long slot)
        {
            if (completesPair)
            {
                int text = _viterbi.Decode(_previous, bit, out float agreement);
                Score += (agreement - Score) / ScoreBits;
                double fitThen = _fits[_fitNext]; // when this text bit was received
                _fits[_fitNext] = _fit += (agreement - _fit) / 8;
                _fitNext = (_fitNext + 1) % _fits.Length;
                _bits = _bits << 1 | text;
                if ((_bits & 7) == 1) // 00 ends a character, 1 starts the next
                {
                    if (MfskVaricode.Decode(_bits >> 1) is { } c) Characters.Enqueue((slot, c, fitThen));
                    _bits = 1;
                }
                else if (_bits > 1 << 20) _bits = 1 << 19; // idle: no character is this long
            }
            _previous = bit;
        }
    }
}
