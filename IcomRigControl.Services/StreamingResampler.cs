namespace IcomRigControl.Services;

/// <summary>
/// Converts a continuous stream of 16-bit mono audio from one sample rate to another,
/// one block at a time, with no clicks at the block edges. Used for the radio's network
/// audio (48 kHz) feeding features that capture at 8, 11.025, 12 or 44.1 kHz.
///
/// When the rate goes down, a 63-tap Blackman-windowed low-pass filter (cut-off at
/// 45 % of the new rate) runs first, so sounds above the new rate's upper limit are
/// removed instead of folding back into the audio as false tones. Then linear
/// interpolation picks the output samples. Both the filter history and the
/// interpolation position carry over from block to block. Pure managed code, so it
/// runs on Windows, macOS, Linux and the Raspberry Pi.
/// </summary>
public sealed class StreamingResampler
{
    private const int FilterTaps = 63;
    private const double CutoffFraction = 0.45; // of the output rate

    private readonly double _step;        // input samples per output sample
    private readonly double[]? _taps;     // null when no filtering is needed
    private readonly double[] _history;   // last FilterTaps-1 input samples
    private double _prev;                 // last filtered sample of the previous block
    private double _t = 1.0;              // next output position; index 0 = _prev

    public int InputRateHz { get; }
    public int OutputRateHz { get; }

    public StreamingResampler(int inputRateHz, int outputRateHz)
    {
        if (inputRateHz <= 0) throw new ArgumentOutOfRangeException(nameof(inputRateHz));
        if (outputRateHz <= 0) throw new ArgumentOutOfRangeException(nameof(outputRateHz));
        InputRateHz = inputRateHz;
        OutputRateHz = outputRateHz;
        _step = (double)inputRateHz / outputRateHz;
        _history = new double[FilterTaps - 1];
        if (outputRateHz < inputRateHz)
            _taps = DesignLowPass(CutoffFraction * outputRateHz / inputRateHz, FilterTaps);
    }

    /// <summary>Resamples the next block of the stream.</summary>
    public short[] Process(ReadOnlySpan<short> input)
    {
        if (input.Length == 0) return Array.Empty<short>();
        if (InputRateHz == OutputRateHz) return input.ToArray();

        int n = input.Length;
        // x[0] is the previous block's last sample; x[1..n] are this block's samples.
        var x = new double[n + 1];
        x[0] = _prev;
        if (_taps == null)
        {
            for (int i = 0; i < n; i++) x[i + 1] = input[i];
        }
        else
        {
            Filter(input, x.AsSpan(1));
        }

        var output = new List<short>((int)(n / _step) + 2);
        while (_t < n)
        {
            int i0 = (int)_t;
            double frac = _t - i0;
            double v = x[i0] * (1.0 - frac) + x[i0 + 1] * frac;
            output.Add(ToShort(v));
            _t += _step;
        }
        _t -= n;
        _prev = x[n];
        return output.ToArray();
    }

    private void Filter(ReadOnlySpan<short> input, Span<double> dest)
    {
        int h = _history.Length;
        // Work over [history | input] so every output sees FilterTaps inputs.
        var work = new double[h + input.Length];
        Array.Copy(_history, work, h);
        for (int i = 0; i < input.Length; i++) work[h + i] = input[i];

        var taps = _taps!;
        for (int i = 0; i < input.Length; i++)
        {
            double acc = 0;
            int end = h + i; // newest sample for this output
            for (int k = 0; k < taps.Length; k++) acc += taps[k] * work[end - k];
            dest[i] = acc;
        }
        Array.Copy(work, work.Length - h, _history, 0, h);
    }

    /// Windowed-sinc low-pass; <paramref name="cutoff"/> is in cycles per input sample.
    /// The taps sum to 1, so a steady level passes unchanged.
    internal static double[] DesignLowPass(double cutoff, int taps)
    {
        var h = new double[taps];
        int m = taps - 1;
        double sum = 0;
        for (int i = 0; i < taps; i++)
        {
            double k = i - m / 2.0;
            double sinc = k == 0 ? 2 * cutoff : Math.Sin(2 * Math.PI * cutoff * k) / (Math.PI * k);
            double window = 0.42 - 0.5 * Math.Cos(2 * Math.PI * i / m) + 0.08 * Math.Cos(4 * Math.PI * i / m);
            h[i] = sinc * window;
            sum += h[i];
        }
        for (int i = 0; i < taps; i++) h[i] /= sum;
        return h;
    }

    private static short ToShort(double v) =>
        v >= short.MaxValue ? short.MaxValue : v <= short.MinValue ? short.MinValue : (short)Math.Round(v);
}
