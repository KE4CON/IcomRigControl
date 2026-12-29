namespace IcomRigControl.CivEngine;

/// <summary>
/// Turns text into Olivia or Contestia audio: the start tones other programs send, the text in whole
/// blocks, and the same tones at the end. Each tone is shaped with a raised cosine and overlaps the
/// next by half, with a random quarter-turn of phase between tones, as in fldigi's pj_mfsk.h.
/// </summary>
public static class OliviaModulator
{
    private const double Amplitude = 0.8;
    private const double MarkerToneSeconds = 2048.0 / OliviaProfile.BaseRate;
    private const int MarkerTones = 4;
    private const byte Escape = 127; // the next character has 128 added (fldigi's "8-bit" option)

    /// Seconds of audio <see cref="Modulate"/> makes for this text.
    public static double Seconds(string text, OliviaProfile profile) =>
        2 * MarkerTones * MarkerToneSeconds + (SymbolCount(text, profile) + 1) * SymbolSeconds(profile);

    public static float[] Modulate(string text, OliviaProfile profile, int sampleRate = 44100)
    {
        profile.Validate();
        var symbols = Symbols(text, profile);
        double spacing = SymbolSeconds(profile);
        int marker = (int)(MarkerTones * MarkerToneSeconds * sampleRate);
        int body = (int)((symbols.Count + 1) * spacing * sampleRate);
        var audio = new float[marker + body + marker];

        AddMarkers(audio.AsSpan(0, marker), profile, sampleRate);
        AddMarkers(audio.AsSpan(marker + body), profile, sampleRate);

        var random = new Random(symbols.Count);
        double phase = 0; // at the middle of the tone being sent
        double previous = 0;
        for (int k = 0; k < symbols.Count; k++)
        {
            double hz = (profile.FirstCarrierBin + 2 * symbols[k]) * profile.BinHz;
            if (k > 0) phase += Math.PI * spacing * (previous + hz) + (random.Next(2) == 0 ? 0.5 : -0.5) * Math.PI;
            phase %= 2 * Math.PI;
            previous = hz;

            double middle = (k + 1) * spacing;
            int first = Math.Max(0, (int)Math.Ceiling((middle - spacing) * sampleRate));
            int last = Math.Min(body - 1, (int)((middle + spacing) * sampleRate));
            for (int i = first; i <= last; i++)
            {
                double t = (double)i / sampleRate - middle;
                double shape = 0.5 * (1 + Math.Cos(Math.PI * t / spacing));
                audio[marker + i] += (float)(Amplitude * shape * Math.Cos(2 * Math.PI * hz * t + phase));
            }
        }
        return audio;
    }

    /// The characters as they are sent: line ends as carriage return, accented letters escaped (Olivia
    /// only), anything the mode has no character for as a dot.
    internal static List<byte> ToBytes(string text, bool contestia)
    {
        var bytes = new List<byte> { 0 }; // one idle character first, as fldigi sends
        foreach (char c in text.ReplaceLineEndings("\r"))
        {
            if (c < 128) bytes.Add((byte)c);
            else if (c < 256 && !contestia) { bytes.Add(Escape); bytes.Add((byte)(c - 128)); }
            else bytes.Add((byte)'.');
        }
        return bytes;
    }

    private static List<int> Symbols(string text, OliviaProfile p)
    {
        var bytes = ToBytes(text, p.Contestia);
        while (bytes.Count % p.BitsPerSymbol != 0) bytes.Add(0);
        var symbols = new List<int>();
        for (int i = 0; i < bytes.Count; i += p.BitsPerSymbol)
            symbols.AddRange(OliviaCode.EncodeBlock(p, bytes.GetRange(i, p.BitsPerSymbol).ToArray()));
        return symbols;
    }

    private static int SymbolCount(string text, OliviaProfile p) =>
        (ToBytes(text, p.Contestia).Count + p.BitsPerSymbol - 1) / p.BitsPerSymbol * p.SymbolsPerBlock;

    private static double SymbolSeconds(OliviaProfile p) => (double)p.SymbolSpacing / OliviaProfile.BaseRate;

    /// Low edge, high edge, low edge, high edge: shows the listener where the signal sits.
    private static void AddMarkers(Span<float> audio, OliviaProfile p, int sampleRate)
    {
        int length = audio.Length / MarkerTones;
        for (int tone = 0; tone < MarkerTones; tone++)
        {
            double hz = p.CenterHz + (tone % 2 == 0 ? -0.5 : 0.5) * p.BandwidthHz;
            int ramp = length / 8;
            for (int i = 0; i < length; i++)
            {
                int edge = Math.Min(i, length - 1 - i);
                double shape = edge >= ramp ? 1 : 0.5 * (1 - Math.Cos(Math.PI * edge / ramp));
                audio[tone * length + i] = (float)(Amplitude * shape * Math.Cos(2 * Math.PI * hz * i / sampleRate));
            }
        }
    }
}
