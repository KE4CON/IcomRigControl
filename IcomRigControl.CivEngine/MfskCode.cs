using System.Numerics;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Error correction of the MFSK modes: the rate 1/2, constraint length 7 convolutional code and the
/// diagonal interleaver of fldigi's viterbi.cxx and interleave.cxx.
/// </summary>
internal static class MfskCode
{
    public const int ConstraintLength = 7;
    private const int Poly1 = 0x6d, Poly2 = 0x4f;

    /// The two bits sent for the last seven text bits (newest lowest): the first in bit 0.
    public static int Output(int register) =>
        BitOperations.PopCount((uint)(register & Poly1)) & 1 | (BitOperations.PopCount((uint)(register & Poly2)) & 1) << 1;

    /// The tone number for a symbol's bits. Neighboring tones then differ in only one bit.
    public static int ToneFor(int value)
    {
        for (int shift = value >> 1; shift != 0; shift >>= 1) value ^= shift;
        return value;
    }

    /// The symbol's bits for a tone number.
    public static int ValueOf(int tone) => tone ^ tone >> 1;

    /// Delays each bit of a symbol by a different number of symbols, so that a burst of noise hits bits
    /// that are far apart in the text. The receiving side delays the other way round.
    public sealed class Interleaver
    {
        private readonly float[][] _lines;
        private readonly int[] _next;

        public Interleaver(int bitsPerSymbol, int depth, bool receive)
        {
            _lines = Enumerable.Range(0, bitsPerSymbol)
                .Select(i => new float[depth * (receive ? bitsPerSymbol - 1 - i : i)]).ToArray();
            _next = new int[bitsPerSymbol];
        }

        public void Process(Span<float> bits)
        {
            for (int i = 0; i < bits.Length; i++)
            {
                float[] line = _lines[i];
                if (line.Length == 0) continue;
                (bits[i], line[_next[i]]) = (line[_next[i]], bits[i]);
                _next[i] = (_next[i] + 1) % line.Length;
            }
        }
    }

    /// Adds the error correction to text bits, spreads them out, and passes on each whole symbol.
    public sealed class Encoder(int bitsPerSymbol, int depth, Action<int> send, int filled = 0)
    {
        private readonly Interleaver _interleaver = new(bitsPerSymbol, depth, receive: false);
        private readonly float[] _symbol = new float[bitsPerSymbol];
        private int _register;

        public void Add(int bit)
        {
            _register = (_register << 1 | bit) & (1 << ConstraintLength) - 1;
            int pair = Output(_register);
            for (int i = 0; i < 2; i++)
            {
                _symbol[filled++] = pair >> i & 1;
                if (filled < bitsPerSymbol) continue;
                _interleaver.Process(_symbol);
                int value = 0;
                foreach (float b in _symbol) value = value << 1 | (int)b;
                send(value);
                filled = 0;
            }
        }
    }

    /// Finds the most likely text bits from soft received bits (-1 to 1).
    public sealed class Viterbi
    {
        /// Bits held back before one is decided, as fldigi does.
        public const int Traceback = 45;

        private const int States = 1 << ConstraintLength - 1;
        private static readonly int[] Outputs = Enumerable.Range(0, 2 * States).Select(Output).ToArray();
        private float[] _scores = new float[States], _next = new float[States];
        // For each state, the text bits on its best path; the lowest is the newest.
        private ulong[] _paths = new ulong[States], _nextPaths = new ulong[States];

        /// Takes one pair of received bits and returns the text bit sent Traceback bits earlier.
        /// Agreement is how well the pair fits the best path: near 2 for a clean signal, less in noise.
        public int Decode(float first, float second, out float agreement)
        {
            Span<float> match = [-first - second, first - second, second - first, first + second];
            float before = Max(_scores);
            for (int state = 0; state < States; state++)
            {
                int from0 = state >> 1, from1 = from0 | States >> 1;
                float score0 = _scores[from0] + match[Outputs[state]], score1 = _scores[from1] + match[Outputs[state | States]];
                int from = score0 > score1 ? from0 : from1;
                _next[state] = Math.Max(score0, score1);
                _nextPaths[state] = _paths[from] << 1 | (uint)(state & 1);
            }
            (_scores, _next) = (_next, _scores);
            (_paths, _nextPaths) = (_nextPaths, _paths);

            float best = Max(_scores);
            agreement = best - before;
            int winner = Array.IndexOf(_scores, best);
            for (int i = 0; i < States; i++) _scores[i] -= best;
            return (int)(_paths[winner] >> Traceback & 1);
        }

        private static float Max(float[] values)
        {
            float max = values[0];
            foreach (float v in values) max = Math.Max(max, v);
            return max;
        }
    }
}
