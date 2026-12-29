using System;
using System.Collections.Generic;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Live, streaming Feld-Hell receiver. Unlike MT63 or SSTV, Feld-Hell carries NO sync word and NO
/// symbol-timing lock to acquire: it is a continuous on-off-keyed dot raster that a human reads by
/// eye off a scrolling display, so "receiving" is simply measuring the tone energy in each 1/245 s
/// pixel slot, AGC-normalizing it to an intensity, and streaming those pixels out for the UI to
/// stack into a 14-row-tall scrolling raster. There is no column phase to recover — vertical
/// misalignment is tolerated by the display (it draws the raster twice-tall), exactly as fldigi's
/// MODE_FELDHELL receive does. This is the streaming counterpart of the known-timing
/// <see cref="FeldHellDemodulator"/>; the two share the same per-pixel Goertzel. Receive-only.
///
/// The per-pixel measurement is a single-bin Goertzel magnitude at the carrier, which is
/// phase-independent, so trimming the internal buffer between Feed() calls cannot rotate anything
/// (the subtle stream-absolute-phase hazard that bit the MT63 differential does not arise here).
/// We still track a stream-absolute pixel position so the pixel grid stays continuous across the
/// buffer trims a live capture forces. See CLAUDE.md Feld Hell.
/// </summary>
public sealed class FeldHellReceiver
{
    private readonly FeldHellProfile _profile;
    private readonly int _sampleRate;
    private readonly double _spp;
    private readonly double _w, _cw, _sw;

    private readonly List<float> _buf = new();
    private readonly HellShiftReader? _shift; // for the two-tone kinds
    private double _pixelPos;   // stream-absolute sample index of the next pixel slot's start
    private long _absBase;      // total samples trimmed off the front of _buf (stream-absolute origin)

    // AGC: a decaying peak tracks the "on" tone level; a slow floor tracks the noise/off level.
    private double _agcPeak;
    private double _agcFloor;
    private bool _agcPrimed;

    /// How fast the AGC peak/floor relax toward the current pixel (per pixel). ~0.5 s time constant.
    private readonly double _peakDecay;
    private readonly double _floorRise;

    public FeldHellReceiver(FeldHellProfile profile, int sampleRate)
    {
        _profile = profile;
        _sampleRate = sampleRate;
        _spp = profile.SamplesPerPixel(sampleRate);
        if (profile.Setting.ShiftHz > 0) _shift = new HellShiftReader(profile, sampleRate);
        _w = 2.0 * Math.PI * profile.CenterHz / sampleRate;
        _cw = Math.Cos(_w);
        _sw = Math.Sin(_w);

        // ~0.5 s (≈122 pixels) relaxation: peak leaks down slowly, floor creeps up slowly, so a run
        // of "on" or "off" pixels can't permanently re-bias the threshold.
        _peakDecay = 0.99;
        _floorRise = 0.01;
    }

    /// The carrier audio tone this receiver listens on (Hz).
    public double CenterHz => _profile.CenterHz;

    /// True once a tone clearly above the noise floor has been seen (useful as a "signal present" hint).
    public bool SignalPresent => _shift is not null ? _shift.SignalPresent : _agcPrimed && _agcPeak > 4.0 * Math.Max(_agcFloor, 1e-6);

    /// <summary>
    /// Appends captured audio and returns the AGC-normalized intensities (0..1, one per 1/245 s
    /// pixel) produced by the samples now available. "On" pixels read near 1, "off" near 0. The UI
    /// stacks these into a 14-row raster (14 pixels = one column), row 0 = bottom, matching
    /// <see cref="FeldHellModulator.ToPixels"/>.
    /// </summary>
    public IReadOnlyList<double> Feed(float[] audio)
    {
        if (_shift is not null) return _shift.Feed(audio);
        var outPixels = new List<double>();
        if (audio.Length > 0) _buf.AddRange(audio);

        // Emit every whole pixel slot now fully buffered.
        while (_pixelPos + _spp <= _absBase + _buf.Count)
        {
            int start = (int)Math.Round(_pixelPos - _absBase);
            int end = (int)Math.Round(_pixelPos + _spp - _absBase);
            if (start < 0) start = 0;
            if (end > _buf.Count) end = _buf.Count;

            double mag = Goertzel(start, end);
            outPixels.Add(Normalize(mag));
            _pixelPos += _spp;
        }

        // Trim everything no longer needed (fully-consumed samples), keeping the buffer bounded.
        int consumed = (int)Math.Round(_pixelPos - _absBase);
        if (consumed > 0)
        {
            if (consumed > _buf.Count) consumed = _buf.Count;
            _buf.RemoveRange(0, consumed);
            _absBase += consumed;
        }

        return outPixels;
    }

    private double Goertzel(int start, int end)
    {
        double s1 = 0, s2 = 0, coeff = 2.0 * _cw;
        for (int i = start; i < end; i++)
        {
            double s0 = _buf[i] + coeff * s1 - s2;
            s2 = s1;
            s1 = s0;
        }
        double re = s1 - s2 * _cw;
        double im = s2 * _sw;
        return Math.Sqrt(re * re + im * im);
    }

    private double Normalize(double mag)
    {
        if (!_agcPrimed)
        {
            _agcPeak = mag;
            _agcFloor = mag;
            _agcPrimed = true;
        }
        else
        {
            // Peak follows upward instantly, leaks down slowly; floor follows downward instantly,
            // creeps up slowly. The threshold then sits mid-way between the live on/off levels.
            _agcPeak = mag > _agcPeak ? mag : _agcPeak * _peakDecay + mag * (1 - _peakDecay);
            _agcFloor = mag < _agcFloor ? mag : _agcFloor * (1 - _floorRise) + mag * _floorRise;
        }

        double span = _agcPeak - _agcFloor;
        if (span <= 1e-9) return 0.0;
        double v = (mag - _agcFloor) / span;
        return v < 0 ? 0 : v > 1 ? 1 : v;
    }

    /// <summary>
    /// Groups a flat intensity stream into 14-bit raster columns (bit r = row r on, row 0 = bottom),
    /// thresholding each pixel at <paramref name="threshold"/> of full scale — the same encoding
    /// <see cref="FeldHellModulator.BuildColumns"/> produced and <see cref="FeldHellDemodulator"/>
    /// recovers. Used by the display and the round-trip tests.
    /// </summary>
    public static List<int> ThresholdColumns(IReadOnlyList<double> intensities, double threshold = 0.4)
    {
        int rows = FeldHellProfile.ColumnRows;
        int cols = intensities.Count / rows;
        var result = new List<int>(cols);
        for (int c = 0; c < cols; c++)
        {
            int col = 0;
            for (int r = 0; r < rows; r++)
                if (intensities[c * rows + r] > threshold) col |= 1 << r;
            result.Add(col);
        }
        return result;
    }
}
