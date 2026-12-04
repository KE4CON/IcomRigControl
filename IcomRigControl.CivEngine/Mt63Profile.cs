namespace IcomRigControl.CivEngine;

/// <summary>
/// MT63 mode parameters for one bandwidth + interleave choice. MT63 is a 64-carrier OFDM-style
/// modem: 64 differential-BPSK tones evenly spread across the bandwidth, each shaped by the
/// Jałocha symbol pulse (<see cref="Mt63Data.SymbolShape"/>), with even/odd carriers staggered
/// by half a symbol (offset-QAM). The three standard bandwidths are 500/1000/2000 Hz; the
/// interleave is short (32 symbols) or long (64).
///
/// Physical layout (grounded against fldigi): the carriers are 64 tones spaced BW/64 Hz apart,
/// the lowest at CenterHz - BW/2; the symbol rate is BW/100 symbols per second (10/s at 1000 Hz);
/// the symbol pulse spans 256/BW seconds. Default center 1500 Hz matches fldigi. See CLAUDE.md.
/// </summary>
public sealed class Mt63Profile
{
    public int BandWidthHz { get; }
    public bool LongInterleave { get; }
    public double CenterHz { get; }

    public int Interleave => LongInterleave ? 64 : 32;
    public int[] InterleavePattern => LongInterleave ? Mt63Data.LongIntlvPatt : Mt63Data.ShortIntlvPatt;

    /// Baseband (complex) sample rate implied by the bandwidth = 2 * BW.
    public double BasebandRate => 2.0 * BandWidthHz;
    /// Carrier (tone) spacing in Hz = BW / 64.
    public double CarrierSpacingHz => BandWidthHz / (double)Mt63Data.DataCarriers;
    /// Audio frequency of the lowest carrier.
    public double LowestCarrierHz => CenterHz - BandWidthHz / 2.0;
    /// Symbols per second = BW / 100.
    public double SymbolRate => BasebandRate / Mt63Data.SymbolSepar;
    /// Symbol period in seconds.
    public double SymbolPeriodSec => 1.0 / SymbolRate;
    /// Symbol-pulse span in seconds (the shaping window length in time).
    public double WindowSpanSec => Mt63Data.SymbolLen / BasebandRate;

    public Mt63Profile(int bandWidthHz, bool longInterleave, double centerHz = 1500.0)
    {
        if (bandWidthHz is not (500 or 1000 or 2000))
            throw new System.ArgumentOutOfRangeException(nameof(bandWidthHz), "MT63 bandwidth must be 500, 1000, or 2000 Hz.");
        BandWidthHz = bandWidthHz;
        LongInterleave = longInterleave;
        CenterHz = centerHz;
    }

    /// Audio frequency (Hz) of carrier i (0..63).
    public double CarrierHz(int i) => LowestCarrierHz + i * CarrierSpacingHz;

    public static readonly Mt63Profile Mt63_1000Short = new(1000, false);
}
