namespace IcomRigControl.CivEngine;

/// <summary>
/// Turns text into MFSK audio: one steady-strength tone after another with no break in phase, with the
/// idle bits and marks other programs put around a message (fldigi's mfsk.cxx, tx_process).
/// </summary>
public static class MfskModulator
{
    private const double Amplitude = 0.8;
    private const double RampSeconds = 0.005; // no click when the tone starts and stops
    private const byte StartOfText = 2, EndOfText = 4;

    /// Seconds of audio <see cref="Modulate"/> makes for this text.
    public static double Seconds(string text, MfskProfile profile) => Tones(text, profile).Count * profile.SymbolSeconds;

    public static float[] Modulate(string text, MfskProfile profile, int sampleRate = 44100)
    {
        profile.Validate();
        return Synthesize(Tones(text, profile), profile.CenterHz - profile.WidthHz / 2, profile.ToneSpacingHz,
            profile.SymbolSeconds, sampleRate);
    }

    /// One steady tone after another, with no break in phase between them.
    internal static float[] Synthesize(IReadOnlyList<int> tones, double lowestHz, double spacingHz,
        double symbolSeconds, int sampleRate)
    {
        var audio = new float[(int)(tones.Count * symbolSeconds * sampleRate)];
        double phase = 0;
        int ramp = (int)(RampSeconds * sampleRate);
        for (int i = 0; i < audio.Length; i++)
        {
            int tone = tones[Math.Min(tones.Count - 1, (int)(i / (symbolSeconds * sampleRate)))];
            double edge = Math.Min(1.0, Math.Min(i, audio.Length - 1 - i) / (double)ramp);
            audio[i] = (float)(Amplitude * edge * Math.Cos(phase));
            phase = (phase + 2 * Math.PI * (lowestHz + tone * spacingHz) / sampleRate) % (2 * Math.PI);
        }
        return audio;
    }

    /// The tone numbers sent for a message, from the first idle bits to the last.
    public static List<int> Tones(string text, MfskProfile p)
    {
        var tones = new List<int>();
        // fldigi fills its interleaver with zeros first. That sends nothing, but leaves a part symbol over.
        var encoder = new MfskCode.Encoder(p.BitsPerSymbol, p.InterleaveDepth,
            value => tones.Add(MfskCode.ToneFor(value)), filled: 2 * p.FlushBits % p.BitsPerSymbol);
        void SendCharacter(byte c) { foreach (int bit in MfskVaricode.Encode(c)) encoder.Add(bit); }

        for (int i = 0; i < p.FlushBits / 3; i++) encoder.Add(0);
        foreach (byte c in new[] { (byte)'\r', StartOfText, (byte)'\r' }) SendCharacter(c);
        foreach (char c in text.ReplaceLineEndings("\n")) SendCharacter(c < 256 ? (byte)c : (byte)'.');
        foreach (byte c in new[] { (byte)'\r', EndOfText, (byte)'\r' }) SendCharacter(c);
        encoder.Add(1);
        for (int i = 0; i < p.FlushBits; i++) encoder.Add(0);
        return tones;
    }
}
