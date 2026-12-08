using System;

namespace IcomRigControl.CivEngine;

/// <summary>
/// A receive-audio tone shaper: a three-band equalizer (low/mid/high peaking bands, in dB)
/// plus one switchable notch to kill a heterodyne/tuning whistle. Feed it mono audio
/// (float, −1..1) and it processes the buffer IN PLACE through the equalizer bands and,
/// when enabled, the notch. Stateful (the biquads carry filter memory across buffers), so
/// one instance follows one continuous audio stream; call <see cref="Reset"/> on a break.
/// Pure DSP — no UI, no I/O — so it is unit-testable; a monitor service owns one. Changing
/// a setting recomputes only the affected biquad and keeps its running state, so a slider
/// move doesn't click.
/// </summary>
public sealed class RxAudioEqualizer
{
    /// <summary>Default band centers (Hz): low "bass", mid "presence", high "treble".</summary>
    public const double LowBandHz = 300;
    public const double MidBandHz = 1000;
    public const double HighBandHz = 2400;
    private const double BandQ = 0.9;     // gentle, overlapping voice-shaping bands

    private readonly int _sampleRate;
    private readonly Biquad _low = new();
    private readonly Biquad _mid = new();
    private readonly Biquad _high = new();
    private readonly Biquad _notch = new();

    private double _lowDb, _midDb, _highDb;
    private double _notchHz = 1000, _notchQ = 8.0;
    private bool _notchEnabled;

    public RxAudioEqualizer(int sampleRateHz = 44100)
    {
        _sampleRate = sampleRateHz;
        RebuildBand(_low, LowBandHz, 0);
        RebuildBand(_mid, MidBandHz, 0);
        RebuildBand(_high, HighBandHz, 0);
        _notch.SetNotch(_notchHz, _sampleRate, _notchQ);
    }

    /// <summary>Low-band (≈300 Hz) boost/cut in decibels. 0 = flat.</summary>
    public double LowGainDb { get => _lowDb; set { _lowDb = value; RebuildBand(_low, LowBandHz, value); } }
    /// <summary>Mid-band (≈1 kHz) boost/cut in decibels. 0 = flat.</summary>
    public double MidGainDb { get => _midDb; set { _midDb = value; RebuildBand(_mid, MidBandHz, value); } }
    /// <summary>High-band (≈2.4 kHz) boost/cut in decibels. 0 = flat.</summary>
    public double HighGainDb { get => _highDb; set { _highDb = value; RebuildBand(_high, HighBandHz, value); } }

    /// <summary>Whether the notch is applied.</summary>
    public bool NotchEnabled { get => _notchEnabled; set => _notchEnabled = value; }

    /// <summary>The notch center frequency (Hz). Setting it re-tunes the notch in place.</summary>
    public double NotchHz
    {
        get => _notchHz;
        set { _notchHz = Math.Clamp(value, 50, _sampleRate / 2.0 - 50); _notch.SetNotch(_notchHz, _sampleRate, _notchQ); }
    }

    /// <summary>The notch width (Q): higher = narrower. Setting it re-tunes the notch in place.</summary>
    public double NotchQ
    {
        get => _notchQ;
        set { _notchQ = Math.Max(0.5, value); _notch.SetNotch(_notchHz, _sampleRate, _notchQ); }
    }

    private void RebuildBand(Biquad band, double centerHz, double gainDb)
        => band.SetPeaking(centerHz, _sampleRate, gainDb, BandQ);

    /// <summary>Clear every filter's memory (on a stream break, so no stale ringing).</summary>
    public void Reset()
    {
        _low.Reset(); _mid.Reset(); _high.Reset(); _notch.Reset();
    }

    /// <summary>
    /// Process one buffer of mono audio in place: each sample through low → mid → high, then
    /// the notch when enabled.
    /// </summary>
    public void Process(float[] audio)
    {
        if (audio.Length == 0) return;
        bool notch = _notchEnabled;
        for (int i = 0; i < audio.Length; i++)
        {
            float s = _high.ProcessSample(_mid.ProcessSample(_low.ProcessSample(audio[i])));
            if (notch) s = _notch.ProcessSample(s);
            audio[i] = s;
        }
    }
}
