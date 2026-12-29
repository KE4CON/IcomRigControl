namespace IcomRigControl.CivEngine;

/// <summary>In-place radix-2 Fourier transform of a fixed power-of-two length.</summary>
internal sealed class Fft
{
    private readonly int _length;
    private readonly double[] _cos, _sin;

    public Fft(int length)
    {
        if (!System.Numerics.BitOperations.IsPow2(length)) throw new ArgumentException("The length must be a power of two.");
        _length = length;
        _cos = new double[length / 2];
        _sin = new double[length / 2];
        for (int i = 0; i < length / 2; i++)
            (_sin[i], _cos[i]) = Math.SinCos(2 * Math.PI * i / length);
    }

    /// Forward transform; the inverse (not divided by the length) when <paramref name="inverse"/> is set.
    public void Transform(double[] re, double[] im, bool inverse = false)
    {
        for (int i = 1, j = 0; i < _length; i++)
        {
            int bit = _length >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j ^= bit;
            if (i < j) { (re[i], re[j]) = (re[j], re[i]); (im[i], im[j]) = (im[j], im[i]); }
        }

        double sign = inverse ? 1 : -1;
        for (int half = 1; half < _length; half *= 2)
        {
            int stride = _length / (2 * half);
            for (int start = 0; start < _length; start += 2 * half)
                for (int k = 0; k < half; k++)
                {
                    double c = _cos[k * stride], s = sign * _sin[k * stride];
                    int a = start + k, b = a + half;
                    double x = re[b] * c - im[b] * s, y = re[b] * s + im[b] * c;
                    re[b] = re[a] - x; im[b] = im[a] - y;
                    re[a] += x; im[a] += y;
                }
        }
    }
}
