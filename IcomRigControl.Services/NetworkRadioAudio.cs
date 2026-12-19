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

    // ---- Transmit side ----
    private NetworkTransmitEndpoint? _transmitter;

    /// Where transmit audio goes while connected (null when not connected). The UI
    /// attaches the network connection here; Services never see the engine itself.
    public NetworkTransmitEndpoint? Transmitter
    {
        get { lock (_gate) return _transmitter; }
        set { lock (_gate) _transmitter = value; }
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

/// <summary>
/// The transmit half of the network connection, as Services see it: queue 16-bit mono
/// samples at <see cref="SampleRateHz"/>; the connection sends them at real-time pace.
/// </summary>
/// <param name="SampleRateHz">Rate the radio expects.</param>
/// <param name="RadioBufferMs">Audio the radio holds before playing it; still on the air
/// after the last sample has left this computer.</param>
/// <param name="Enqueue">Queue samples for sending.</param>
/// <param name="Clear">Drop whatever has not been sent.</param>
/// <param name="QueuedSamples">Samples still waiting.</param>
/// <param name="WaitSentAsync">Completes when everything queued has been sent.</param>
public sealed record NetworkTransmitEndpoint(
    int SampleRateHz,
    int RadioBufferMs,
    Action<short[]> Enqueue,
    Action Clear,
    Func<int> QueuedSamples,
    Func<CancellationToken, Task> WaitSentAsync);

/// <summary>
/// Plays a clip (APRS, RTTY, PSK, MT63, Feld Hell, SSTV, WSPR, voice keyer) into the
/// radio's transmit audio over the network, and returns once the radio has had time to
/// play it all, so the caller's un-key comes after the last sound, as with a sound card.
/// </summary>
public sealed class NetworkAudioPlayer : IAudioPlayer
{
    private readonly NetworkRadioAudio _source;
    private CancellationTokenSource? _cts;

    public NetworkAudioPlayer(NetworkRadioAudio source) => _source = source;

    public bool IsPlaying { get; private set; }

    public async Task PlayAsync(float[] samples, int sampleRateHz, string? deviceName = null)
    {
        ArgumentNullException.ThrowIfNull(samples);
        var tx = _source.Transmitter
            ?? throw new InvalidOperationException("The radio is not connected over the network, so there is nowhere to send this audio.");
        if (samples.Length == 0) return;

        var cts = new CancellationTokenSource();
        _cts = cts;
        IsPlaying = true;
        try
        {
            var pcm = NetworkAudioConvert.ToPcm16(samples);
            tx.Enqueue(new StreamingResampler(sampleRateHz, tx.SampleRateHz).Process(pcm));
            await tx.WaitSentAsync(cts.Token);
            await Task.Delay(tx.RadioBufferMs, cts.Token); // the radio is still playing its buffer
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested) { /* Stop() */ }
        finally
        {
            IsPlaying = false;
            if (ReferenceEquals(_cts, cts)) _cts = null;
            cts.Dispose();
        }
    }

    public void Stop()
    {
        _source.Transmitter?.Clear();
        try { _cts?.Cancel(); } catch (ObjectDisposedException) { }
    }

    public List<string> GetAvailableDevices() => new() { NetworkRadioAudio.DeviceName };
}

/// <summary>
/// A live stream into the radio's transmit audio over the network (live RTTY keyboard,
/// web remote Talk). Like a sound card's buffer, it drops audio rather than fall more
/// than <see cref="MaxBacklogMs"/> behind.
/// </summary>
public sealed class NetworkAudioStreamOutput : IAudioStreamOutput
{
    public const int MaxBacklogMs = 2000;
    private readonly NetworkRadioAudio _source;
    private StreamingResampler? _resampler;
    private NetworkTransmitEndpoint? _tx;

    public NetworkAudioStreamOutput(NetworkRadioAudio source) => _source = source;

    /// Frames dropped because the radio link fell behind.
    public int DroppedFrames { get; private set; }

    public void Start(int sampleRateHz, string? deviceName = null)
    {
        _tx = _source.Transmitter
            ?? throw new InvalidOperationException("The radio is not connected over the network, so there is nowhere to send this audio.");
        _resampler = new StreamingResampler(sampleRateHz, _tx.SampleRateHz);
        DroppedFrames = 0;
    }

    public void Write(short[] pcmFrame)
    {
        if (_tx == null || _resampler == null || pcmFrame.Length == 0) return;
        var block = _resampler.Process(pcmFrame);
        if (_tx.QueuedSamples() > _tx.SampleRateHz / 1000 * MaxBacklogMs)
        {
            DroppedFrames++;
            return;
        }
        _tx.Enqueue(block);
    }

    public void Stop()
    {
        _tx?.Clear();
        _tx = null;
        _resampler = null;
    }
}

/// The player <see cref="AudioDevices.CreatePlayer"/> hands out: the computer's outputs,
/// plus the radio's network transmit audio in Network mode (by its device name).
public sealed class RoutedAudioPlayer : IAudioPlayer
{
    private readonly IAudioPlayer _local;
    private readonly IAudioPlayer _network;
    private readonly NetworkRadioAudio _source;
    private IAudioPlayer? _active;

    public RoutedAudioPlayer(IAudioPlayer local, IAudioPlayer network, NetworkRadioAudio source)
    {
        _local = local;
        _network = network;
        _source = source;
    }

    /// The computer's own output player (the platform one).
    public IAudioPlayer Local => _local;

    public bool IsPlaying => _active?.IsPlaying ?? false;

    public async Task PlayAsync(float[] samples, int sampleRateHz, string? deviceName = null)
    {
        var target = deviceName == NetworkRadioAudio.DeviceName ? _network : _local;
        _active = target;
        await target.PlayAsync(samples, sampleRateHz, target == _network ? null : deviceName);
    }

    public void Stop()
    {
        _local.Stop();
        _network.Stop();
    }

    public List<string> GetAvailableDevices()
    {
        var list = new List<string>();
        if (_source.IsOffered) list.Add(NetworkRadioAudio.DeviceName);
        list.AddRange(_local.GetAvailableDevices());
        return list;
    }
}

/// The stream output <see cref="AudioDevices.CreateStreamOutput"/> hands out.
public sealed class RoutedAudioStreamOutput : IAudioStreamOutput
{
    private readonly IAudioStreamOutput _local;
    private readonly IAudioStreamOutput _network;
    private IAudioStreamOutput? _active;

    public RoutedAudioStreamOutput(IAudioStreamOutput local, IAudioStreamOutput network)
    {
        _local = local;
        _network = network;
    }

    /// The computer's own stream output (the platform one).
    public IAudioStreamOutput Local => _local;

    public void Start(int sampleRateHz, string? deviceName = null)
    {
        _active = deviceName == NetworkRadioAudio.DeviceName ? _network : _local;
        _active.Start(sampleRateHz, _active == _network ? null : deviceName);
    }

    public void Write(short[] pcmFrame) => _active?.Write(pcmFrame);

    public void Stop()
    {
        _active?.Stop();
        _active = null;
    }
}

internal static class NetworkAudioConvert
{
    /// Float samples (-1..1) to 16-bit, clipped.
    public static short[] ToPcm16(float[] samples)
    {
        var pcm = new short[samples.Length];
        for (int i = 0; i < samples.Length; i++)
        {
            double v = samples[i] * 32767.0;
            pcm[i] = v >= short.MaxValue ? short.MaxValue : v <= short.MinValue ? short.MinValue : (short)Math.Round(v);
        }
        return pcm;
    }
}
