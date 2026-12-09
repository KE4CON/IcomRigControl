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
    string Type,          // toggle | enum | signed | level | deferred | other
    int[]? Range,         // [min,max] for signed/enum/level; null otherwise
    IReadOnlyDictionary<int, string>? Options, // code→label for enum/toggle
    string DataRaw,       // the reference's raw Data column (provenance)
    bool ReadOnly,
    bool Deferred,        // catalogued but hidden from the v1 screen
    int CivPage)
{
    public bool Editable => !ReadOnly && !Deferred && Type is "toggle" or "enum" or "signed" or "level";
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
                CivPage: e.TryGetProperty("civPage", out var cp) && cp.ValueKind == JsonValueKind.Number ? cp.GetInt32() : 0));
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
        "enum"   => new[] { (byte)Math.Clamp(value, 0, 255) },
        "signed" => new[] { (byte)Math.Clamp(value + 5, 0, 10) }, // -5..+5 ⇒ 00..10
        "level"  => BcdCodec.EncodeLevel(Math.Clamp(value, 0, 255)),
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
            "enum"   => bytes[0],
            "signed" => bytes[0] - 5,                       // 00..10 ⇒ -5..+5
            "level"  => bytes.Length >= 2 ? BcdCodec.DecodeLevel(bytes) : null,
            _        => null,
        };
    }
}
