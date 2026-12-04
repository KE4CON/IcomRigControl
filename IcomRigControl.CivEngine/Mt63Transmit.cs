using System.Collections.Generic;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Convenience that turns a line of text into complete MT63 audio: it primes the interleaver
/// with idle characters (so the first real character is fully spread across the interleave
/// depth), encodes the message, then flushes the interleaver with more idle characters (so the
/// last real character is fully transmitted), and modulates the whole thing. MT63 uses the NUL
/// character as idle. This is the single transmit path used by both the UI and the round-trip
/// test. The receiver (a later phase) is not involved here. See CLAUDE.md MT63.
/// </summary>
public static class Mt63Transmit
{
    /// <summary>
    /// Encodes and modulates <paramref name="text"/> for the given profile at the given sample
    /// rate, returning mono float audio ready to key and play. Also returns, via
    /// <paramref name="leadInSymbols"/>, how many idle symbols were prepended (the receiver/
    /// test can skip them; the audio itself already contains them).
    /// </summary>
    public static float[] TextToAudio(string text, Mt63Profile profile, int sampleRate,
        out int leadInSymbols, double amplitude = 0.5)
    {
        int il = profile.Interleave;
        leadInSymbols = il;

        var enc = new Mt63Encoder(Mt63Data.DataCarriers, il, profile.InterleavePattern);
        var symbols = new List<int[]>(text.Length + 3 * il);

        void Push(char ch)
        {
            enc.Process(ch);
            symbols.Add((int[])enc.Output.Clone());
        }

        for (int i = 0; i < il; i++) Push('\0');        // prime the interleaver
        foreach (char ch in text) Push(ch);
        for (int i = 0; i < 2 * il; i++) Push('\0');     // flush the interleaver

        var mod = new Mt63Modulator(profile, sampleRate, amplitude);
        return mod.Modulate(symbols);
    }
}
