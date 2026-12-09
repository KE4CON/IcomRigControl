using System;
using System.Numerics;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Fano sequential decoder for the WSPR constraint-length-32, rate-1/2 convolutional code — the
/// receive counterpart of <see cref="WsprEncoder"/>'s convolution. At K=32 the encoder has 2^31
/// states, so a Viterbi decoder is impossible; WSPR (like every K=32 FEC) uses the Fano
/// sequential decoder, which walks the code tree, tightening and relaxing a running threshold so
/// it normally touches only a handful of the astronomically-many paths.
///
/// The algorithm is ported faithfully from Phil Karn KA9Q / Joe Taylor K1JT's <c>fano.c</c> (the
/// GPL wsprd decoder, as carried in TLeconte/multi-wspr — the same source our encoder was grounded
/// on; this project is GPLv3, so the port is license-compatible). Ported verbatim: the node
/// book-keeping, the forward/back threshold search, the "both polynomials are odd ⇒ the two
/// branches are complementary symbol pairs" shortcut (so the 1-branch symbol is <c>3 ^ lsym</c>),
/// and the tail region (the last 31 info bits are the all-zero flush, so only their 0-branch is
/// considered). The generator polynomials are the Layland-Lushbaugh pair 0xF2D05351 / 0xE4613C47,
/// identical to the encoder. See CLAUDE.md WSPR and <see cref="WsprEncoder"/>.
///
/// The metric table (<see cref="BuildMetricTable"/>) is a standard soft-decision log-likelihood
/// metric, not a wire constant — any monotonic LLR decodes the code; it is validated empirically
/// (clean round-trip plus added-noise tolerance) in the tests rather than grounded against a spec.
/// </summary>
public static class WsprFanoDecoder
{
    // Layland-Lushbaugh K=32 rate-1/2 generator polynomials (WSJT-X fano.c, #ifdef LL) — the exact
    // pair the encoder convolves with.
    private const uint Poly1 = 0xF2D05351;
    private const uint Poly2 = 0xE4613C47;

    /// Number of decoded information bits: 162 channel symbols / 2 (rate 1/2) = 81.
    public const int InfoBits = WsprProfile.SymbolCount / 2;

    private struct Node
    {
        public uint EncState;      // Encoder state of the next node
        public long Gamma;         // Cumulative path metric to this node
        public int M0, M1, M2, M3; // Branch metrics indexed by the 2-bit transmitted symbol pair
        public int T0, T1;         // Sorted metrics for the two current hypotheses (best first)
        public int I;              // Which branch is currently being tried (0 = best, 1 = other)
    }

    /// <summary>
    /// The rate-1/2 encoder output for an encoder state: POLY1's parity in the 2-bit, POLY2's in
    /// the 1-bit (WSJT-X ENCODE macro). Equivalent to the encoder's per-bit Poly1/Poly2 popcount.
    /// </summary>
    private static uint Encode2(uint encState)
    {
        uint hi = (uint)(BitOperations.PopCount(encState & Poly1) & 1);
        uint lo = (uint)(BitOperations.PopCount(encState & Poly2) & 1);
        return (hi << 1) | lo;
    }

    /// <summary>
    /// Build the Fano metric table <c>mettab[sentBit][softValue]</c>. <paramref name="softValue"/>
    /// (0-255) is the demodulator's confidence that a code bit is 1 (255 = certainly 1, 0 =
    /// certainly 0). The metric is the soft-decision log-likelihood ratio minus the rate-1/2 bias,
    /// scaled to integers: a correct path accumulates a positive metric, a wrong path a negative
    /// one. Monotonic by construction; the exact scale/bias only affect search effort, not which
    /// message decodes.
    /// </summary>
    public static int[][] BuildMetricTable()
    {
        const double scale = 16.0;
        const double rateBias = 0.5; // rate-1/2 ⇒ half a bit of "budget" per code symbol
        var mettab = new int[2][];
        mettab[0] = new int[256];
        mettab[1] = new int[256];
        for (int s = 0; s < 256; s++)
        {
            double p1 = (s + 0.5) / 256.0;       // P(bit = 1 | soft value)
            double p0 = 1.0 - p1;
            // log2(P / 0.5) - rateBias = log2(P) + 1 - rateBias
            mettab[1][s] = (int)Math.Round(scale * (Math.Log2(p1) + 1.0 - rateBias));
            mettab[0][s] = (int)Math.Round(scale * (Math.Log2(p0) + 1.0 - rateBias));
        }
        return mettab;
    }

    /// <summary>
    /// Decode 162 soft code-bit values (in encoder order — i.e. already de-interleaved) into the
    /// packed message bytes. Returns true on a completed (non-timed-out) decode.
    /// </summary>
    /// <param name="softSymbols">162 values 0-255, each the confidence that a code bit is 1.</param>
    /// <param name="data">Out: the 10 recovered message bytes (bits 0-79; the message lives in 0-6).</param>
    /// <param name="metric">Out: the final cumulative path metric.</param>
    /// <param name="delta">Fano threshold step.</param>
    /// <param name="maxCyclesPerBit">Timeout budget, multiplied by the bit count internally.</param>
    public static bool Decode(byte[] softSymbols, out byte[] data, out long metric,
        int delta = 16, int maxCyclesPerBit = 10000)
    {
        if (softSymbols is null) throw new ArgumentNullException(nameof(softSymbols));
        if (softSymbols.Length != WsprProfile.SymbolCount)
            throw new ArgumentException($"Expected {WsprProfile.SymbolCount} soft symbols.", nameof(softSymbols));

        int[][] mettab = BuildMetricTable();
        int nbits = InfoBits;                 // 81
        var nodes = new Node[nbits + 1];      // one spare for the move-forward write
        int lastNode = nbits - 1;             // 80
        int tail = nbits - 31;                // 50 — from here only the 0-branch (zero flush)

        // Pre-compute the four branch metrics for every node from its two raw soft symbols.
        for (int k = 0; k <= lastNode; k++)
        {
            int s0 = softSymbols[2 * k];
            int s1 = softSymbols[2 * k + 1];
            nodes[k].M0 = mettab[0][s0] + mettab[0][s1]; // symbol pair 00
            nodes[k].M1 = mettab[0][s0] + mettab[1][s1]; // 01
            nodes[k].M2 = mettab[1][s0] + mettab[0][s1]; // 10
            nodes[k].M3 = mettab[1][s0] + mettab[1][s1]; // 11
        }

        int np = 0;
        nodes[0].EncState = 0;

        // Sort the root node's two branch metrics (0-branch vs. its complement 1-branch).
        uint lsym = Encode2(nodes[0].EncState);
        int m0 = Metric(nodes[0], lsym);
        int m1 = Metric(nodes[0], 3u ^ lsym);
        if (m0 > m1) { nodes[0].T0 = m0; nodes[0].T1 = m1; }
        else { nodes[0].T0 = m1; nodes[0].T1 = m0; nodes[0].EncState++; }
        nodes[0].I = 0;

        long maxCycles = (long)maxCyclesPerBit * nbits;
        nodes[0].Gamma = 0;
        int t = 0;
        long i;
        for (i = 1; i <= maxCycles; i++)
        {
            long ngamma = nodes[np].Gamma + (nodes[np].I == 0 ? nodes[np].T0 : nodes[np].T1);
            if (ngamma >= t)
            {
                if (nodes[np].Gamma < t + delta)
                {
                    // First visit to this node: tighten the threshold.
                    while (ngamma >= t + delta) t += delta;
                }
                nodes[np + 1].Gamma = ngamma;        // Move forward
                nodes[np + 1].EncState = nodes[np].EncState << 1;
                if (++np == lastNode + 1) break;     // Done!

                lsym = Encode2(nodes[np].EncState);
                if (np >= tail)
                {
                    // Tail must be all zeroes — only the 0-branch exists here.
                    nodes[np].T0 = Metric(nodes[np], lsym);
                }
                else
                {
                    m0 = Metric(nodes[np], lsym);
                    m1 = Metric(nodes[np], 3u ^ lsym);
                    if (m0 > m1) { nodes[np].T0 = m0; nodes[np].T1 = m1; }
                    else { nodes[np].T0 = m1; nodes[np].T1 = m0; nodes[np].EncState++; }
                }
                nodes[np].I = 0;
                continue;
            }

            // Threshold violated — look backward.
            for (; ; )
            {
                if (np == 0 || nodes[np - 1].Gamma < t)
                {
                    // Can't back up: relax the threshold and retry the best branch here.
                    t -= delta;
                    if (nodes[np].I != 0) { nodes[np].I = 0; nodes[np].EncState ^= 1; }
                    break;
                }
                np--;
                if (np < tail && nodes[np].I != 1)
                {
                    nodes[np].I = 1;              // Try the second-best branch
                    nodes[np].EncState ^= 1;
                    break;
                }
                // else keep looking further back
            }
        }

        metric = nodes[np].Gamma;

        // Copy the decoded bits out: node[7] holds bits 0-7, node[15] bits 8-15, …
        int nbytes = nbits >> 3; // 10
        data = new byte[nbytes];
        for (int b = 0; b < nbytes; b++)
            data[b] = (byte)(nodes[7 + 8 * b].EncState & 0xFF);

        return i < maxCycles; // false ⇒ timed out
    }

    private static int Metric(in Node n, uint sym) => sym switch
    {
        0 => n.M0,
        1 => n.M1,
        2 => n.M2,
        _ => n.M3,
    };
}
