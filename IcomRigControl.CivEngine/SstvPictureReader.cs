using System;
using System.Collections.Generic;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Reads one SSTV picture whose mode is already known, from audio handed over in any size of
/// piece, so a live window can show the picture growing. The timing is taken from the sync
/// pulses: one straight line is fitted through the measured times of ALL of them, which finds
/// both where the picture starts and how far the sender's clock differs from ours. That keeps
/// the picture upright (a clock difference otherwise makes it slant), and a pulse lost in noise
/// costs nothing because its neighbors hold the line.
/// </summary>
public sealed class SstvPictureReader
{
    private const double MinRate = 20000;            // the shortest pixels (Robot 36 color) last 0.14 ms
    private const double FirstSearchSec = 0.012;     // VIS timing is good to a few milliseconds
    private const double SearchSec = 0.006;          // once pulses are being followed
    private const double StepSec = 0.0002;
    private const double OutlierSec = 0.0012;
    private const double MaxClockError = 0.005;      // 0.5 %: far beyond any sound card
    private const int PulsesToFitClock = 10;
    private const double MinPulseShare = 0.35;       // how pure the pulse must be to count

    private const int PulsesForNoise = 9;
    private const double TrackMarginSec = 0.010;     // the timing may still be corrected by this much

    private readonly SstvMode _mode;
    private readonly int _audioRate;
    private readonly SstvBaseband _signal;
    private readonly double _scanStartSec;
    private readonly double[] _scanAt;               // nominal start of each scan, seconds from the first
    private readonly double[] _syncAt;               // nominal start of each scan's sync pulse
    private readonly double _syncSec;
    private readonly List<(double Nominal, double Late)> _pulses = new();
    private readonly SstvToneTrack?[] _tracks;       // per scan; null = strong enough to read plainly
    private readonly List<double> _shares = new();   // how pure each sync pulse was
    private int _scansTimed;
    private double _late, _clock;                    // actual = nominal * (1 + _clock) + _late

    public SstvMode Mode => _mode;
    /// <summary>Picture rows the audio so far covers.</summary>
    public int RowsReady => _scansTimed * _mode.RowsPerScan;
    /// <summary>Difference between the sender's clock and ours, as a fraction (0.0001 = 100 parts per million).</summary>
    public double ClockError => _clock;

    /// <param name="scanStartSec">When the first scan starts, in seconds from the first sample that will be added.</param>
    /// <param name="offsetHz">How far the signal is above its proper place, from the VIS header.</param>
    public SstvPictureReader(SstvMode mode, int sampleRate, double scanStartSec, double offsetHz = 0)
    {
        _mode = mode ?? throw new ArgumentNullException(nameof(mode));
        _signal = new SstvBaseband(sampleRate, offsetHz, MinRate);
        _audioRate = sampleRate;
        _scanStartSec = scanStartSec;
        _scanAt = new double[mode.Scans + 1];
        _syncAt = new double[mode.Scans];
        _tracks = new SstvToneTrack?[mode.Scans];
        for (int scan = 0; scan < mode.Scans; scan++)
        {
            double at = _scanAt[scan];
            foreach (var element in mode.Line(scan))
            {
                // The LAST 1200 Hz tone of the scan: Scottie's first line has an extra one in front.
                if (!element.IsScan && element.Hz == 1200) { _syncAt[scan] = at; _syncSec = element.Ms / 1000.0; }
                at += element.Ms / 1000.0;
            }
            _scanAt[scan + 1] = at;
        }
    }

    public void Add(ReadOnlySpan<float> samples)
    {
        _signal.Add(samples);
        ReadScans(complete: true);
    }

    /// <summary>
    /// Call when no more audio is coming. The last scan is then read even if a little of its end
    /// is missing, because the end of a transmission is cut to the pixel.
    /// </summary>
    public void Finish()
    {
        _signal.Add(new float[(int)(_audioRate * 2 * TrackMarginSec)]);
        ReadScans(complete: false);
    }

    private void ReadScans(bool complete)
    {
        while (_scansTimed < _mode.Scans)
        {
            double end = _scanAt[_scansTimed + 1];
            if (!complete) end -= 0.02 * (end - _scanAt[_scansTimed]);
            if ((ActualSec(end) + TrackMarginSec) * _signal.Rate > _signal.Count - 2) break;

            TimePulse(_scansTimed);
            double window = WindowSec(SignalToNoiseDb);
            if (window > 0)
                _tracks[_scansTimed] = new SstvToneTrack(_signal, window,
                    ActualSec(_scanAt[_scansTimed]) - TrackMarginSec, ActualSec(_scanAt[_scansTimed + 1]) + TrackMarginSec);
            _scansTimed++;
        }
    }

    /// <summary>
    /// Signal to noise ratio in a voice-width channel, from how pure the latest sync pulses were:
    /// a pulse is a steady tone, so whatever in it is not that tone is noise.
    /// </summary>
    public double SignalToNoiseDb
    {
        get
        {
            if (_shares.Count == 0) return 40;
            int count = Math.Min(PulsesForNoise, _shares.Count);
            double share = Median(_shares.GetRange(_shares.Count - count, count).ToArray());
            // 0.77: the reader's own filter passes 2.0 kHz of the 2.6 kHz a voice channel does.
            return 10 * Math.Log10(Math.Max(share, 1e-3) / Math.Max(1 - share, 1e-4) * 0.77);
        }
    }

    // How much signal to look at for each reading; 0 = just the pixel. Chosen by measuring: these
    // gave the pictures closest to the original in tests at each noise level. The modes that send
    // color as differences need longer windows, because decoding multiplies their color noise.
    private double WindowSec(double snrDb) => snrDb switch
    {
        >= 25 => 0,
        >= 18 => _mode.IsColorYRyBy ? 0.0022 : 0.0015,
        >= 11 => _mode.IsColorYRyBy ? 0.0044 : 0.0029,
        >= 5.5 => _mode.IsColorYRyBy ? 0.0058 : 0.0044,
        >= 1.5 => 0.0058,
        _ => 0.0087,
    };

    private double ActualSec(double nominal) => _scanStartSec + _late + nominal * (1 + _clock);

    private void TimePulse(int scan)
    {
        double expected = ActualSec(_syncAt[scan]);
        double reach = _pulses.Count < 3 ? FirstSearchSec : SearchSec;
        int length = (int)Math.Round(_syncSec * _signal.Rate);
        double bestShare = 0, bestAt = expected;
        for (double at = expected - reach; at <= expected + reach; at += StepSec)
        {
            int from = (int)Math.Round(at * _signal.Rate);
            if (from < 0 || from + length > _signal.Count) continue;
            double share = _signal.ToneShare(from, length, 1200);
            if (share > bestShare) { bestShare = share; bestAt = from / _signal.Rate; }
        }
        _shares.Add(bestShare);
        if (bestShare < MinPulseShare) return;

        _pulses.Add((_syncAt[scan], bestAt - _scanStartSec - _syncAt[scan]));
        Fit();
    }

    // Median slope and median offset first, which a fair number of wrong pulses cannot move, then
    // least squares over the pulses that agree with them.
    private void Fit()
    {
        double clock = 0;
        if (_pulses.Count >= PulsesToFitClock)
        {
            int half = _pulses.Count / 2;
            var slopes = new double[_pulses.Count - half];
            for (int i = 0; i < slopes.Length; i++)
                slopes[i] = (_pulses[i + half].Late - _pulses[i].Late) / (_pulses[i + half].Nominal - _pulses[i].Nominal);
            clock = Math.Clamp(Median(slopes), -MaxClockError, MaxClockError);
        }
        var rests = new double[_pulses.Count];
        for (int i = 0; i < rests.Length; i++) rests[i] = _pulses[i].Late - clock * _pulses[i].Nominal;
        double late = Median(rests);

        double n = 0, sx = 0, sy = 0, sxx = 0, sxy = 0;
        foreach (var (x, y) in _pulses)
        {
            if (Math.Abs(y - late - clock * x) > OutlierSec) continue;
            n++; sx += x; sy += y; sxx += x * x; sxy += x * y;
        }
        double spread = n * sxx - sx * sx;
        if (_pulses.Count >= PulsesToFitClock && n >= PulsesToFitClock / 2 && spread > 0)
        {
            clock = Math.Clamp((n * sxy - sx * sy) / spread, -MaxClockError, MaxClockError);
            late = (sy - clock * sx) / n;
        }
        else if (n > 0) late = sy / n;
        (_clock, _late) = (clock, late);
    }

    private static double Median(double[] values)
    {
        Array.Sort(values);
        int mid = values.Length / 2;
        return values.Length % 2 == 1 ? values[mid] : (values[mid - 1] + values[mid]) / 2;
    }

    /// <summary>
    /// The picture so far, drawn afresh with the timing known by now. Rows not yet received are black.
    /// </summary>
    public SstvImage Draw()
    {
        var painter = new SstvPainter(_mode);
        var row = new double[_mode.Width];
        for (int scan = 0; scan < _scansTimed; scan++)
        {
            double at = _scanAt[scan];
            foreach (var element in _mode.Line(scan))
            {
                double length = element.Ms / 1000.0;
                if (element.IsScan)
                {
                    ReadPixels(scan, ActualSec(at), length * (1 + _clock), row);
                    painter.SetScan(element.Channel, row);
                }
                at += length;
            }
            painter.FinishScan(scan);
        }
        return painter.Image;
    }

    private void ReadPixels(int scan, double startSec, double lengthSec, double[] row)
    {
        double pixel = lengthSec * _signal.Rate / row.Length;   // samples per pixel
        double first = startSec * _signal.Rate;
        var track = _tracks[scan];
        for (int x = 0; x < row.Length; x++)
        {
            double middle = first + (x + 0.5) * pixel;
            double hz = track is null ? PlainHz(middle, pixel) : track.HzAt(middle);
            row[x] = Math.Clamp((SstvBaseband.CenterHz + hz - SstvColor.BlackHz) / SstvColor.HzPerByte, 0, 255);
        }
    }

    // The sharpest reading, for a strong signal: the average turn from each sample to the next
    // over just this pixel. A step between samples n-1 and n sits at n - 0.5.
    private double PlainHz(double middle, double pixel)
    {
        double reach = Math.Max(pixel * 0.5, 1.0);
        int a = Math.Max(1, (int)Math.Ceiling(middle - reach + 0.5));
        int b = Math.Min(_signal.Count - 1, (int)Math.Floor(middle + reach + 0.5));
        double re = 0, im = 0;
        for (int n = a; n <= b; n++)
        {
            double r1 = _signal.Re(n), i1 = _signal.Im(n), r0 = _signal.Re(n - 1), i0 = _signal.Im(n - 1);
            re += r1 * r0 + i1 * i0;
            im += i1 * r0 - r1 * i0;
        }
        return Math.Atan2(im, re) * _signal.Rate / (2 * Math.PI);
    }
}
