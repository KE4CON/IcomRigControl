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
    public static IAudioPlayer CreatePlayer()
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
    /// The input a feature that listens to the RADIO should use. A device the user chose
    /// wins; with none chosen, Network mode means the radio's network audio and any other
    /// mode means the computer's default input. A saved choice of the network audio is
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

    public static IAudioStreamOutput CreateStreamOutput()
    {
        if (OperatingSystem.IsWindows()) return new NAudioStreamOutput();
        if (OperatingSystem.IsLinux()) return new LinuxStreamOutput(); // incl. Raspberry Pi
        return new MacStreamOutput(); // macOS (SoX `play`)
    }
}
