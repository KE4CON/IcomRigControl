namespace IcomRigControl.CivEngine;

/// <summary>
/// Streaming change of sample rate with a windowed-sinc low-pass filter, for whole-number rates.
/// One filter is worked out in advance for each position an output sample can have between input samples.
/// </summary>
internal sealed class RateConverter
{
    private const int LobesPerSide = 16;
    private const double PassFraction = 0.9; // of half the lower rate

    private readonly int _up, _down, _reach;
    private readonly double[][] _filters;
    private readonly List<float> _buffer = new();
    private long _position; // of the next output sample, in 1/_up input samples from the buffer's start

    public RateConverter(int fromRate, int toRate)
    {
        int common = (int)System.Numerics.BigInteger.GreatestCommonDivisor(fromRate, toRate);
        _up = toRate / common;
        _down = fromRate / common;
        double cutoff = fromRate == toRate ? 1 : PassFraction * Math.Min(1.0, (double)toRate / fromRate);
        _reach = fromRate == toRate ? 0 : (int)Math.Ceiling(LobesPerSide / cutoff);
        _buffer.AddRange(new float[_reach]);
        _position = (long)_reach * _up;

        _filters = new double[_up][];
        for (int phase = 0; phase < _up; phase++)
        {
            var filter = new double[2 * _reach + 1];
            double sum = 0;
            for (int i = 0; i < filter.Length; i++)
            {
                double x = i - _reach - (double)phase / _up;
                double sinc = Math.Abs(x) < 1e-9 ? 1 : Math.Sin(Math.PI * cutoff * x) / (Math.PI * cutoff * x);
                double window = 0.5 + 0.5 * Math.Cos(Math.PI * Math.Clamp(x / (_reach + 1), -1, 1));
                sum += filter[i] = sinc * window;
            }
            for (int i = 0; i < filter.Length; i++) filter[i] /= sum;
            _filters[phase] = filter;
        }
    }

    public void Process(ReadOnlySpan<float> input, List<double> output)
    {
        foreach (float sample in input) _buffer.Add(sample);
        for (;; _position += _down)
        {
            int middle = (int)(_position / _up);
            if (middle + _reach >= _buffer.Count) break;
            var filter = _filters[_position % _up];
            double sum = 0;
            for (int i = 0; i < filter.Length; i++) sum += filter[i] * _buffer[middle - _reach + i];
            output.Add(sum);
        }
        int done = Math.Min(_buffer.Count, (int)(_position / _up) - _reach);
        _buffer.RemoveRange(0, done);
        _position -= (long)done * _up;
    }
}
