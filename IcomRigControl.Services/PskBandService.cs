using System.Text.RegularExpressions;
using IcomRigControl.CivEngine;

namespace IcomRigControl.Services;

/// <summary>One line of the many-signals list, as it stands now.</summary>
public sealed record PskBandLine(int Id, double FrequencyHz, bool IsHeard, double QuietSeconds, string Text)
{
    /// How far back a CQ still counts as calling now.
    private const int CqLetters = 200;
    private const double CqSeconds = 60;

    /// The end of the text on one line, for the list.
    public string Tail(int length)
    {
        string one = string.Join(' ', Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return one.Length <= length ? one : "…" + one[^(length - 1)..];
    }

    /// True when the station has sent CQ (a general call) lately.
    public bool IsCallingCq =>
        QuietSeconds < CqSeconds &&
        Regex.IsMatch(Text.Length > CqLetters ? Text[^CqLetters..] : Text, @"\bCQ\b", RegexOptions.IgnoreCase);
}

/// <summary>
/// Reads every PSK31 (or PSK63) signal in the radio's receive audio at once with a PskBand, and raises the
/// whole list about twice a second. Receive only. A bad chunk of audio is recorded, never thrown to the
/// capture thread.
/// </summary>
public sealed class PskBandService
{
    private const double UpdateSeconds = 0.5;

    private readonly IAudioCapture _capture;
    private readonly PskProfile _speed;
    private readonly int _sampleRate;
    private readonly object _lock = new();
    private PskBand? _band;
    private int _sinceUpdate;

    public bool IsReceiving { get; private set; }
    public string? LastError { get; private set; }

    /// Raised about twice a second with every listed signal, lowest tone first.
    public event EventHandler<IReadOnlyList<PskBandLine>>? Updated;

    public PskBandService(IAudioCapture capture, PskProfile speed, int sampleRateHz = 44100)
    {
        _capture = capture;
        _speed = speed;
        _sampleRate = sampleRateHz;
    }

    public void Start(string? deviceName = null)
    {
        Stop();
        lock (_lock) _band = new PskBand(_speed, _sampleRate);
        _capture.SamplesCaptured += OnSamplesCaptured;
        _capture.Start(_sampleRate, deviceName);
        IsReceiving = true;
    }

    /// Empties the list; stations still sending come back in a new line.
    public void Clear()
    {
        lock (_lock) _band?.Clear();
    }

    private void OnSamplesCaptured(object? sender, short[] samples)
    {
        try
        {
            var audio = new float[samples.Length];
            for (int i = 0; i < samples.Length; i++) audio[i] = samples[i] / 32768f;

            List<PskBandLine> lines;
            lock (_lock)
            {
                if (_band is null) return;
                _band.Feed(audio);
                _sinceUpdate += samples.Length;
                if (_sinceUpdate < UpdateSeconds * _sampleRate) return;
                _sinceUpdate = 0;
                lines = _band.Signals
                    .Select(s => new PskBandLine(s.Id, s.FrequencyHz, s.IsHeard, s.QuietSeconds, s.Text)).ToList();
            }
            Updated?.Invoke(this, lines);
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
        }
    }

    public void Stop()
    {
        _capture.SamplesCaptured -= OnSamplesCaptured;
        try { _capture.Stop(); } catch (Exception ex) { LastError = ex.Message; }
        lock (_lock) _band = null;
        IsReceiving = false;
    }
}
