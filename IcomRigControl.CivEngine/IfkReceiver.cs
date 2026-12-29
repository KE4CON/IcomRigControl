using System.Text;

namespace IcomRigControl.CivEngine;

/// <summary>
/// DominoEX and THOR receiver. fldigi takes the strongest tone of each symbol and decodes the difference.
/// This weighs every pair of tones by how likely each was sent, so a tone that noise nearly hid still
/// counts for something, and does so at every quarter-tone step at once, taking the text from the step
/// that fits best. Only the distance between tones matters, so nothing has to be tuned exactly.
/// </summary>
public sealed class IfkReceiver : ITextModeReceiver
{
    private const int StepsPerBin = 4;      // a bin is one symbol rate wide
    private const int TonesEachWay = 4;
    private const int Slots = SymbolClock.Slots;
    private const int HoldBits = 40, HoldSymbols = 24;

    /// Measured with 10 minutes of white noise each.
    private static readonly FitLevels ThorLevels = new(0.28, 0.54, 0.45, Perfect: 2);
    private static readonly FitLevels DominoLevels = new(0.19, 0.38, 0.30, Perfect: 1);

    private readonly IfkProfile _p;
    private readonly RateConverter _converter;
    private readonly List<double> _input = new();
    private readonly ToneBank _tones;
    private readonly double[] _magnitudes;
    private readonly Lane[] _lanes;
    private readonly BestReading _output;
    private int _sample;
    private long _slot;

    public bool WeakSignals { get => _output.WeakSignals; set => _output.WeakSignals = value; }
    public bool IsCopying => _output.IsCopying;
    public double SignalToNoise => _output.Strength;
    public double OffsetHz => _lanes[_output.Best.Offset].OffsetHz;

    /// Interleaver, error correction and holding time together.
    internal static double DelaySeconds(IfkProfile p) => p.SymbolSeconds *
        (p.Coded ? 3 * p.InterleaveDepth + (MfskCode.Viterbi.Traceback + HoldBits) / 2.0 : HoldSymbols + 3);

    public IfkReceiver(IfkProfile profile, int sampleRate = 44100)
    {
        profile.Validate();
        _p = profile;
        _converter = new RateConverter(sampleRate, profile.BaseRate);
        int lanes = profile.Spread * StepsPerBin;
        int steps = (IfkProfile.Tones + 2 * TonesEachWay) * lanes;
        _tones = new ToneBank(profile.LowestToneHz - TonesEachWay * profile.ToneSpacingHz, profile.ToneSpacingHz / lanes,
            steps, profile.BaseRate, profile.SymbolLength);
        _magnitudes = new double[steps];
        _lanes = Enumerable.Range(0, lanes).Select(i => new Lane(profile, i, lanes)).ToArray();

        int bitSlots = profile.Coded ? Slots / 2 : Slots;
        _output = new BestReading(_lanes.Select(lane => lane.Reading).ToArray(), _lanes[0].Reading,
            profile.Coded ? ThorLevels : DominoLevels,
            holdSlots: profile.Coded ? HoldBits * bitSlots : HoldSymbols * Slots, bitSlots / 2);
    }

    public string Feed(ReadOnlySpan<float> audio)
    {
        var text = new StringBuilder();
        _converter.Process(audio, _input);
        int slotLength = _p.SymbolLength / Slots;
        foreach (double sample in _input)
        {
            _tones.Add(sample);
            if (++_sample < slotLength) continue;
            _sample = 0;
            _slot++;
            _tones.ReadMagnitudes(_magnitudes);
            foreach (Lane lane in _lanes) lane.Process(_magnitudes, _slot);
            if (_slot % Slots == 0) _output.Print(_slot, text);
        }
        _input.Clear();
        return text.ToString();
    }

    /// One tuning step within a tone.
    private sealed class Lane
    {
        private const int Nibbles = 16;
        private const double Silence = 1e-6; // rounding errors, not sound
        private const double Certainty = 0.9; // a little less than the noise alone allows, for fading

        private readonly IfkProfile _p;
        private readonly int _offset, _lanes;
        private readonly SymbolClock _clock = new();
        private readonly double[] _energy, _used = new double[TonesEachWay * 2 + 1], _nibbles = new double[Nibbles];
        private double[] _now, _before;
        private readonly MfskCode.Interleaver? _interleaver;
        private readonly float[] _soft = new float[4];

        public Reading Reading { get; }

        /// Where the 18 tones in use lie, from how much energy falls on each side.
        public double OffsetHz => (Array.IndexOf(_used, _used.Max()) - TonesEachWay + (double)_offset / _lanes) * _p.ToneSpacingHz;

        public Lane(IfkProfile profile, int offset, int lanes)
        {
            _p = profile;
            _offset = offset;
            _lanes = lanes;
            int tones = IfkProfile.Tones + 2 * TonesEachWay;
            _energy = new double[tones];
            _now = new double[tones];
            _before = new double[tones];
            if (profile.Coded) _interleaver = new MfskCode.Interleaver(4, profile.InterleaveDepth, receive: true);
            Reading = profile.Coded ? new CodedReading(offset) : new DominoReading(offset);
        }

        public void Process(double[] magnitudes, long slot)
        {
            double sum = 0, max = 0;
            for (int i = 0; i < _energy.Length; i++)
            {
                double m = magnitudes[_offset + i * _lanes];
                sum += m;
                max = Math.Max(max, m);
                _energy[i] = m * m;
            }
            if (_clock.Tick(slot, sum > Silence ? max / sum : 0)) Decide(max * max, sum > Silence, slot);
        }

        private void Decide(double strongest, bool anything, long slot)
        {
            // How likely each tone is the one sent, given the noise seen on all the others.
            (_now, _before) = (_before, _now);
            double noise = Math.Max((_energy.Sum() - strongest) / (_energy.Length - 1), 1e-9 * strongest + 1e-30), total = 0;
            for (int i = 0; i < _now.Length; i++) total += _now[i] = Math.Exp(Certainty * (_energy[i] - strongest) / noise);
            for (int i = 0; i < _now.Length; i++) _now[i] = anything ? _now[i] / total : 0;

            // The next tone is 2 to 17 up from the one before, wrapping around the 18.
            total = 0;
            for (int nibble = 0; nibble < Nibbles; nibble++)
            {
                double likely = 0;
                int up = nibble + 2, down = IfkProfile.Tones - up;
                for (int i = 0; i + up < _now.Length; i++) likely += _before[i] * _now[i + up];
                for (int i = down; i < _now.Length; i++) likely += _before[i] * _now[i - down];
                total += _nibbles[nibble] = likely;
            }
            for (int i = 0; i < Nibbles; i++) _nibbles[i] = total > 1e-12 ? _nibbles[i] / total : 1.0 / Nibbles;
            FollowRange();

            if (Reading is CodedReading coded)
            {
                Array.Clear(_soft);
                for (int nibble = 0; nibble < Nibbles; nibble++)
                    for (int bit = 0; bit < 4; bit++)
                        _soft[bit] += (float)((nibble >> 3 - bit & 1) != 0 ? _nibbles[nibble] : -_nibbles[nibble]);
                _interleaver!.Process(_soft);
                for (int bit = 0; bit < 4; bit++) coded.Add(_soft[bit], completesPair: bit % 2 != 0, slot);
            }
            else ((DominoReading)Reading).Add(_nibbles, slot);
        }

        private void FollowRange()
        {
            for (int first = 0; first < _used.Length; first++)
            {
                double inside = 0;
                for (int i = 0; i < IfkProfile.Tones; i++) inside += _now[first + i];
                _used[first] += (inside - _used[first]) / 64;
            }
        }
    }

    /// DominoEX without error correction: nibbles straight to characters.
    private sealed class DominoReading(int offset) : Reading(offset)
    {
        private const double ScoreSymbols = 20;
        private const int LongestCode = 3;
        private int _code, _length = LongestCode + 1;
        private double _fit;

        public void Add(double[] nibbles, long slot)
        {
            double best = nibbles.Max();
            int nibble = Array.IndexOf(nibbles, best);
            Score += (best - Score) / ScoreSymbols;
            if (nibble < 8) // the start of a character ends the one before
            {
                if (_length <= LongestCode && DominoVaricode.Decode(_code) is { } c) Characters.Enqueue((slot, c, _fit / _length, Score));
                (_code, _length, _fit) = (0, 0, 0);
            }
            _code = (_code << 4 | nibble) & 0xFFFF;
            _length++;
            _fit += best;
        }
    }
}
