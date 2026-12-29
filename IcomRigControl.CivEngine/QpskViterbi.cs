using System;
using System.Collections.Generic;
using System.Numerics;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Soft-decision Viterbi decoder for the PSK31 QPSK convolutional code
/// (PskConvolutionalCode). Each received symbol is the differential phase vector
/// z[n]·conj(z[n-1]) — a complex number whose angle is the phase SHIFT the transmitter
/// applied that symbol. The trellis has 16 states (the 4-bit encoder history); each
/// state+input-bit edge has a known expected phase shift (quadrant), so the branch metric
/// is the correlation between the received vector and that expected unit phasor. The
/// decoder keeps the best path into each state and, with a fixed decode lag, reads back
/// the maximum-likelihood data bit from several symbols ago — correcting errors the way a
/// hard per-symbol slicer cannot.
///
/// Streaming: feed differential vectors as they arrive; bits come out delayed by the
/// traceback depth. See CLAUDE.md QPSK.
/// </summary>
public sealed class QpskViterbi
{
    private const int States = 16;
    private readonly int _depth;         // traceback / decode lag in symbols
    private readonly int _ring;          // history ring length

    // Unit phasor for each phase quadrant (0=0, 1=+90, 2=180, 3=-90).
    private static readonly double[] Ex = { 1, 0, -1, 0 };
    private static readonly double[] Ey = { 0, 1, 0, -1 };

    private double[] _metric = new double[States];
    private double[] _next = new double[States];
    private readonly int[][] _fromHist;  // [ring][state] -> survivor predecessor state
    private readonly int[][] _bitHist;   // [ring][state] -> input bit on the survivor edge
    private double _gain, _possible;     // averages behind Quality
    private long _t = -1;                // symbols processed so far (index of the latest)

    /// <param name="depth">Decode lag in symbols. 5x the constraint length (~25) is ample;
    /// the spec cites a ~5-symbol minimum, we use more for margin.</param>
    public QpskViterbi(int depth = 25)
    {
        _depth = depth;
        _ring = depth + 2;
        _fromHist = new int[_ring][];
        _bitHist = new int[_ring][];
        for (int i = 0; i < _ring; i++) { _fromHist[i] = new int[States]; _bitHist[i] = new int[States]; }

        // Start from the known idle state 0 (a QPSK stream begins with idle zeros).
        for (int s = 0; s < States; s++) _metric[s] = s == 0 ? 0 : -1e9;
    }

    /// How well the received phase steps fit the best path, averaged: near 1 for a clean signal.
    public double Quality { get; private set; }

    /// Feeds one differential phase vector (need not be normalized). Returns the decoded
    /// bit (0/1) once the pipeline has filled, or null during the initial decode-lag.
    public int? Feed(Complex diff)
    {
        _t++;
        double rx = diff.Real, ry = diff.Imaginary;

        // Advance the trellis. Each next-state ns has input bit b = ns&1 and two
        // predecessors s = (ns>>1) and (ns>>1)|8 (they share that input bit).
        for (int ns = 0; ns < States; ns++)
        {
            int b = ns & 1;
            int p0 = ns >> 1;
            int p1 = p0 | 8;

            double m0 = _metric[p0] + Branch(rx, ry, PskConvolutionalCode.OutPhase[p0, b]);
            double m1 = _metric[p1] + Branch(rx, ry, PskConvolutionalCode.OutPhase[p1, b]);

            int idx = (int)(_t % _ring);
            if (m0 >= m1) { _next[ns] = m0; _fromHist[idx][ns] = p0; }
            else { _next[ns] = m1; _fromHist[idx][ns] = p1; }
            _bitHist[idx][ns] = b;
        }

        (_metric, _next) = (_next, _metric);

        // Keep metrics bounded (subtract the running max; relative values are all that matter).
        double max = double.NegativeInfinity;
        for (int s = 0; s < States; s++) if (_metric[s] > max) max = _metric[s];
        for (int s = 0; s < States; s++) _metric[s] -= max;

        // `max` is what the best path gained this symbol, out of a possible |diff|.
        _gain += (max - _gain) / 48;
        _possible += (diff.Magnitude - _possible) / 48;
        Quality = _possible > 0 ? _gain / _possible * Math.Min(1, (_t + 1) / 16.0) : 0;

        if (_t < _depth) return null;

        // Trace back `_depth` edges from the current best state and emit that bit.
        int best = 0; double bestM = _metric[0];
        for (int s = 1; s < States; s++) if (_metric[s] > bestM) { bestM = _metric[s]; best = s; }

        // Descend _depth+1 edges so the final read lands on edge (_t - _depth) — the bit
        // we are emitting this step. Reading only _depth edges would return edge
        // (_t - _depth + 1), dropping the very first bit and shifting the whole stream.
        int state = best, bit = 0;
        for (int k = 0; k <= _depth; k++)
        {
            int idx = (int)((_t - k) % _ring);
            bit = _bitHist[idx][state];
            state = _fromHist[idx][state];
        }
        return bit;
    }

    private static double Branch(double rx, double ry, int quadrant) =>
        rx * Ex[quadrant] + ry * Ey[quadrant];

    /// Offline convenience: decode a whole list of differential vectors to a bit list
    /// (used by the bit-level and audio round-trip tests). Flushes the decode lag with
    /// zero (idle) symbols so the tail bits come out.
    public static List<int> Decode(IReadOnlyList<Complex> diffs, int depth = 25)
    {
        var v = new QpskViterbi(depth);
        var bits = new List<int>();
        foreach (var d in diffs) { var b = v.Feed(d); if (b is { } bb) bits.Add(bb); }
        // Flush: push idle (180 = reversal) vectors so the lagged tail emerges.
        for (int i = 0; i < depth; i++) { var b = v.Feed(new Complex(-1, 0)); if (b is { } bb) bits.Add(bb); }
        return bits;
    }
}
