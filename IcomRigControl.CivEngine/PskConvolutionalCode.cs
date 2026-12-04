namespace IcomRigControl.CivEngine;

/// <summary>
/// The PSK31 QPSK convolutional code (G3PLX), as a lookup table. QPSK31 runs at the same
/// 31.25 baud and uses the same Varicode as BPSK31, but instead of a 0/180-degree phase
/// reversal per bit it applies one of FOUR differential phase shifts per symbol, chosen
/// by a rate-1/2, constraint-length-5 convolutional code. That redundancy is what a
/// Viterbi decoder (QpskViterbi) uses to error-correct, which is why QPSK31 copies better
/// than BPSK31 in noise and multipath — at the cost of being sideband-sensitive (it can't
/// be read "upside down" the way BPSK can).
///
/// SOURCE (standing "never guess a technical value" rule): the table is taken verbatim
/// from the ARRL PSK31 specification (Steven L Karty N5SK, crediting Peter Martinez
/// G3PLX), section "Convolutional Coding". Each entry maps a 5-bit window of the Varicode
/// bit stream — transmitted left-bit-first, so the NEWEST bit is the rightmost (bit 0) —
/// to the phase shift applied to the carrier that symbol. NOTE: the spec's own worked
/// example prints "90" in two places where this table says -90 (a dropped minus sign in
/// the example, not the table); the table is authoritative — do NOT "correct" it to match
/// that example. Phases are stored as quadrants: 0 = 0deg, 1 = +90deg, 2 = 180deg,
/// 3 = -90deg (= 270deg). An all-zeros window (idle) gives 180 every symbol = continuous
/// reversals, exactly like BPSK idle. See CLAUDE.md PSK31 / QPSK.
/// </summary>
public sealed class PskConvolutionalCode
{
    // Indexed by the 5-bit window (b4 b3 b2 b1 b0, b0 = newest). Value = phase quadrant
    // (0=0, 1=+90, 2=180, 3=-90). Transcribed from the ARRL spec's degrees table:
    //   window: shift      window: shift      window: shift      window: shift
    //   00000:  180        01000:  0          10000:  +90        11000:  -90
    //   00001:  +90        01001:  -90        10001:  180        11001:  0
    //   00010:  -90        01010:  +90        10010:  0          11010:  180
    //   00011:  0          01011:  180        10011:  -90        11011:  +90
    //   00100:  -90        01100:  +90        10100:  0          11100:  180
    //   00101:  0          01101:  180        10101:  -90        11101:  +90
    //   00110:  180        01110:  0          10110:  +90        11110:  -90
    //   00111:  +90        01111:  -90        10111:  180        11111:  0
    public static readonly int[] PhaseShift =
    {
        2, 1, 3, 0, 3, 0, 2, 1,   // 00000..00111
        0, 3, 1, 2, 1, 2, 0, 3,   // 01000..01111
        1, 2, 0, 3, 0, 3, 1, 2,   // 10000..10111
        3, 0, 2, 1, 2, 1, 3, 0,   // 11000..11111
    };

    // Trellis derived from the table: state = the 4-bit history (b3 b2 b1 b0 held in the
    // register). From state s with input bit b: window = (s << 1) | b (5 bits); the output
    // phase is PhaseShift[window]; the next state is the low 4 bits of the window.
    public static readonly int[,] OutPhase = new int[16, 2];
    public static readonly int[,] NextState = new int[16, 2];

    static PskConvolutionalCode()
    {
        for (int s = 0; s < 16; s++)
            for (int b = 0; b < 2; b++)
            {
                int window = ((s << 1) | b) & 0x1F;
                OutPhase[s, b] = PhaseShift[window];
                NextState[s, b] = window & 0xF;
            }
    }

    private int _reg; // 4-bit encoder state (starts 0 = idle)

    /// Encodes one Varicode bit, returning the phase-shift quadrant (0/1/2/3) to apply
    /// differentially this symbol, and advancing the encoder state.
    public int EncodeBit(int bit)
    {
        int window = ((_reg << 1) | (bit & 1)) & 0x1F;
        _reg = window & 0xF;
        return PhaseShift[window];
    }
}
