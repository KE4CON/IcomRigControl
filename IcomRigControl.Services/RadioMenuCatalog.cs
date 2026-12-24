using System.Reflection;
using System.Text.Json;
using IcomRigControl.CivEngine;
using IcomRigControl.RigModel;

namespace IcomRigControl.Services;

/// One SET-menu item (command 1A 05) as read from a per-radio catalog. The command bytes,
/// value type and range are grounded in the radio's own CI-V reference; see
/// IcomRigControl.CivEngine/SetItems/README.md.
public sealed record SetItemDef(
    string Item,          // printed 4-hex item number, e.g. "0022"
    byte Hi,              // item high byte
    byte Lo,              // item low byte
    string Category,      // SET-menu category (Function, Display, Connectors, …)
    string? Subpath,      // finer grouping / mode context, if any
    string Name,          // display name
    string Type,          // toggle | enum | signed | level | pair | offset | deferred | other
    int[]? Range,         // [min,max] for signed/enum/level; null otherwise
    IReadOnlyDictionary<int, string>? Options, // code→label for enum/toggle (field A for pair)
    string DataRaw,       // the reference's raw Data column (provenance)
    bool ReadOnly,
    bool Deferred,        // catalogued but hidden from the v1 screen
    int CivPage,
    // For "pair" items (two BCD fields in one command, e.g. RX HPF/LPF, TX passband edges):
    IReadOnlyDictionary<int, string>? OptionsB = null, // code→label for the second field
    string? LabelA = null,  // caption for field A (byte 0), e.g. "HPF"
    string? LabelB = null,  // caption for field B (byte 1), e.g. "LPF"
    int EdgeBytes = 3)      // "edges" items: BCD bytes per edge (IC-7300 / MK2: 3; IC-705: 4)
{
    public bool Editable => !ReadOnly && !Deferred && Type is "toggle" or "enum" or "signed" or "level" or "pair" or "offset" or "color" or "edges";
    public int Min => Range is { Length: >= 1 } ? Range[0] : 0;
    public int Max => Range is { Length: >= 2 } ? Range[1] : 0;
}

/// Loads the SET-menu item catalog for one radio model from the embedded per-radio JSON
/// (the single source of truth), and coerces a value to/from the CI-V bytes by the item's
/// type. The Transceiver stays type-agnostic (it moves raw bytes); this service is the one
/// place that knows an item's type, so adding an item is a JSON edit, not code.
public sealed class RadioMenuCatalog
{
    public RadioModel Model { get; }
    public string ModelName { get; }
    public string CivAddress { get; }
    public string Source { get; }
    public IReadOnlyList<SetItemDef> Items { get; }

    private RadioMenuCatalog(RadioModel model, string modelName, string civAddress, string source,
                             IReadOnlyList<SetItemDef> items)
    {
        Model = model; ModelName = modelName; CivAddress = civAddress; Source = source; Items = items;
    }

    /// The items the v1 screen shows (editable, not deferred), in catalog order.
    public IEnumerable<SetItemDef> ActiveItems => Items.Where(i => !i.Deferred);

    /// Active items grouped by category, preserving first-seen category order.
    public IEnumerable<IGrouping<string, SetItemDef>> ByCategory =>
        ActiveItems.GroupBy(i => i.Category);

    private static string FileFor(RadioModel model) => model switch
    {
        RadioModel.IC705      => "set-items.ic705.json",
        RadioModel.IC7300MK2  => "set-items.ic7300mk2.json",
        _                     => "set-items.ic7300.json",
    };

    /// Load the catalog for the given radio from its embedded JSON resource.
    public static RadioMenuCatalog Load(RadioModel model)
    {
        var file = FileFor(model);
        var asm = typeof(BcdCodec).Assembly; // the CivEngine assembly that embeds the catalogs
        var name = Array.Find(asm.GetManifestResourceNames(), n => n.EndsWith(file, StringComparison.Ordinal))
                   ?? throw new InvalidOperationException($"Embedded SET-menu catalog '{file}' not found.");
        using var stream = asm.GetManifestResourceStream(name)!;
        using var doc = JsonDocument.Parse(stream);
        var root = doc.RootElement;

        var items = new List<SetItemDef>();
        foreach (var e in root.GetProperty("items").EnumerateArray())
        {
            Dictionary<int, string>? options = null;
            if (e.TryGetProperty("options", out var opt) && opt.ValueKind == JsonValueKind.Object)
            {
                options = new Dictionary<int, string>();
                foreach (var p in opt.EnumerateObject())
                    if (int.TryParse(p.Name, out var code)) options[code] = p.Value.GetString() ?? "";
            }
            int[]? range = null;
            if (e.TryGetProperty("range", out var rg) && rg.ValueKind == JsonValueKind.Array)
                range = rg.EnumerateArray().Select(x => x.GetInt32()).ToArray();

            Dictionary<int, string>? optionsB = null;
            if (e.TryGetProperty("optionsB", out var optb) && optb.ValueKind == JsonValueKind.Object)
            {
                optionsB = new Dictionary<int, string>();
                foreach (var p in optb.EnumerateObject())
                    if (int.TryParse(p.Name, out var code)) optionsB[code] = p.Value.GetString() ?? "";
            }

            items.Add(new SetItemDef(
                Item: e.GetProperty("item").GetString() ?? "",
                Hi: ParseByte(e, "itemHi"),
                Lo: ParseByte(e, "itemLo"),
                Category: Str(e, "category") ?? "Other",
                Subpath: Str(e, "subpath"),
                Name: Str(e, "name") ?? "",
                Type: Str(e, "type") ?? "other",
                Range: range,
                Options: options,
                DataRaw: Str(e, "dataRaw") ?? "",
                ReadOnly: Bool(e, "readOnly"),
                Deferred: Bool(e, "deferred"),
                CivPage: e.TryGetProperty("civPage", out var cp) && cp.ValueKind == JsonValueKind.Number ? cp.GetInt32() : 0,
                OptionsB: optionsB,
                LabelA: Str(e, "labelA"),
                LabelB: Str(e, "labelB"),
                EdgeBytes: e.TryGetProperty("edgeBytes", out var eb) && eb.ValueKind == JsonValueKind.Number ? eb.GetInt32() : 3));
        }

        return new RadioMenuCatalog(
            model,
            Str(root, "model") ?? model.ToString(),
            Str(root, "civAddress") ?? "",
            Str(root, "source") ?? "",
            items);
    }

    private static string? Str(JsonElement e, string n) =>
        e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    private static bool Bool(JsonElement e, string n) =>
        e.TryGetProperty(n, out var v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False && v.GetBoolean();
    private static byte ParseByte(JsonElement e, string n)
    {
        var s = Str(e, n) ?? "0";
        s = s.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? s[2..] : s;
        return Convert.ToByte(s, 16);
    }

    // ── value ⇄ CI-V bytes, by the item's type ───────────────────────────────
    // The screen holds a plain value per item (bool / int code / signed int / 0-255 level);
    // these turn it into the bytes the radio wants, and the radio's reply bytes back.

    /// Encode a screen value to the CI-V value bytes for this item.
    public static byte[] Encode(SetItemDef def, int value) => def.Type switch
    {
        "toggle" => new[] { (byte)(value != 0 ? 1 : 0) },
        // Enum codes and signed steps are ONE BCD byte, like every 1A 05 value in Icom's tables
        // ("00 ~ 20" means BCD 0x00..0x20). Before 2026-12-24 they were sent as plain binary, so any
        // value of 10 or more went out wrong (VOX delay 15 as 0x0F instead of 0x15). Hamlib's icom.c
        // also BCD-encodes these (community, second source).
        "enum"   => new[] { ToBcd(value) },
        "signed" => new[] { ToBcd(Math.Clamp(value + 5, 0, 10)) }, // -5..+5 ⇒ BCD 00..10
        "level"  => BcdCodec.EncodeLevel(Math.Clamp(value, 0, 255)),
        "offset" => BcdCodec.EncodeSplitOffsetKhz(value),         // signed kHz, ±9999
        _        => throw new InvalidOperationException($"Item {def.Item} ({def.Type}) is not writable."),
    };

    /// Decode the radio's value bytes to the screen value for this item.
    /// Returns null when the bytes don't fit the item's type (defensive).
    public static int? Decode(SetItemDef def, ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length == 0) return null;
        return def.Type switch
        {
            "toggle" => bytes[0] != 0 ? 1 : 0,
            "enum"   => FromBcd(bytes[0]),
            "signed" => FromBcd(bytes[0]) - 5,              // BCD 00..10 ⇒ -5..+5
            "level"  => bytes.Length >= 2 ? BcdCodec.DecodeLevel(bytes) : null,
            "offset" => BcdCodec.DecodeSplitOffsetKhz(bytes),      // 4 bytes ⇒ signed kHz
            _        => null,
        };
    }

    // ── "color" items: R, G, B, each a 2-byte BCD 0000-0255 (six bytes) ──────────────
    // IC-705 CI-V Reference p.20 "Color settings" and IC-7300MK2 CI-V Reference p.22 "Color
    // setting": byte ①② red, ③④ green, ⑤⑥ blue, the same 2-byte BCD as a level.

    /// Encode a color to its six CI-V bytes (each part clamped to 0-255).
    // ── "edges" items: band-scope edges (IC-7300 manual 11a p.19-9, MK2 CI-V ref p.22: three bytes per
    // edge; IC-705 CI-V ref p.20: four). Lower edge then higher edge, each in kHz, BCD low digit first:
    // byte 1 = 1 kHz | 0 (the 100 Hz digit is fixed 0), byte 2 = 100 kHz | 10 kHz, byte 3 = 10 MHz | 1 MHz,
    // byte 4 (IC-705 only) = 0 (1 GHz, fixed) | 100 MHz. Example, 3 bytes: 7.000-7.300 MHz -> 00 00 07 00 30 07.
    public static byte[] EncodeEdgeKhz(int khz, int edgeBytes)
    {
        int k = Math.Max(0, khz);
        int D(int place) => k / place % 10;
        var b = new List<byte> { (byte)(D(1) << 4), (byte)((D(100) << 4) | D(10)), (byte)((D(10_000) << 4) | D(1_000)) };
        if (edgeBytes >= 4) b.Add((byte)D(100_000));
        return b.ToArray();
    }

    public static int DecodeEdgeKhz(ReadOnlySpan<byte> b)
    {
        int k = (b[0] >> 4) + (b[1] & 0x0F) * 10 + (b[1] >> 4) * 100 + (b[2] & 0x0F) * 1_000 + (b[2] >> 4) * 10_000;
        if (b.Length >= 4) k += (b[3] & 0x0F) * 100_000;
        return k;
    }

    public static byte[] EncodeEdges(SetItemDef def, int lowKhz, int highKhz) =>
        EncodeEdgeKhz(lowKhz, def.EdgeBytes).Concat(EncodeEdgeKhz(highKhz, def.EdgeBytes)).ToArray();

    public static (int Low, int High)? DecodeEdges(SetItemDef def, ReadOnlySpan<byte> bytes)
    {
        int n = def.EdgeBytes;
        if (bytes.Length < 2 * n) return null;
        return (DecodeEdgeKhz(bytes[..n]), DecodeEdgeKhz(bytes.Slice(n, n)));
    }

    /// Checks a lower/upper edge pair before it is sent: lower below upper, both inside the item's band.
    /// Returns null when good, else a short reason for the screen.
    public static string? CheckEdges(SetItemDef def, int lowKhz, int highKhz)
    {
        if (lowKhz >= highKhz) return "The lower edge must be below the upper edge.";
        if (lowKhz < def.Min || highKhz > def.Max)
            return $"Both edges must be between {def.Min / 1000.0:0.000} and {def.Max / 1000.0:0.000} MHz.";
        return null;
    }

    /// Reads an edge typed in MHz ("7.150", "7,150" or "7") to whole kHz.
    public static bool TryParseEdgeMhz(string? text, out int khz)
    {
        khz = 0;
        var t = (text ?? "").Trim().Replace(',', '.');
        if (!decimal.TryParse(t, System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture, out var mhz)) return false;
        if (mhz <= 0 || mhz > 1000) return false;
        khz = (int)Math.Round(mhz * 1000m);
        return true;
    }

    public static byte[] EncodeColor(int r, int g, int b) =>
        BcdCodec.EncodeLevel(Math.Clamp(r, 0, 255))
            .Concat(BcdCodec.EncodeLevel(Math.Clamp(g, 0, 255)))
            .Concat(BcdCodec.EncodeLevel(Math.Clamp(b, 0, 255))).ToArray();

    /// Decode a color item's six bytes; null when the reply is short or a part is out of range.
    public static (int R, int G, int B)? DecodeColor(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < 6) return null;
        int r = BcdCodec.DecodeLevel(bytes[..2]), g = BcdCodec.DecodeLevel(bytes.Slice(2, 2)), b = BcdCodec.DecodeLevel(bytes.Slice(4, 2));
        return r is < 0 or > 255 || g is < 0 or > 255 || b is < 0 or > 255 ? null : (r, g, b);
    }

    // ── "pair" items: two BCD fields in one command (RX HPF/LPF, TX passband edges) ──
    // Each field is a 2-digit BCD byte: HPF/LPF carry 00-25 (BCD, so 20 ⇒ 0x20), the TBW
    // edges carry 0-3 (BCD(0..3) == 0x00..0x03). Byte 0 = field A, byte 1 = field B,
    // matching the reference's diagram byte order (HPF then LPF; higher edge then lower edge).

    /// Encode a pair item's two field values to its 2 CI-V bytes.
    public static byte[] EncodePair(int a, int b) => new[] { ToBcd(a), ToBcd(b) };

    /// Decode a pair item's 2 CI-V bytes back to (field A, field B). Null if too short.
    public static (int A, int B)? DecodePair(ReadOnlySpan<byte> bytes) =>
        bytes.Length >= 2 ? (FromBcd(bytes[0]), FromBcd(bytes[1])) : null;

    private static byte ToBcd(int n) { n = Math.Clamp(n, 0, 99); return (byte)(((n / 10) << 4) | (n % 10)); }
    private static int FromBcd(byte b) => ((b >> 4) & 0x0F) * 10 + (b & 0x0F);
}
