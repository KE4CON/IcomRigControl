using System;

namespace IcomRigControl.CivEngine;

/// <summary>
/// Off-air SSTV receive from a recording: finds the VIS header (<see cref="SstvVisDecoder"/>), so
/// the mode is detected rather than told, then reads the picture (<see cref="SstvPictureReader"/>),
/// correcting the tuning error and the sender's clock on the way. The live window uses the same two
/// classes directly, through SstvReceiveService.
/// </summary>
public static class SstvReceiver
{
    /// <summary>
    /// Audio kept from before the scan start, so that the first sync pulse can be looked for on
    /// both sides of where the VIS header says it is.
    /// </summary>
    public const double LeadInSec = 0.05;

    /// <summary>The outcome of an off-air decode attempt.</summary>
    public readonly record struct Result(bool Found, SstvModeId Mode, SstvImage? Image, int LinesDecoded);

    /// <summary>
    /// Detect the VIS header in <paramref name="samples"/> and decode the picture, as much of it as
    /// the audio holds. <see cref="Result.Found"/> is false when no supported VIS is present.
    /// </summary>
    public static Result Decode(float[] samples, int sampleRate)
    {
        var vis = SstvVisDecoder.Detect(samples, sampleRate);
        if (!vis.Found) return default;
        var (img, lines) = DecodeImage(samples, sampleRate, vis.Mode, vis.ScanStartSample, vis.OffsetHz);
        return new Result(true, vis.Mode, img, lines);
    }

    /// <summary>
    /// Decode a picture of a known mode whose first scan starts at <paramref name="scanStartSample"/>
    /// (right after the VIS header). Rows the audio does not reach stay black.
    /// </summary>
    public static (SstvImage Image, int LinesDecoded) DecodeImage(
        float[] samples, int sampleRate, SstvModeId modeId, int scanStartSample, double offsetHz = 0)
    {
        if (samples is null) throw new ArgumentNullException(nameof(samples));
        int from = Math.Clamp(scanStartSample - (int)(LeadInSec * sampleRate), 0, samples.Length);
        var reader = new SstvPictureReader(SstvMode.Get(modeId), sampleRate,
            (scanStartSample - from) / (double)sampleRate, offsetHz);
        reader.Add(samples.AsSpan(from));
        reader.Finish();
        return (reader.Draw(), reader.RowsReady);
    }
}
