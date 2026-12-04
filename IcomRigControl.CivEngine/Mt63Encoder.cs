namespace IcomRigControl.CivEngine;

/// <summary>
/// MT63 character encoder + block interleaver. Each 7-bit character is spread across all 64
/// carriers by the inverse Walsh transform (forward error correction), then the resulting bits
/// are time-interleaved over 32 (short) or 64 (long) symbols so a burst of interference only
/// nicks each character instead of destroying it. The output per call is the 64 carrier bits
/// for one symbol: logical 1 = no phase flip, logical 0 = 180-degree flip (the modulator's
/// differential BPSK).
///
/// SOURCE (standing "never guess" rule): a faithful port of Pawel Jałocha SP9VRC's MT63encoder
/// (fldigi src/mt63/mt63base.cxx). The Walsh sign convention and the interleave indexing must
/// match exactly for other MT63 software to decode. See CLAUDE.md MT63.
/// </summary>
public sealed class Mt63Encoder
{
    private readonly int _dataCarriers;
    private readonly int _codeMask;
    private readonly int _intlvLen;
    private readonly int _intlvSize;
    private readonly int[] _intlvPatt;
    private readonly int[] _intlvPipe;
    private int _intlvPtr;
    private readonly double[] _walshBuff;

    /// The 64 carrier bits (0/1) for the most recently processed character.
    public int[] Output { get; }

    /// <param name="carriers">Always 64 for MT63.</param>
    /// <param name="interleave">32 (short) or 64 (long).</param>
    /// <param name="pattern">Mt63Data.ShortIntlvPatt or LongIntlvPatt.</param>
    public Mt63Encoder(int carriers, int interleave, int[] pattern)
    {
        _dataCarriers = carriers;
        _intlvLen = interleave;
        _intlvSize = _intlvLen * _dataCarriers;
        _intlvPipe = new int[_intlvSize];           // zero-filled (deterministic)
        _intlvPatt = new int[_dataCarriers];
        _walshBuff = new double[_dataCarriers];
        Output = new int[_dataCarriers];
        _codeMask = 2 * _dataCarriers - 1;           // 127

        for (int p = 0, i = 0; i < _dataCarriers; i++)
        {
            _intlvPatt[i] = p * _dataCarriers;
            p += pattern[i];
            if (p >= _intlvLen) p -= _intlvLen;
        }
    }

    /// Encodes one character and fills <see cref="Output"/> with the 64 carrier bits.
    public void Process(char code)
    {
        int c = code & _codeMask;
        for (int i = 0; i < _dataCarriers; i++) _walshBuff[i] = 0.0;
        if (c < _dataCarriers) _walshBuff[c] = 1.0;
        else _walshBuff[c - _dataCarriers] = -1.0;

        Mt63Dsp.WalshInvTrans(_walshBuff, _dataCarriers);

        for (int i = 0; i < _dataCarriers; i++)
            _intlvPipe[_intlvPtr + i] = _walshBuff[i] < 0.0 ? 1 : 0;
        for (int i = 0; i < _dataCarriers; i++)
        {
            int k = _intlvPtr + _intlvPatt[i];
            if (k >= _intlvSize) k -= _intlvSize;
            Output[i] = _intlvPipe[k + i];
        }
        _intlvPtr += _dataCarriers;
        if (_intlvPtr >= _intlvSize) _intlvPtr -= _intlvSize;
    }
}
