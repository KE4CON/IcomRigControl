namespace IcomRigControl.CivEngine;

/// <summary>
/// Turns text into DominoEX or THOR audio, with the idle characters and marks other programs put around a
/// message (tx_process in fldigi's dominoex.cxx and thor.cxx).
/// </summary>
public static class IfkModulator
{
    private const byte Idle = 0, StartOfText = 2, EndOfText = 4;
    private const int IdlesAtEnd = 4;
    private const int ThorLeadIn = 16;

    /// The nibbles of DominoEX's idle character, secondary NUL in fldigi's table.
    private static readonly int[] DominoIdle = [6, 15, 9];

    /// Seconds of audio <see cref="Modulate"/> makes for this text.
    public static double Seconds(string text, IfkProfile profile) => Tones(text, profile).Count * profile.SymbolSeconds;

    public static float[] Modulate(string text, IfkProfile profile, int sampleRate = 44100)
    {
        profile.Validate();
        return MfskModulator.Synthesize(Tones(text, profile), profile.LowestToneHz, profile.ToneSpacingHz,
            profile.SymbolSeconds, sampleRate);
    }

    /// The tone numbers sent for a message.
    public static List<int> Tones(string text, IfkProfile p)
    {
        var tones = new List<int>();
        int tone = 0;
        void Send(int nibble)
        {
            tone = (tone + 2 + nibble) % IfkProfile.Tones;
            tones.Add(tone);
        }

        Action<byte> send;
        Action idle;
        if (p.Coded)
        {
            var encoder = new MfskCode.Encoder(4, p.InterleaveDepth, Send);
            send = c => { foreach (int bit in MfskVaricode.Encode(c)) encoder.Add(bit); };
            idle = () => send(Idle);
            for (int i = 0; i < ThorLeadIn; i++) Send(0);
        }
        else
        {
            send = c => { foreach (int nibble in DominoVaricode.Encode(c)) Send(nibble); };
            idle = () => { foreach (int nibble in DominoIdle) Send(nibble); };
        }

        byte[] start = p.HasMarks ? [(byte)'\r', StartOfText, (byte)'\r'] : [(byte)'\r'];
        byte[] end = p.HasMarks ? [(byte)'\r', EndOfText, (byte)'\r'] : [(byte)'\r'];
        idle();
        foreach (byte c in start) send(c);
        foreach (char c in text.ReplaceLineEndings("\n")) send(c < 256 ? (byte)c : (byte)'.');
        foreach (byte c in end) send(c);
        for (int i = 0; i < IdlesAtEnd; i++) idle();
        return tones;
    }
}
