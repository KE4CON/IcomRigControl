namespace IcomRigControl.CivEngine;

/// <summary>
/// MT63 deinterleaver + Walsh decoder (the FEC match), ported from Pawel Jałocha SP9VRC's
/// MT63decoder (fldigi src/mt63/mt63base.cxx) with the carrier-offset scan margin fixed at
/// zero — i.e. it assumes the carriers are already aligned, which is the case for the
/// transmit-side round-trip test and for a synchronized receiver. The full off-air receiver
/// (carrier-offset scan + SNR integration) is a later phase; this core is what it will call.
///
/// Feed it, each symbol, the 64 soft bits recovered from the carriers (positive ~= logical 1 /
/// no flip, negative ~= logical 0 / flip). It deinterleaves across the interleave depth,
/// runs the forward Walsh transform, and returns the most likely character code once the
/// deinterleave pipe has filled. See CLAUDE.md MT63.
/// </summary>
public sealed class Mt63Decoder
{
    private readonly int _dataCarriers;
    private readonly int _scanSize;       // = dataCarriers (Margin 0)
    private readonly int _intlvLen;
    private readonly int _intlvSize;
    private readonly int[] _intlvPatt;
    private readonly double[] _intlvPipe;
    private int _intlvPtr;
    private readonly double[] _walshBuff;

    public Mt63Decoder(int carriers, int interleave, int[] pattern)
    {
        _dataCarriers = carriers;
        _scanSize = carriers;             // 2*Margin + dataCarriers, Margin = 0
        _intlvLen = interleave;
        _intlvPatt = new int[_dataCarriers];
        for (int p = 0, i = 0; i < _dataCarriers; i++)
        {
            _intlvPatt[i] = p * _scanSize;
            p += pattern[i];
            if (p >= _intlvLen) p -= _intlvLen;
        }
        _intlvSize = (_intlvLen + 1) * _scanSize;
        _intlvPipe = new double[_intlvSize];
        _walshBuff = new double[_dataCarriers];
        _intlvPtr = 0;
    }

    /// Feeds one symbol's 64 soft carrier values; returns the decoded character code (0..127).
    public int Process(double[] data)
    {
        for (int i = 0; i < _scanSize; i++) _intlvPipe[_intlvPtr + i] = data[i];

        for (int i = 0; i < _dataCarriers; i++)
        {
            int k = _intlvPtr - _scanSize - _intlvPatt[i];
            if (k < 0) k += _intlvSize;
            _walshBuff[i] = _intlvPipe[k + i];
        }

        Mt63Dsp.WalshTrans(_walshBuff, _dataCarriers);

        double min = _walshBuff[0]; int minPos = 0;
        double max = _walshBuff[0]; int maxPos = 0;
        for (int i = 1; i < _dataCarriers; i++)
        {
            if (_walshBuff[i] < min) { min = _walshBuff[i]; minPos = i; }
            if (_walshBuff[i] > max) { max = _walshBuff[i]; maxPos = i; }
        }
        int code = System.Math.Abs(max) > System.Math.Abs(min) ? maxPos + _dataCarriers : minPos;

        _intlvPtr += _scanSize;
        if (_intlvPtr >= _intlvSize) _intlvPtr = 0;
        return code;
    }
}
