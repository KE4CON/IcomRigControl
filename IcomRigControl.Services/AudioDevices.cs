namespace IcomRigControl.Services;

/// <summary>
/// The single place that picks the right platform audio implementation, so every
/// construction site stays platform-correct (see CLAUDE.md's cross-platform
/// lesson — a hardcoded `new NAudioPlayer()` once crashed macOS). Windows uses
/// NAudio, macOS/Linux shell out to afplay/aplay/arecord, and the Pi is covered
/// by the Linux path.
/// </summary>
public static class AudioDevices
{
    /// The computer's outputs, plus the radio's network transmit audio in Network mode.
    public static IAudioPlayer CreatePlayer() =>
        new RoutedAudioPlayer(CreateLocalPlayer(),
            new NetworkAudioPlayer(NetworkRadioAudio.Shared), NetworkRadioAudio.Shared);

    private static IAudioPlayer CreateLocalPlayer()
    {
        if (OperatingSystem.IsWindows()) return new NAudioPlayer();
        if (OperatingSystem.IsMacOS()) return new MacAudioPlayer();
        return new LinuxAudioPlayer(); // Linux / Raspberry Pi
    }

    /// The computer's inputs, plus the radio's network audio in Network mode
    /// (see <see cref="NetworkRadioAudio"/>).
    public static IAudioCapture CreateCapture() =>
        new RoutedAudioCapture(CreateLocalCapture(),
            new NetworkAudioCapture(NetworkRadioAudio.Shared), NetworkRadioAudio.Shared);

    /// <summary>
    /// The audio device a feature that listens to or talks to the RADIO should use (the
    /// radio-audio input, or the transmit-audio output). A device the user chose wins;
    /// with none chosen, Network mode means the radio's network audio and any other mode
    /// means the computer's default device. A saved choice of the network audio is
    /// ignored outside Network mode (there is no network audio then).
    /// </summary>
    public static string? RadioAudioDevice(AppSettings settings, string? chosen)
    {
        bool network = settings.ConnectionMode == "Network";
        if (string.IsNullOrWhiteSpace(chosen)) return network ? NetworkRadioAudio.DeviceName : null;
        if (chosen == NetworkRadioAudio.DeviceName && !network) return null;
        return chosen;
    }

    private static IAudioCapture CreateLocalCapture()
    {
        if (OperatingSystem.IsWindows()) return new NAudioCapture();
        if (OperatingSystem.IsLinux()) return new LinuxAudioCapture(); // incl. Raspberry Pi
        return new MacAudioCapture(); // macOS (SoX `rec`)
    }

    /// The computer's outputs, plus the radio's network transmit audio in Network mode.
    public static IAudioStreamOutput CreateStreamOutput() =>
        new RoutedAudioStreamOutput(CreateLocalStreamOutput(), new NetworkAudioStreamOutput(NetworkRadioAudio.Shared));

    private static IAudioStreamOutput CreateLocalStreamOutput()
    {
        if (OperatingSystem.IsWindows()) return new NAudioStreamOutput();
        if (OperatingSystem.IsLinux()) return new LinuxStreamOutput(); // incl. Raspberry Pi
        return new MacStreamOutput(); // macOS (SoX `play`)
    }
}
