namespace IcomRigControl.Services;

/// <summary>
/// Reads a 16-bit mono PCM WAV file back into float samples — the inverse of
/// <see cref="WavWriter"/>. Pure managed code (no audio library), so it works on
/// Windows, macOS, Linux, and the Pi. It walks the RIFF chunks rather than assuming a
/// fixed 44-byte header, so it also reads WAVs recorded by other tools as long as they
/// are PCM, one channel, 16-bit. Used by the Voice Keyer to play a recorded message
/// through the radio's transmit audio. See CLAUDE.md Voice Keyer.
/// </summary>
public static class WavAudio
{
    /// <summary>A decoded mono WAV: its samples in [-1, 1] and the sample rate in Hz.</summary>
    public readonly record struct Pcm(float[] Samples, int SampleRateHz);

    /// Reads <paramref name="path"/> as 16-bit mono PCM. Throws a clear
    /// <see cref="InvalidDataException"/> if it isn't that shape.
    public static Pcm ReadPcm16Mono(string path)
    {
        byte[] b = File.ReadAllBytes(path);
        return ParsePcm16Mono(b);
    }

    /// The byte-level parser (separated so it is unit-testable without a file).
    public static Pcm ParsePcm16Mono(byte[] b)
    {
        if (b.Length < 12 ||
            b[0] != (byte)'R' || b[1] != (byte)'I' || b[2] != (byte)'F' || b[3] != (byte)'F' ||
            b[8] != (byte)'W' || b[9] != (byte)'A' || b[10] != (byte)'V' || b[11] != (byte)'E')
            throw new InvalidDataException("Not a RIFF/WAVE file.");

        int sampleRate = 0;
        short channels = 0, bits = 0, format = 0;
        int dataOffset = -1, dataLength = 0;

        // Walk the chunks: 4-byte id + 4-byte little-endian size + payload (padded to even).
        int p = 12;
        while (p + 8 <= b.Length)
        {
            string id = System.Text.Encoding.ASCII.GetString(b, p, 4);
            int size = BitConverter.ToInt32(b, p + 4);
            int payload = p + 8;
            if (size < 0 || payload + size > b.Length) size = b.Length - payload; // tolerate a bad/placeholder size

            if (id == "fmt " && size >= 16)
            {
                format = BitConverter.ToInt16(b, payload);
                channels = BitConverter.ToInt16(b, payload + 2);
                sampleRate = BitConverter.ToInt32(b, payload + 4);
                bits = BitConverter.ToInt16(b, payload + 14);
            }
            else if (id == "data")
            {
                dataOffset = payload;
                dataLength = size;
            }

            p = payload + size + (size & 1); // chunks are word-aligned
        }

        if (format != 1) throw new InvalidDataException("WAV is not uncompressed PCM.");
        if (channels != 1) throw new InvalidDataException("WAV is not mono (one channel).");
        if (bits != 16) throw new InvalidDataException("WAV is not 16-bit.");
        if (dataOffset < 0) throw new InvalidDataException("WAV has no data chunk.");

        int count = dataLength / 2;
        var samples = new float[count];
        for (int i = 0; i < count; i++)
        {
            short s = BitConverter.ToInt16(b, dataOffset + i * 2);
            samples[i] = s / 32768f;
        }
        return new Pcm(samples, sampleRate);
    }

    /// Converts float samples in [-1, 1] to 16-bit PCM (clamped), for writing with
    /// <see cref="WavWriter"/>.
    public static short[] ToPcm16(float[] samples)
    {
        var o = new short[samples.Length];
        for (int i = 0; i < samples.Length; i++)
        {
            float v = samples[i];
            v = v < -1f ? -1f : v > 1f ? 1f : v;
            o[i] = (short)Math.Round(v * 32767f);
        }
        return o;
    }

    /// One-shot convenience: write float mono samples to a WAV file.
    public static void WriteFloatMono(string path, float[] samples, int sampleRateHz) =>
        WavWriter.WriteFile(path, ToPcm16(samples), sampleRateHz);
}
