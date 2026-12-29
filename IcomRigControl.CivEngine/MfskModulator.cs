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
        var tones = Tones(text, profile);
        var audio = new float[(int)(tones.Count * profile.SymbolSeconds * sampleRate)];
        double lowest = profile.CenterHz - profile.WidthHz / 2, phase = 0;
        int ramp = (int)(RampSeconds * sampleRate);
        for (int i = 0; i < audio.Length; i++)
        {
            int tone = tones[Math.Min(tones.Count - 1, (int)(i / (profile.SymbolSeconds * sampleRate)))];
            double edge = Math.Min(1.0, Math.Min(i, audio.Length - 1 - i) / (double)ramp);
            audio[i] = (float)(Amplitude * edge * Math.Cos(phase));
            phase = (phase + 2 * Math.PI * (lowest + tone * profile.ToneSpacingHz) / sampleRate) % (2 * Math.PI);
        }
        return audio;
    }

    /// The tone numbers sent for a message, from the first idle bits to the last.
    public static List<int> Tones(string text, MfskProfile p)
    {
        var tones = new List<int>();
        var interleaver = new MfskCode.Interleaver(p.BitsPerSymbol, p.InterleaveDepth, receive: false);
        var symbol = new float[p.BitsPerSymbol];
        int register = 0;
        // fldigi fills its interleaver with zeros first. That sends nothing, but leaves a part symbol over.
        int filled = 2 * p.FlushBits % p.BitsPerSymbol;

        void Send(int bit)
        {
            register = (register << 1 | bit) & (1 << MfskCode.ConstraintLength) - 1;
            int pair = MfskCode.Output(register);
            for (int i = 0; i < 2; i++)
            {
                symbol[filled++] = pair >> i & 1;
                if (filled < symbol.Length) continue;
                interleaver.Process(symbol);
                int value = 0;
                foreach (float b in symbol) value = value << 1 | (int)b;
                tones.Add(MfskCode.ToneFor(value));
                filled = 0;
            }
        }
        void SendCharacter(byte c) { foreach (int bit in MfskVaricode.Encode(c)) Send(bit); }

        for (int i = 0; i < p.FlushBits / 3; i++) Send(0);
        foreach (byte c in new[] { (byte)'\r', StartOfText, (byte)'\r' }) SendCharacter(c);
        foreach (char c in text.ReplaceLineEndings("\n")) SendCharacter(c < 256 ? (byte)c : (byte)'.');
        foreach (byte c in new[] { (byte)'\r', EndOfText, (byte)'\r' }) SendCharacter(c);
        Send(1);
        for (int i = 0; i < p.FlushBits; i++) Send(0);
        return tones;
    }
}
