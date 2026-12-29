using System.Text;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Olivia / Contestia receiver. Follows fldigi's receiver (pj_mfsk.h) step by step: it levels the
/// spectrum and trims steady carriers, measures every tone twice per symbol, and decodes at every
/// possible block start and at every tuning error up to eight half-tone steps either way, all at once.
/// The combination whose signal, averaged over about four blocks, is strongest gives the text, so
/// there is nothing to lock by hand. Text therefore comes out several blocks after it was sent.
/// </summary>
public sealed class OliviaReceiver : ITextModeReceiver
{
    private const int SlicesPerSymbol = 2;
    private const int TuningSteps = 8;          // each way
    private const int IntegrationBlocks = 4;
    private const double AbsurdRatio = 100;     // seen only in silence
    private const byte Escape = 127;

    private readonly OliviaProfile _p;
    private readonly RateConverter _converter;
    private readonly SpectrumLeveler _leveler;
    private readonly List<double> _input = new();

    // Tone measurement
    private readonly Fft _fft;
    private readonly double[] _tap, _window, _re, _im;
    private readonly int _margin;

    // One decoder for each slice and tuning step: a ring of soft bits holding one block
    private readonly int _offsets, _phases;
    private readonly double[][] _history;
    private readonly int[] _oldest;
    private readonly double[] _work;

    // For each block start and tuning step: averaged signal and noise, and the last few decoded blocks
    private readonly Average[,] _signal, _noise;
    private readonly byte[,,][] _decoded;
    private readonly int[] _decodedNext;

    private int _phase, _bestPhase, _bestOffset;
    private double _bestSignal;
    private bool _escaped, _afterReturn;

    public OliviaReceiver(OliviaProfile profile, int sampleRate = 44100)
    {
        profile.Validate();
        _p = profile;
        _converter = new RateConverter(sampleRate, OliviaProfile.BaseRate);
        _leveler = new SpectrumLeveler(16 * profile.SymbolLength);

        int n = profile.SymbolLength;
        _fft = new Fft(n);
        _tap = new double[n];
        _re = new double[n];
        _im = new double[n];
        _window = new double[n];
        for (int i = 0; i < n; i++) _window[i] = 1 - Math.Cos(2 * Math.PI * i / n);

        _margin = Math.Min(TuningSteps, profile.FirstCarrierBin);
        _offsets = 2 * _margin + 1;
        _phases = SlicesPerSymbol * profile.SymbolsPerBlock;
        _history = new double[SlicesPerSymbol * _offsets][];
        for (int i = 0; i < _history.Length; i++) _history[i] = new double[profile.SymbolsPerBlock * profile.BitsPerSymbol];
        _oldest = new int[_history.Length];
        _work = new double[profile.SymbolsPerBlock];
        _signal = new Average[_phases, _offsets];
        _noise = new Average[_phases, _offsets];
        _decoded = new byte[_phases, IntegrationBlocks, _offsets][];
        _decodedNext = new int[_phases];
    }

    /// Lets plain noise print a stray character now and then, for the last bit of reach. fldigi's floor.
    public const double WeakSignalSquelch = 3.0;

    /// Quiet on noise. Measured with 10 minutes of white noise in seven settings: 0 to 2 stray
    /// characters, against 164 to 1587 at 3.0, for a barely measurable loss of weak copy.
    public const double NormalSquelch = 3.5;

    /// The lowest signal to noise at which text is shown. May be changed while receiving.
    public double Squelch { get; set; } = NormalSquelch;

    public bool WeakSignals
    {
        get => Squelch < NormalSquelch;
        set => Squelch = value ? WeakSignalSquelch : NormalSquelch;
    }

    /// Signal to noise of the best block, on the same scale as <see cref="Squelch"/>.
    public double SignalToNoise { get; private set; }

    /// True while a signal is being copied.
    public bool IsCopying => SignalToNoise >= Squelch;

    /// How far the signal sits above (+) or below (-) the center, in Hz.
    public double OffsetHz => (_bestOffset - _margin) * _p.BinHz;

    /// Takes captured audio and returns any newly decoded text. A backspace is returned as '\b'.
    public string Feed(ReadOnlySpan<float> audio)
    {
        var text = new StringBuilder();
        _converter.Process(audio, _input);
        int window = _leveler.WindowLength;
        int used = 0;
        for (; _input.Count - used >= window; used += window)
        {
            double[] leveled = _leveler.Process(_input, used);
            for (int i = 0; i < window; i += _p.SymbolSpacing) ProcessSymbol(leveled, i, text);
        }
        _input.RemoveRange(0, used);
        return text.ToString();
    }

    private void ProcessSymbol(double[] audio, int start, StringBuilder text)
    {
        int step = _p.SymbolSpacing / SlicesPerSymbol, n = _p.SymbolLength;
        Span<double> soft = stackalloc double[_p.BitsPerSymbol];
        for (int slice = 0; slice < SlicesPerSymbol; slice++)
        {
            Array.Copy(_tap, step, _tap, 0, n - step);
            Array.Copy(audio, start + slice * step, _tap, n - step, step);
            for (int i = 0; i < n; i++) { _re[i] = _tap[i] * _window[i]; _im[i] = 0; }
            _fft.Transform(_re, _im);

            double sliceSignal = 0;
            int sliceOffset = 0;
            for (int offset = 0; offset < _offsets; offset++)
            {
                SoftBits(_p.FirstCarrierBin - _margin + offset, soft);
                double signal = DecodeBlock(slice * _offsets + offset, offset, soft);
                if (signal > sliceSignal) { sliceSignal = signal; sliceOffset = offset; }
            }
            _decodedNext[_phase] = (_decodedNext[_phase] + 1) % IntegrationBlocks;

            if (_phase == _bestPhase || sliceSignal > _bestSignal)
                (_bestSignal, _bestPhase, _bestOffset) = (sliceSignal, _phase, sliceOffset);

            // Half a block after the best block start, that start can no longer be beaten this time round.
            if ((_phase - _bestPhase + _phases) % _phases == _phases / 2) Output(text);
            _phase = (_phase + 1) % _phases;
        }
    }

    /// The likelihood of each bit of the tone number, from the energy of every tone.
    private void SoftBits(int firstBin, Span<double> soft)
    {
        soft.Clear();
        double total = 0;
        for (int tone = 0; tone < _p.Tones; tone++)
        {
            int bin = firstBin + 2 * tone;
            double energy = _re[bin] * _re[bin] + _im[bin] * _im[bin];
            energy *= energy;
            total += energy;
            int value = tone ^ tone >> 1 ^ tone >> 2 ^ tone >> 3 ^ tone >> 4 ^ tone >> 5; // undo the Gray code
            for (int bit = 0; bit < soft.Length; bit++) soft[bit] += (value >> bit & 1) != 0 ? -energy : energy;
        }
        if (total > 0)
            for (int bit = 0; bit < soft.Length; bit++) soft[bit] /= total;
    }

    private double DecodeBlock(int decoder, int offset, ReadOnlySpan<double> soft)
    {
        int bits = _p.BitsPerSymbol;
        soft.CopyTo(_history[decoder].AsSpan(_oldest[decoder] * bits, bits));
        _oldest[decoder] = (_oldest[decoder] + 1) % _p.SymbolsPerBlock;

        double signal = 0, noise = 0;
        ref byte[] block = ref _decoded[_phase, _decodedNext[_phase], offset];
        block ??= new byte[bits];
        for (int bit = 0; bit < bits; bit++)
            block[bit] = OliviaCode.DecodeCharacter(_p, _history[decoder], _oldest[decoder], bit, _work, ref signal, ref noise);

        _noise[_phase, offset].Add(noise / bits);
        _signal[_phase, offset].Add(signal / bits);
        return _signal[_phase, offset].Value;
    }

    private void Output(StringBuilder text)
    {
        // fldigi reads the noise one row on from the current block start, where no signal is lined up.
        double noise = Math.Sqrt(Math.Max(0, _noise[(_phase + 1) % _phases, 0].Value));
        double ratio = noise > 0 ? _bestSignal / noise : 0;
        SignalToNoise = ratio > AbsurdRatio ? 0 : ratio;
        if (!IsCopying) return;

        // The oldest block kept: by now the averages have settled on it.
        byte[]? block = _decoded[_bestPhase, _decodedNext[_bestPhase], _bestOffset];
        if (block is null) return;
        foreach (byte c in block) Append(c, text);
    }

    private void Append(byte c, StringBuilder text)
    {
        if (c == 0) return; // idle
        bool followsReturn = _afterReturn;
        _afterReturn = false;
        if (_escaped)
        {
            _escaped = false;
            if (c >= 32) text.Append((char)(c + 128));
        }
        else if (c == Escape) _escaped = true;
        else if (c == '\r') { text.Append('\n'); _afterReturn = true; }
        else if (c == '\n') { if (!followsReturn) text.Append('\n'); }
        else if (c is >= 32 or (byte)'\b') text.Append((char)c);
    }

    /// The averaging filter of pj_lowpass3.h: three stages with a little feedback.
    private struct Average
    {
        private const double Weight = 2.0 / IntegrationBlocks, Feedback = 0.1;
        private double _first, _second;
        public double Value { get; private set; }

        public void Add(double input)
        {
            double a = Weight * (input - _first), b = Weight * (_first - _second), c = Weight * (_second - Value);
            _first += a;
            _second += b;
            Value += c;
            _second += Feedback * c;
        }
    }

    /// Evens out the receiver's frequency response and trims steady carriers and clicks, so that one
    /// strong interfering signal does not drown the tones (pj_mfsk.h, MFSK_InputProcessor).
    private sealed class SpectrumLeveler
    {
        private const double CarrierLimit = 4.0, PeakLimit = 2.5;

        private readonly int _n;
        private readonly Fft _fft;
        private readonly double[] _shape, _in, _out, _re, _im, _energy, _result;

        public int WindowLength => _n;

        public SpectrumLeveler(int length)
        {
            _n = length;
            _fft = new Fft(length);
            _shape = new double[length];
            for (int i = 0; i < length; i++) _shape[i] = Math.Sqrt(1 - Math.Cos(2 * Math.PI * i / length));
            _in = new double[length];
            _out = new double[length];
            _re = new double[length];
            _im = new double[length];
            _energy = new double[length / 2];
            _result = new double[length];
        }

        /// Returns one window of leveled audio; the array is used again by the next call.
        public double[] Process(List<double> input, int start)
        {
            int half = _n / 2;
            for (int part = 0; part < 2; part++)
            {
                Array.Copy(_in, half, _in, 0, half);
                input.CopyTo(start + part * half, _in, half, half);
                for (int i = 0; i < _n; i++) { _re[i] = _in[i] * _shape[i]; _im[i] = 0; }
                _fft.Transform(_re, _im);
                LevelSpectrum();
                _fft.Transform(_re, _im, inverse: true);
                for (int i = 0; i < _n; i++) _out[i] += _re[i] * _shape[i];
                Array.Copy(_out, 0, _result, part * half, half);
                Array.Copy(_out, half, _out, 0, half);
                Array.Clear(_out, half, half);
            }
            LimitPeaks();
            LimitPeaks();
            return _result;
        }

        private void LevelSpectrum()
        {
            int bins = _n / 2;
            for (int f = 0; f < bins; f++) _energy[f] = _re[f] * _re[f] + _im[f] * _im[f];
            for (int pass = 0; pass < 3; pass++) LimitCarriers(_n / 64);
            Smooth(_n / 96);
            Smooth(_n / 64);

            for (int f = 0; f < bins; f++)
            {
                double gain = _energy[f] > 0 ? 1 / Math.Sqrt(_energy[f]) : 1;
                _re[f] *= gain;
                _im[f] *= gain;
            }
            // Audio is real: the upper half mirrors the lower.
            _im[0] = 0;
            _re[bins] = _im[bins] = 0;
            for (int f = 1; f < bins; f++) { _re[_n - f] = _re[f]; _im[_n - f] = -_im[f]; }
        }

        /// Cuts any frequency that is far stronger than those around it.
        private void LimitCarriers(int width)
        {
            var box = new RunningSum(width);
            int f = 0, top = 3 * (_energy.Length / 4);
            for (; f < width; f++) box.Add(_energy[f]);
            for (int i = width / 2; f < top; f++, i++)
            {
                box.Add(_energy[f]);
                double limit = box.Sum / width * CarrierLimit;
                if (_energy[i] <= limit) continue;
                double gain = Math.Sqrt(limit / _energy[i]);
                _re[i] *= gain;
                _im[i] *= gain;
                _energy[i] = limit;
            }
        }

        private void Smooth(int width)
        {
            var box = new RunningSum(width);
            int f = 0, i = 0, top = 3 * (_energy.Length / 4);
            for (; f < width; f++) box.Add(_energy[f]);
            for (; i < width / 2; i++) _energy[i] = box.Sum / width;
            for (; f < top; f++, i++) { box.Add(_energy[f]); _energy[i] = box.Sum / width; }
            for (; i < _energy.Length; i++) _energy[i] = box.Sum / width;
        }

        private void LimitPeaks()
        {
            double sum = 0;
            foreach (double v in _result) sum += v * v;
            double limit = PeakLimit * Math.Sqrt(sum / _n);
            for (int i = 0; i < _n; i++) _result[i] = Math.Clamp(_result[i], -limit, limit);
        }

        private sealed class RunningSum(int width)
        {
            private readonly double[] _values = new double[width];
            private int _next;
            public double Sum { get; private set; }

            public void Add(double value)
            {
                Sum += value - _values[_next];
                _values[_next] = value;
                _next = (_next + 1) % width;
            }
        }
    }
}
