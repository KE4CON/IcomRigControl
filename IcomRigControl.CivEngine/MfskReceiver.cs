using System.Text;

namespace IcomRigControl.CivEngine;

/// <summary>
/// MFSK receiver. The tone detection and soft decisions follow fldigi (mfsk.cxx, softdecode); the search
/// is our own. MFSK needs tuning to a fraction of a tone, about 4 Hz for MFSK16, so this decodes at every
/// quarter-tone step within a few tones of the center at once and takes the text from the step where the
/// error correction fits best.
/// </summary>
public sealed class MfskReceiver : ITextModeReceiver
{
    private const int StepsPerTone = 4;
    private const int TonesEachWay = 4;
    private const int Slots = SymbolClock.Slots;
    private const int HoldBits = 40;

    /// Fewer tones fit noise better. Measured with 10 minutes of white noise each.
    private static FitLevels Levels(int bitsPerSymbol) => bitsPerSymbol switch
    {
        3 => new(0.58, 0.76, 0.68, Perfect: 2),
        4 => new(0.33, 0.45, 0.40, Perfect: 2),
        _ => new(0.20, 0.27, 0.235, Perfect: 2),
    };

    private readonly MfskProfile _p;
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
    public double OffsetHz => (double)(_output.Best.Offset - TonesEachWay * StepsPerTone) / StepsPerTone * _p.ToneSpacingHz;

    /// Interleaver, error correction and holding time together.
    internal static double DelaySeconds(MfskProfile p) =>
        (p.BitsPerSymbol - 1) * p.InterleaveDepth * p.SymbolSeconds + (MfskCode.Viterbi.Traceback + HoldBits) / p.BitsPerSecond;

    public MfskReceiver(MfskProfile profile, int sampleRate = 44100)
    {
        profile.Validate();
        _p = profile;
        _converter = new RateConverter(sampleRate, profile.BaseRate);
        int steps = (profile.Tones - 1 + 2 * TonesEachWay) * StepsPerTone + 1;
        _tones = new ToneBank(profile.CenterHz - profile.WidthHz / 2 - TonesEachWay * profile.ToneSpacingHz,
            profile.ToneSpacingHz / StepsPerTone, steps, profile.BaseRate, profile.SymbolLength);
        _magnitudes = new double[steps];
        _lanes = Enumerable.Range(0, 2 * TonesEachWay * StepsPerTone + 1).Select(i => new Lane(profile, i)).ToArray();

        long bitSlots = Math.Max(1, (long)(Slots / (profile.BitsPerSecond * profile.SymbolSeconds)));
        _output = new BestReading(_lanes.SelectMany(lane => lane.Decoders).ToArray(),
            _lanes[TonesEachWay * StepsPerTone].Decoders[0], Levels(profile.BitsPerSymbol), HoldBits * bitSlots, bitSlots);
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

    /// One tuning step: finds where each symbol starts and turns tones into soft bits.
    private sealed class Lane
    {
        private const int SteadyCarrier = 6; // the same tone more often than this is not text

        private readonly int _offset;
        private readonly SymbolClock _clock = new();
        private readonly MfskCode.Interleaver _interleaver;
        private readonly double[] _tones;
        private readonly float[] _soft;
        private readonly int[] _repeats;
        private bool _odd;

        /// One decoder, or two where a symbol holds an odd number of bits and either pairing is possible.
        public CodedReading[] Decoders { get; }

        public Lane(MfskProfile profile, int offset)
        {
            _offset = offset;
            _interleaver = new MfskCode.Interleaver(profile.BitsPerSymbol, profile.InterleaveDepth, receive: true);
            _tones = new double[profile.Tones];
            _soft = new float[profile.BitsPerSymbol];
            _repeats = new int[profile.Tones];
            Decoders = profile.BitsPerSymbol % 2 == 0 ? [new(offset)] : [new(offset), new(offset)];
        }

        public void Process(double[] magnitudes, long slot)
        {
            double sum = 0, max = 0;
            int strongest = 0;
            for (int i = 0; i < _tones.Length; i++)
            {
                double m = _tones[i] = magnitudes[_offset + i * StepsPerTone];
                sum += m;
                if (m > max) { max = m; strongest = i; }
            }
            if (_clock.Tick(slot, sum > 1e-9 ? max / sum : 0)) Decide(sum, strongest, slot);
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
}
