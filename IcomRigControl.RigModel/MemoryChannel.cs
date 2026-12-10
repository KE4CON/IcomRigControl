namespace IcomRigControl.RigModel;

/// <summary>
/// Represents one memory channel (1-99).
///
/// The core fields (channel number, RX frequency, mode, name) are what the
/// radio stores and what CI-V command 1Ah 00h reads/writes. The optional
/// fields (TX frequency, CTCSS tones) carry the extra information an ICS-205
/// Incident Radio Communications Plan contains — split/repeater transmit
/// frequency and sub-audible tones. They are held in the app-side plan and
/// shown in the editor; see <see cref="HasSplit"/> and the Ics205Importer.
///
/// NOTE: the CI-V memory WRITE (Transceiver.WriteMemoryChannelAsync) sends RX
/// frequency + mode, and — for channels that carry them — the repeater (PL) TX
/// tone, the RX tone squelch, and the split/TX frequency. It does NOT send the
/// channel NAME (that needs the 1A 00 bulk-memory write); the Name is an app-side
/// label here. Whether these select-then-live-edits persist into the selected
/// memory on the physical radio is still pending real-hardware confirmation.
/// </summary>
public record MemoryChannel(
    int ChannelNumber,
    long FrequencyHz,
    string Mode,
    string Name,
    long? TxFrequencyHz = null,
    double? RxToneHz = null,
    double? TxToneHz = null
)
{
    /// True when a distinct transmit frequency is set (a split or repeater pair).
    public bool HasSplit => TxFrequencyHz is { } tx && tx != FrequencyHz && tx > 0;

    /// True when any CTCSS sub-audible tone is set (RX or TX).
    public bool HasTone => RxToneHz is > 0 || TxToneHz is > 0;

    /// The transmit frequency for display: the TX frequency when a split is set,
    /// otherwise blank (simplex transmits on the receive frequency).
    public string TxFrequencyDisplay => HasSplit ? TxFrequencyHz!.Value.ToString() : string.Empty;

    /// A short CTCSS-tone summary for display: "107.2" when RX and TX match (or
    /// only one is set), "R100.0/T107.2" when they differ, or blank for none.
    public string ToneDisplay => (RxToneHz, TxToneHz) switch
    {
        ({ } r, { } t) when r == t => $"{t:0.0}",
        ({ } r, { } t) => $"R{r:0.0}/T{t:0.0}",
        (null, { } t) => $"{t:0.0}",
        ({ } r, null) => $"R{r:0.0}",
        _ => string.Empty,
    };

    /// A blank/unprogrammed channel placeholder.
    public static MemoryChannel Empty(int channelNumber) =>
        new(channelNumber, 0, "USB", string.Empty);
}
