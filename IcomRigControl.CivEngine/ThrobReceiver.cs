using System.Text;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Throb and ThrobX receiver. Every pair of tones is weighed against the noise on the others, at every
/// quarter-step of tuning up to two tones off, and the text is taken from the step that fits best. One tone
/// too high or low still reads as characters, just unlikely ones, so the fit also counts how usual the
/// characters are. fldigi leaves that part of the tuning to the operator.
/// </summary>
public sealed class ThrobReceiver : ITextModeReceiver
{
    private const int StepsPerBin = 4;      // a bin is one symbol rate wide
    private const int TonesEachWay = 2;
    private const int Slots = SymbolClock.Slots;
    private const int HoldSymbols = 16;

    /// Matches the tone filter to the rise and fall of the symbols (1 = a full raised cosine).
    private const double SoftEdges = 0.45, FullyRounded = 1;

    /// Measured with 10 minutes of white noise each.
    private static readonly FitLevels ThrobLevels = new(0.40, 0.56, 0.50, Perfect: 0.95), ThrobXLevels = new(0.33, 0.51, 0.43, Perfect: 0.95);

    private readonly ThrobProfile _p;
    private readonly RateConverter _converter;
    private readonly List<double> _input = new();
    private readonly ToneBank _tones;
    private readonly double[] _energies;
    private readonly Lane[] _lanes;
    private readonly BestReading _output;
    private readonly double _stepHz;
    private int _sample;
    private long _slot;

    public bool WeakSignals { get => _output.WeakSignals; set => _output.WeakSignals = value; }
    public bool IsCopying => _output.IsCopying;
    public double SignalToNoise => _output.Strength;
    public double OffsetHz => _output.Best.Offset * _stepHz - TonesEachWay * _p.ToneSpacingHz;

    internal static double DelaySeconds(ThrobProfile p) => (HoldSymbols + 1) * p.SymbolSeconds;

    public ThrobReceiver(ThrobProfile profile, int sampleRate = 44100)
    {
        profile.Validate();
        _p = profile;
        _converter = new RateConverter(sampleRate, ThrobProfile.BaseRate);
        int perTone = (int)Math.Round(profile.ToneSpacingHz * profile.SymbolSeconds * StepsPerBin);
        _stepHz = profile.ToneSpacingHz / perTone;
        int guard = (int)Math.Round(1 / profile.SymbolSeconds / _stepHz); // one bin, for the tone filter
        int steps = (profile.Tones - 1 + 2 * TonesEachWay) * perTone + 1;
        _tones = new ToneBank(profile.LowestToneHz - TonesEachWay * profile.ToneSpacingHz - guard * _stepHz, _stepHz,
            steps + 2 * guard, ThrobProfile.BaseRate, profile.SymbolLength, guard, profile.Rounded ? FullyRounded : SoftEdges);
        _energies = new double[steps + 2 * guard];
        _lanes = Enumerable.Range(0, 2 * TonesEachWay * perTone + 1)
            .Select(i => new Lane(profile, i, guard + i % perTone, perTone, i / perTone)).ToArray();
        _output = new BestReading(_lanes, _lanes[_lanes.Length / 2], profile.Extended ? ThrobXLevels : ThrobLevels, HoldSymbols * Slots, Slots / 4, switchAt: 0.03);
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
            _tones.ReadMagnitudes(_energies);
            for (int i = 0; i < _energies.Length; i++) _energies[i] *= _energies[i];
            foreach (Lane lane in _lanes) lane.Process(_energies, _slot);
            if (_slot % Slots == 0) _output.Print(_slot, text);
        }
        _input.Clear();
        return text.ToString();
    }

    /// One tuning step.
    private sealed class Lane(ThrobProfile p, int offset, int start, int perTone, int firstTone) : Reading(offset)
    {
        private const double Silence = 1e-12; // rounding errors, not sound
        private const double Certainty = 0.9; // a little less than the noise alone allows, for fading
        private const double ScoreSymbols = 12, RankSymbols = 60;
        private const double LevelSlots = 2 * Slots;

        private readonly SymbolClock _clock = new();
        private readonly double[] _near = new double[p.Tones + 2 * TonesEachWay];
        private double _rank, _level;
        private bool _shifted, _afterSpace = true;

        /// Falls slowly, so the end of a message is still read where the rest of it was.
        public override double Rank => _rank;

        public void Process(double[] energies, long slot)
        {
            // All the tones around, the ones in use and the ones to either side.
            double sum = 0, first = 0, second = 0;
            for (int i = 0; i < _near.Length; i++)
            {
                int at = start + i * perTone;
                double e = _near[i] = at < energies.Length ? energies[at] : 0;
                sum += e;
                if (e > first) (first, second) = (e, first);
                else if (e > second) second = e;
            }
            // The tones are loudest and purest exactly on a symbol. Loudness alone shows the beat of the
            // idles, which are all alike.
            _level += (sum - _level) / LevelSlots;
            double beat = sum > Silence ? (first + second) / sum * Math.Min(2, (first + second) / _level) : 0;
            if (!_clock.Tick(slot, beat)) return;
            if (sum <= Silence) { ScoreUp(0); return; }
            Decide(Math.Max((sum - first - second) / (_near.Length - 2), 1e-9 * first), slot);
        }

        /// Weighs every symbol that could have been sent. Two tones share what one alone gets, half each.
        private void Decide(double noise, long slot)
        {
            double best = double.MinValue;
            (int, int) pair = default;
            Span<double> fits = stackalloc double[p.Tones * p.Tones];
            int count = 0;
            for (int a = 0; a < p.Tones; a++)
                for (int b = p.Extended ? a + 1 : a; b < p.Tones; b++)
                {
                    double ea = _near[firstTone + a], eb = _near[firstTone + b];
                    double fit = Certainty * (a == b ? ea : (ea + eb) / 2 + Math.Sqrt(ea * eb)) / noise;
                    fits[count++] = fit;
                    if (fit > best) (best, pair) = (fit, (a, b));
                }
            double total = 0;
            foreach (double fit in fits[..count]) total += Math.Exp(fit - best);
            Read(pair, 1 / total, slot);
        }

        private void ScoreUp(double fit)
        {
            Score += (fit - Score) / ScoreSymbols;
            _rank = Math.Max(Score, _rank * (1 - 1 / RankSymbols));
        }

        private void Read((int, int) pair, double certainty, long slot)
        {
            char c = '\0';
            if (p.Extended)
            {
                // Idle and space sound the same, so only the first after a character is a space.
                bool pause = pair == ThrobCode.FirstIdleX || pair == ThrobCode.SecondIdleX;
                if (!pause) ThrobCode.X.TryGetValue(pair, out c);
                else if (!_afterSpace) c = ' ';
                _afterSpace = pause;
            }
            else if (_shifted) ThrobCode.AfterShift.TryGetValue(pair, out c);
            else ThrobCode.Plain.TryGetValue(pair, out c);
            _shifted = !p.Extended && !_shifted && pair == ThrobCode.Shift;

            ScoreUp(certainty * ThrobCode.Usual(c));
            if (c != '\0') Characters.Enqueue((slot, (byte)c, certainty, Score));
        }
    }
}
