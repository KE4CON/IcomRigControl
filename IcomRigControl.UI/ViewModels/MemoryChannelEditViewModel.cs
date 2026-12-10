using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using IcomRigControl.RigModel;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// An EDITABLE row in the Memory Channel Editor.
///
/// The domain model <see cref="MemoryChannel"/> is an immutable positional record
/// (Layer 2 / RigModel), so it cannot be two-way bound to text boxes directly. This
/// UI-layer wrapper holds each field as a mutable, bindable property (the operator
/// types into it), and converts to/from the immutable record:
///   • <see cref="FromModel"/> — fill a row from a channel read off the radio or an
///     ICS-205 import (Hz → a friendly MHz string, tone Hz → a picker label);
///   • <see cref="ToModel"/> — parse the typed fields back into a <see cref="MemoryChannel"/>
///     ready to write, using the same forgiving frequency parser as the main VFO box,
///     or return null with a plain-language reason when a field cannot be read.
///
/// Frequencies are shown and entered in MHz (e.g. 146.520). Tones are chosen from the
/// standard CTCSS list (or "None"). The channel NAME is an app-side label — the current
/// CI-V memory write (select-then-live-edit) sends RX freq, mode, tones and split, but
/// not the name (that needs the 1A 00 bulk write); see <see cref="MemoryChannel"/>.
/// </summary>
public partial class MemoryChannelEditViewModel : ObservableObject
{
    /// Modes the editor offers — the tokens Transceiver.StringToModeCode accepts, so a
    /// channel read back from the radio never loses its mode in the picker. DV (D-STAR)
    /// is IC-705-only; it is excluded on the HF-only 7300/MK2 (capability-accurate UI).
    public static readonly IReadOnlyList<string> ModesWithDv = new[]
    {
        "LSB", "USB", "AM", "CW", "CW-R", "RTTY", "RTTY-R", "FM", "DV",
    };
    public static readonly IReadOnlyList<string> ModesNoDv = new[]
    {
        "LSB", "USB", "AM", "CW", "CW-R", "RTTY", "RTTY-R", "FM",
    };

    /// Tone picker options: "None" plus the standard EIA/TIA-603 CTCSS frequencies
    /// (reusing the one shared list, ToneFrequencyViewModel.StandardTones).
    public const string NoTone = "None";
    public static readonly IReadOnlyList<string> ToneOptions =
        new[] { NoTone }
            .Concat(ToneFrequencyViewModel.StandardTones.Select(t => t.ToString("0.0", CultureInfo.InvariantCulture)))
            .ToArray();

    [ObservableProperty] private int _channelNumber;
    [ObservableProperty] private string _rxFrequencyInput = string.Empty;
    [ObservableProperty] private string _txFrequencyInput = string.Empty;
    [ObservableProperty] private string _mode = "USB";
    [ObservableProperty] private string _name = string.Empty;
    [ObservableProperty] private string _rxTone = NoTone;
    [ObservableProperty] private string _txTone = NoTone;

    /// True only for the IC-705 — gates DV in the mode picker (capability-accurate UI).
    public bool SupportsDv { get; init; }

    // Bound by the ComboBoxes in the row template.
    public IReadOnlyList<string> ModeOptions => SupportsDv ? ModesWithDv : ModesNoDv;
    public IReadOnlyList<string> ToneList => ToneOptions;

    /// A row with no RX frequency and no name is "blank" — an unfilled placeholder
    /// (e.g. from "Add Channel"); Write skips it instead of reporting an error.
    public bool IsBlank =>
        string.IsNullOrWhiteSpace(RxFrequencyInput) && string.IsNullOrWhiteSpace(Name);

    private static string FormatMhz(long hz) =>
        (hz / 1_000_000.0).ToString("0.######", CultureInfo.InvariantCulture);

    private static string ToneToLabel(double? tone) =>
        tone is > 0 ? tone.Value.ToString("0.0", CultureInfo.InvariantCulture) : NoTone;

    private static double? LabelToTone(string? label) =>
        string.IsNullOrWhiteSpace(label) || label == NoTone
            ? null
            : double.TryParse(label, NumberStyles.Float, CultureInfo.InvariantCulture, out var t) ? t : null;

    /// Build an editable row from an immutable channel (radio read / ICS-205 import).
    /// <paramref name="supportsDv"/> is true only for the IC-705 (gates the DV mode option).
    public static MemoryChannelEditViewModel FromModel(MemoryChannel ch, bool supportsDv) => new()
    {
        SupportsDv = supportsDv,
        ChannelNumber = ch.ChannelNumber,
        RxFrequencyInput = ch.FrequencyHz > 0 ? FormatMhz(ch.FrequencyHz) : string.Empty,
        TxFrequencyInput = ch.TxFrequencyHz is { } tx && tx > 0 ? FormatMhz(tx) : string.Empty,
        Mode = string.IsNullOrWhiteSpace(ch.Mode) ? "USB" : ch.Mode,
        Name = ch.Name ?? string.Empty,
        RxTone = ToneToLabel(ch.RxToneHz),
        TxTone = ToneToLabel(ch.TxToneHz),
    };

    /// Parse the typed fields back into an immutable channel ready to write. Returns
    /// null (and sets <paramref name="error"/> to a plain-language reason) when the RX
    /// or TX frequency cannot be read. Frequencies use the same forgiving parser as the
    /// main VFO box (MHz like 146.52, or a full Hz/kHz number).
    public MemoryChannel? ToModel(long minHz, long maxHz, out string? error)
    {
        error = null;

        long? rx = FrequencyEntry.ParseToHz(RxFrequencyInput, minHz, maxHz);
        if (rx is not long rxHz || rxHz <= 0)
        {
            error = $"Channel {ChannelNumber}: enter a valid RX frequency in MHz (for example 146.520).";
            return null;
        }

        long? txHz = null;
        if (!string.IsNullOrWhiteSpace(TxFrequencyInput))
        {
            if (FrequencyEntry.ParseToHz(TxFrequencyInput, minHz, maxHz) is not long tx)
            {
                error = $"Channel {ChannelNumber}: couldn't read the TX frequency \"{TxFrequencyInput}\" (try MHz, e.g. 146.520).";
                return null;
            }
            txHz = tx;
        }

        string mode = string.IsNullOrWhiteSpace(Mode) ? "USB" : Mode;
        return new MemoryChannel(ChannelNumber, rxHz, mode, Name ?? string.Empty,
            txHz, LabelToTone(RxTone), LabelToTone(TxTone));
    }
}
