using System.Diagnostics;

namespace IcomRigControl.Services;

/// <summary>
/// The radio's receive audio when the radio is reached over its own network port
/// (Settings → Radio Connection → Network: the IC-7300MK2's Ethernet jack or the
/// IC-705's Wi-Fi). There is no sound card in that path, so this stands in for one:
/// the connection hands every block it receives to <see cref="Publish"/>, and any
/// feature that captures from <see cref="DeviceName"/> (decoders, Band DVR, RX Audio,
/// web remote listening) gets it through <see cref="NetworkAudioCapture"/>.
///
/// Layering: the UI wires the connection's audio event to <see cref="Shared"/>; Services
/// never touch the network engine itself.
/// </summary>
public sealed class NetworkRadioAudio
{
    /// The one instance the program uses. Tests make their own.
    public static NetworkRadioAudio Shared { get; } = new();

    /// The name this source has in every audio-input list.
    public const string DeviceName = "Radio over the network (Network mode)";

    private readonly object _gate = new();
    private readonly List<Action<short[], int>> _listeners = new();

    /// True while the program is in Network mode, so the input lists offer this source.
    public bool IsOffered { get; set; }

    /// When audio last arrived (UTC), or null if none has.
    public DateTime? LastAudioUtc { get; private set; }

    /// The last error a listener threw, kept so it can be shown instead of lost.
    public string? LastError { get; private set; }

    /// Hands one received block (16-bit mono at <paramref name="rateHz"/>) to every
    /// listener. Never throws back into the network receive loop.
    public void Publish(short[] samples, int rateHz)
    {
        if (samples is null || samples.Length == 0 || rateHz <= 0) return;
        LastAudioUtc = DateTime.UtcNow;
        Action<short[], int>[] listeners;
        lock (_gate) listeners = _listeners.ToArray();
        foreach (var listener in listeners)
        {
            try { listener(samples, rateHz); }
            catch (Exception ex)
            {
                LastError = ex.Message;
                Trace.WriteLine($"NetworkRadioAudio: a listener failed — {ex}");
            }
        }
    }

    internal void Subscribe(Action<short[], int> listener)
    {
        lock (_gate) _listeners.Add(listener);
    }

    internal void Unsubscribe(Action<short[], int> listener)
    {
        lock (_gate) _listeners.Remove(listener);
    }

    internal int ListenerCount
    {
        get { lock (_gate) return _listeners.Count; }
    }
}

/// <summary>
/// An <see cref="IAudioCapture"/> that "captures" the radio's network audio, converted
/// to whatever sample rate the feature asks for.
/// </summary>
public sealed class NetworkAudioCapture : IAudioCapture
{
    private readonly NetworkRadioAudio _source;
    private readonly object _gate = new();
    private StreamingResampler? _resampler;
    private int _rateHz;

    public NetworkAudioCapture(NetworkRadioAudio source) => _source = source;

    public bool IsCapturing { get; private set; }
    public event EventHandler<short[]>? SamplesCaptured;

    public void Start(int sampleRateHz, string? deviceName = null)
    {
        if (sampleRateHz <= 0) throw new ArgumentOutOfRangeException(nameof(sampleRateHz));
        if (IsCapturing) return;
        lock (_gate) { _rateHz = sampleRateHz; _resampler = null; }
        _source.Subscribe(OnAudio);
        IsCapturing = true;
    }

    public void Stop()
    {
        if (!IsCapturing) return;
        _source.Unsubscribe(OnAudio);
        IsCapturing = false;
    }

    public List<string> GetAvailableDevices() => new() { NetworkRadioAudio.DeviceName };

    private void OnAudio(short[] samples, int rateHz)
    {
        short[] block;
        lock (_gate)
        {
            if (_resampler == null || _resampler.InputRateHz != rateHz)
                _resampler = new StreamingResampler(rateHz, _rateHz);
            block = _resampler.Process(samples);
        }
        if (block.Length > 0) SamplesCaptured?.Invoke(this, block);
    }
}

/// <summary>
/// The capture <see cref="AudioDevices.CreateCapture"/> hands out: the computer's own
/// inputs, plus the radio's network audio while the program is in Network mode. Starting
/// with <see cref="NetworkRadioAudio.DeviceName"/> uses the network audio; any other
/// name (or none) uses the computer's input as before.
/// </summary>
public sealed class RoutedAudioCapture : IAudioCapture
{
    private readonly IAudioCapture _local;
    private readonly IAudioCapture _network;
    private readonly NetworkRadioAudio _source;
    private IAudioCapture? _active;

    public RoutedAudioCapture(IAudioCapture local, IAudioCapture network, NetworkRadioAudio source)
    {
        _local = local;
        _network = network;
        _source = source;
        _local.SamplesCaptured += Forward;
        _network.SamplesCaptured += Forward;
    }

    /// The computer's own input capture (the platform one).
    public IAudioCapture Local => _local;

    public bool IsCapturing => _active?.IsCapturing ?? false;
    public event EventHandler<short[]>? SamplesCaptured;

    public void Start(int sampleRateHz, string? deviceName = null)
    {
        if (IsCapturing) return;
        _active = deviceName == NetworkRadioAudio.DeviceName ? _network : _local;
        _active.Start(sampleRateHz, _active == _network ? null : deviceName);
    }

    public void Stop()
    {
        _active?.Stop();
        _active = null;
    }

    public List<string> GetAvailableDevices()
    {
        var list = new List<string>();
        if (_source.IsOffered) list.Add(NetworkRadioAudio.DeviceName);
        list.AddRange(_local.GetAvailableDevices());
        return list;
    }

    private void Forward(object? sender, short[] samples) => SamplesCaptured?.Invoke(this, samples);
}
