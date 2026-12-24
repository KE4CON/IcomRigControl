using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;

namespace IcomRigControl.Services;

/// <summary>Which CTCSS tone a repeater net uses: none, an encode tone (TONE), or tone squelch (TSQL).</summary>
public enum NetToneMode
{
    None = 0,
    Tone = 1,
    ToneSquelch = 2,
}

/// <summary>
/// A net the NCO runs again and again, saved so "Go to net" can put the radio on it: the
/// net's name and NCO call, its frequency, mode and filter, and — for an FM repeater net on
/// the IC-705 — the duplex direction, offset and tone. <see cref="Schedule"/> is free text
/// ("Tuesdays 2000 local") shown beside the net; nothing acts on it. Frequencies are the
/// radio's receive (repeater output) frequency, as a repeater directory lists them.
/// Saving a setup never touches the radio; only <see cref="NetTuner"/> does, and it only tunes.
/// <see cref="Script"/> is the net's own script, read on screen (see <see cref="NetScript"/>);
/// it is only words for the NCO to read and is never sent to the radio.
/// </summary>
public record NetSetup(
    string Name,
    long FrequencyHz,
    string Mode,
    int FilterNumber = 0,
    string NetControlCall = "",
    DuplexMode Duplex = DuplexMode.Simplex,
    long OffsetHz = 0,
    NetToneMode ToneMode = NetToneMode.None,
    double ToneHz = 0,
    string Schedule = "",
    string Note = "",
    string Script = "")
{
    /// <summary>True when the setup carries repeater settings (duplex or a tone).</summary>
    public bool HasRepeaterSettings => Duplex != DuplexMode.Simplex || ToneMode != NetToneMode.None;
}

/// <summary>
/// Pure helpers for saved net setups: the choices the form offers, checking a setup against
/// the radio it will be used on, a one-line description, and the off-frequency check. No radio
/// or disk here, so all of it is unit-testable.
/// </summary>
public static class NetSetups
{
    /// <summary>
    /// How far (Hz) the radio may be from the net's frequency before the window warns that you
    /// have tuned off the net. 1 kHz is a design choice, not a value from a reference: wide
    /// enough for an NCO who nudges the dial to zero-beat a station on SSB, narrow enough to
    /// catch a band or VFO change. Changing it changes only when the warning shows.
    /// </summary>
    public const long OffFrequencyToleranceHz = 1_000;

    /// <summary>The largest repeater offset the IC-705 accepts (9.9999 MHz), as SetDuplexOffsetAsync clamps it.</summary>
    public const long MaxOffsetHz = 9_999_900;

    /// <summary>The standard CTCSS tones (Hz), EIA/TIA-603 — the same 50 the radio panel's tone pickers offer.</summary>
    public static readonly double[] StandardTones =
    {
        67.0, 69.3, 71.9, 74.4, 77.0, 79.7, 82.5, 85.4, 88.5, 91.5,
        94.8, 97.4, 100.0, 103.5, 107.2, 110.9, 114.8, 118.8, 123.0, 127.3,
        131.8, 136.5, 141.3, 146.2, 151.4, 156.7, 159.8, 162.2, 165.5, 167.9,
        171.3, 173.8, 177.3, 179.9, 183.5, 186.2, 189.9, 192.8, 196.6, 199.5,
        203.5, 206.5, 210.7, 218.1, 225.7, 229.1, 233.6, 241.8, 250.3, 254.1,
    };

    /// <summary>The modes a net can use on this radio (DV, D-STAR, is IC-705 only).</summary>
    public static IReadOnlyList<string> ModesFor(RadioModel model) => model == RadioModel.IC705
        ? new[] { "LSB", "USB", "CW", "CW-R", "RTTY", "RTTY-R", "AM", "FM", "DV" }
        : new[] { "LSB", "USB", "CW", "CW-R", "RTTY", "RTTY-R", "AM", "FM" };

    /// <summary>True when the radio has repeater (duplex) settings — the IC-705 only.</summary>
    public static bool SupportsRepeater(RadioModel model) => model == RadioModel.IC705;

    /// <summary>
    /// Checks a setup for the radio it will be used on. Errors stop it being saved (no name,
    /// a frequency the radio can't tune, a mode it doesn't have, a tone that isn't a standard
    /// CTCSS tone, an offset out of range). Warnings never block: repeater settings on a radio
    /// without duplex, or on a mode other than FM, are kept but not sent.
    /// </summary>
    public static (IReadOnlyList<string> Errors, IReadOnlyList<string> Warnings) Validate(NetSetup s, RadioModel model)
    {
        var errors = new List<string>();
        var warnings = new List<string>();
        if (string.IsNullOrWhiteSpace(s.Name)) errors.Add("Give the net a name.");
        var (min, max) = BandPlan.CoverageHz(model);
        if (s.FrequencyHz < min || s.FrequencyHz > max)
            errors.Add($"{NetLog.FormatFrequency(s.FrequencyHz)} is outside what the {BandPlan.DisplayName(model)} can tune.");
        if (!ModesFor(model).Contains((s.Mode ?? "").Trim().ToUpperInvariant()))
            errors.Add($"The {BandPlan.DisplayName(model)} has no mode \"{s.Mode}\".");
        if (s.FilterNumber is < 0 or > 3) errors.Add("The filter must be FIL1, FIL2, FIL3 or \"leave as is\".");
        if (s.OffsetHz < 0 || s.OffsetHz > MaxOffsetHz) errors.Add("The repeater offset must be between 0 and 9.9999 MHz.");
        if (s.ToneMode != NetToneMode.None && !IsStandardTone(s.ToneHz))
            errors.Add($"{s.ToneHz.ToString("0.0", CultureInfo.InvariantCulture)} Hz is not a standard CTCSS tone.");
        if (s.HasRepeaterSettings)
        {
            if (!SupportsRepeater(model))
                warnings.Add($"The {BandPlan.DisplayName(model)} has no repeater settings, so the duplex and tone are kept but not sent.");
            else if (!string.Equals(s.Mode?.Trim(), "FM", StringComparison.OrdinalIgnoreCase))
                warnings.Add("Duplex and tone are only sent in FM, so they won't be sent for this mode.");
        }
        return (errors, warnings);
    }

    /// <summary>True for one of the 50 standard CTCSS tones (to 0.05 Hz).</summary>
    public static bool IsStandardTone(double hz) => StandardTones.Any(t => Math.Abs(t - hz) < 0.05);

    /// <summary>A one-line description, e.g. "146.940.000 MHz · FM · DUP− 0.6 MHz · TSQL 100.0 Hz".</summary>
    public static string Describe(NetSetup s)
    {
        var parts = new List<string> { NetLog.FormatFrequency(s.FrequencyHz), (s.Mode ?? "").Trim().ToUpperInvariant() };
        if (s.FilterNumber is >= 1 and <= 3) parts.Add($"FIL{s.FilterNumber}");
        if (s.Duplex != DuplexMode.Simplex)
            parts.Add($"{(s.Duplex == DuplexMode.Minus ? "DUP−" : "DUP+")} {(s.OffsetHz / 1_000_000.0).ToString("0.0###", CultureInfo.InvariantCulture)} MHz");
        if (s.ToneMode != NetToneMode.None)
            parts.Add($"{(s.ToneMode == NetToneMode.Tone ? "TONE" : "TSQL")} {s.ToneHz.ToString("0.0", CultureInfo.InvariantCulture)} Hz");
        if (!string.IsNullOrWhiteSpace(s.Schedule)) parts.Add(s.Schedule.Trim());
        return string.Join(" · ", parts);
    }

    /// <summary>True when the radio is more than <see cref="OffFrequencyToleranceHz"/> away from the net. An unknown frequency (0) never warns.</summary>
    public static bool IsOffFrequency(long radioHz, long netHz)
        => radioHz > 0 && netHz > 0 && Math.Abs(radioHz - netHz) > OffFrequencyToleranceHz;

    /// <summary>Returns <paramref name="desired"/>, or "name (2)", "name (3)" … if a setup already has that name (any case).</summary>
    public static string MakeUniqueName(IEnumerable<NetSetup> existing, string desired)
        => OperatingProfiles.MakeUniqueName(existing.Select(s => s.Name), string.IsNullOrWhiteSpace(desired) ? "Net" : desired);
}

/// <summary>
/// Puts the radio on a saved net: frequency, mode and filter, then — on the IC-705 in FM —
/// the duplex direction, offset and tone. It only tunes: nothing here keys the transmitter
/// (the project's "never key from a tune or read feature" rule), so transmit inhibit and the
/// SWR guard don't come into it. Every command goes through the Transceiver's own methods.
/// Never throws: a failure comes back as a plain-language message.
/// </summary>
public static class NetTuner
{
    public static async Task<(bool Ok, string Message)> TuneAsync(Transceiver tx, NetSetup s, CancellationToken ct = default)
    {
        if (!tx.IsConnected)
            return (false, "The radio isn't connected, so it could not be set for the net. Connect it and press Go to net again.");
        try
        {
            await tx.SetFrequencyAsync(s.FrequencyHz, ct);
            await tx.SetModeAsync(s.Mode.Trim().ToUpperInvariant(), ct);
            if (s.FilterNumber is >= 1 and <= 3)
                await tx.SetFilterAsync((byte)s.FilterNumber, ct);

            string extra = "";
            bool fm = string.Equals(s.Mode.Trim(), "FM", StringComparison.OrdinalIgnoreCase);
            if (tx.HasDuplex && fm)
            {
                // Simplex nets are set to simplex too, so a repeater setting left over from an
                // earlier net never moves the transmit frequency by surprise.
                await tx.SetDuplexAsync(s.Duplex, ct);
                if (s.Duplex != DuplexMode.Simplex && s.OffsetHz > 0)
                    await tx.SetDuplexOffsetAsync(s.OffsetHz, ct);
                bool tone = s.ToneMode == NetToneMode.Tone, tsql = s.ToneMode == NetToneMode.ToneSquelch;
                if (tone) await tx.SetRepeaterToneFrequencyAsync(s.ToneHz, ct);
                if (tsql) await tx.SetToneSquelchFrequencyAsync(s.ToneHz, ct);
                await tx.SetFunctionAsync(CivCommands.FuncRepeaterTone, tone, ct);
                await tx.SetFunctionAsync(CivCommands.FuncToneSquelch, tsql, ct);
            }
            else if (s.HasRepeaterSettings)
            {
                extra = tx.HasDuplex
                    ? " Duplex and tone were not sent because the mode isn't FM."
                    : " This radio has no repeater settings, so the duplex and tone were not sent.";
            }
            return (true, $"Radio set for {s.Name}: {NetSetups.Describe(s)}.{extra} Nothing was transmitted.");
        }
        catch (OperationCanceledException)
        {
            return (false, "Tuning to the net was cancelled.");
        }
        catch (Exception ex)
        {
            return (false, $"Could not set the radio for {s.Name}: {ex.Message}");
        }
    }
}
