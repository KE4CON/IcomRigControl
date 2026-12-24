using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Data.Converters;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.RigModel;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

// The data-driven Radio Menu: one editor view-model per SET-menu item type, built from the
// selected radio's catalog (RadioMenuCatalog). Each editor writes via the generic
// Transceiver.SetSetItemAsync and updates itself from read-backs — the same _suppress
// read-back discipline as the front-panel control VMs. The window renders each by its type
// via implicit DataTemplates. Adding an item is a catalog (JSON) edit, not code.

/// Base for a single SET-menu item editor.
public abstract class SetItemViewModel : ObservableObject
{
    protected readonly Transceiver Tx;
    protected readonly SetItemDef Def;
    protected bool Suppress;

    protected SetItemViewModel(Transceiver tx, SetItemDef def) { Tx = tx; Def = def; }

    public byte Hi => Def.Hi;
    public byte Lo => Def.Lo;
    public string Name => Def.Name;
    public string ItemCode => Def.Item;
    public string? Subpath => string.IsNullOrWhiteSpace(Def.Subpath) ? null : Def.Subpath;

    /// Update the editor from the radio's value bytes, without echoing a set back.
    public abstract void ApplyBytes(byte[] bytes);

    /// Write a logical value (toggle 0/1, enum code, signed −5..+5, level raw 0-255);
    /// the catalog encodes it to the item's own bytes. Does not key the radio.
    protected Task WriteAsync(int value) =>
        Tx.SetSetItemAsync(Def.Hi, Def.Lo, RadioMenuCatalog.Encode(Def, value));

    /// Write raw value bytes (used by the compound "pair" editor). Does not key the radio.
    protected Task WriteBytesAsync(byte[] bytes) => Tx.SetSetItemAsync(Def.Hi, Def.Lo, bytes);
}

/// On/off item (type "toggle") → a ToggleButton.
public partial class ToggleItemViewModel : SetItemViewModel
{
    [ObservableProperty] private bool _isOn;
    public ToggleItemViewModel(Transceiver tx, SetItemDef def) : base(tx, def) { }

    partial void OnIsOnChanged(bool value)
    {
        if (Suppress) return;
        _ = WriteAsync(value ? 1 : 0);
    }

    public override void ApplyBytes(byte[] bytes)
    {
        var d = RadioMenuCatalog.Decode(Def, bytes);
        if (d is null) return;
        Suppress = true; IsOn = d != 0; Suppress = false;
    }
}

public record EnumOption(int Code, string Label)
{
    public override string ToString() => Label;
}

/// Choice item (type "enum") → a ComboBox of code→label options.
public partial class EnumItemViewModel : SetItemViewModel
{
    public IReadOnlyList<EnumOption> Options { get; }
    [ObservableProperty] private EnumOption? _selected;

    public EnumItemViewModel(Transceiver tx, SetItemDef def) : base(tx, def)
    {
        var list = new List<EnumOption>();
        if (def.Options is { Count: > 0 })
            foreach (var kv in def.Options.OrderBy(k => k.Key))
                list.Add(new EnumOption(kv.Key, string.IsNullOrWhiteSpace(kv.Value) ? kv.Key.ToString() : kv.Value));
        else
            for (int i = def.Min; i <= def.Max; i++) list.Add(new EnumOption(i, i.ToString()));
        Options = list;
    }

    partial void OnSelectedChanged(EnumOption? value)
    {
        if (Suppress || value is null) return;
        _ = WriteAsync(value.Code);
    }

    public override void ApplyBytes(byte[] bytes)
    {
        var d = RadioMenuCatalog.Decode(Def, bytes);
        if (d is null) return;
        Suppress = true;
        Selected = Options.FirstOrDefault(o => o.Code == d) ?? Options.FirstOrDefault();
        Suppress = false;
    }
}

/// Compound item (type "pair") → two ComboBoxes writing one 2-byte command, e.g. a receive
/// HPF/LPF pair or a transmit passband's lower/higher edge. Each field is a BCD byte.
public partial class PairItemViewModel : SetItemViewModel
{
    public string LabelA { get; }
    public string LabelB { get; }
    public IReadOnlyList<EnumOption> OptionsA { get; }
    public IReadOnlyList<EnumOption> OptionsB { get; }
    [ObservableProperty] private EnumOption? _selectedA;
    [ObservableProperty] private EnumOption? _selectedB;

    public PairItemViewModel(Transceiver tx, SetItemDef def) : base(tx, def)
    {
        LabelA = string.IsNullOrWhiteSpace(def.LabelA) ? "A" : def.LabelA!;
        LabelB = string.IsNullOrWhiteSpace(def.LabelB) ? "B" : def.LabelB!;
        OptionsA = Build(def.Options);
        OptionsB = Build(def.OptionsB);
    }

    private static IReadOnlyList<EnumOption> Build(IReadOnlyDictionary<int, string>? opts)
    {
        var list = new List<EnumOption>();
        if (opts is { Count: > 0 })
            foreach (var kv in opts.OrderBy(k => k.Key))
                list.Add(new EnumOption(kv.Key, string.IsNullOrWhiteSpace(kv.Value) ? kv.Key.ToString() : kv.Value));
        return list;
    }

    partial void OnSelectedAChanged(EnumOption? value) => WritePair();
    partial void OnSelectedBChanged(EnumOption? value) => WritePair();

    private void WritePair()
    {
        if (Suppress || SelectedA is null || SelectedB is null) return;
        _ = WriteBytesAsync(RadioMenuCatalog.EncodePair(SelectedA.Code, SelectedB.Code));
    }

    public override void ApplyBytes(byte[] bytes)
    {
        var d = RadioMenuCatalog.DecodePair(bytes);
        if (d is null) return;
        Suppress = true;
        SelectedA = OptionsA.FirstOrDefault(o => o.Code == d.Value.A) ?? SelectedA;
        SelectedB = OptionsB.FirstOrDefault(o => o.Code == d.Value.B) ?? SelectedB;
        Suppress = false;
    }
}

/// Signed trim (type "signed", −5…+5) → a small slider with a signed readout.
public partial class SignedItemViewModel : SetItemViewModel
{
    [ObservableProperty] private double _value;
    public SignedItemViewModel(Transceiver tx, SetItemDef def) : base(tx, def) { _value = def.Min; }

    public double Minimum => Def.Min;
    public double Maximum => Def.Max;
    public string ValueText { get { int v = (int)Math.Round(Value); return v > 0 ? $"+{v}" : v.ToString(); } }

    partial void OnValueChanged(double value)
    {
        OnPropertyChanged(nameof(ValueText));
        if (Suppress) return;
        _ = WriteAsync((int)Math.Round(value));
    }

    public override void ApplyBytes(byte[] bytes)
    {
        var d = RadioMenuCatalog.Decode(Def, bytes);
        if (d is null) return;
        Suppress = true; Value = d.Value; Suppress = false;
    }
}

/// Level (type "level", raw 0-255) → a 0–100% slider.
public partial class LevelItemViewModel : SetItemViewModel
{
    [ObservableProperty] private double _percent;
    public LevelItemViewModel(Transceiver tx, SetItemDef def) : base(tx, def) { }

    public string ValueText => $"{(int)Math.Round(Percent)}%";

    partial void OnPercentChanged(double value)
    {
        OnPropertyChanged(nameof(ValueText));
        if (Suppress) return;
        _ = WriteAsync((int)Math.Round(value / 100.0 * 255.0));
    }

    public override void ApplyBytes(byte[] bytes)
    {
        var d = RadioMenuCatalog.Decode(Def, bytes);
        if (d is null) return;
        Suppress = true; Percent = d.Value / 255.0 * 100.0; Suppress = false;
    }
}

/// Color (type "color": R, G, B, 0-255 each, six BCD bytes) → three sliders and a swatch.
public partial class ColorItemViewModel : SetItemViewModel
{
    [ObservableProperty] private double _red;
    [ObservableProperty] private double _green;
    [ObservableProperty] private double _blue;
    public ColorItemViewModel(Transceiver tx, SetItemDef def) : base(tx, def) { }

    public Avalonia.Media.IBrush Swatch =>
        new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.FromRgb((byte)Math.Round(Red), (byte)Math.Round(Green), (byte)Math.Round(Blue)));
    public string ValueText => $"{(int)Math.Round(Red)}, {(int)Math.Round(Green)}, {(int)Math.Round(Blue)}";

    partial void OnRedChanged(double value) => Changed();
    partial void OnGreenChanged(double value) => Changed();
    partial void OnBlueChanged(double value) => Changed();

    private void Changed()
    {
        OnPropertyChanged(nameof(Swatch));
        OnPropertyChanged(nameof(ValueText));
        if (Suppress) return;
        _ = WriteBytesAsync(RadioMenuCatalog.EncodeColor((int)Math.Round(Red), (int)Math.Round(Green), (int)Math.Round(Blue)));
    }

    public override void ApplyBytes(byte[] bytes)
    {
        var d = RadioMenuCatalog.DecodeColor(bytes);
        if (d is null) return;
        Suppress = true; Red = d.Value.R; Green = d.Value.G; Blue = d.Value.B; Suppress = false;
    }
}

/// Signed frequency offset (type "offset": the split / FM split offset, −9.999…+9.999 MHz in
/// 1 kHz steps) → a text box in MHz with a Set button.
public partial class OffsetItemViewModel : SetItemViewModel
{
    [ObservableProperty] private string _text = "";
    [ObservableProperty] private string _current = "";

    public OffsetItemViewModel(Transceiver tx, SetItemDef def) : base(tx, def) { }

    /// Parse the box (MHz, e.g. "-0.600" or "+1.6") and write it.
    [RelayCommand]
    private async Task Apply()
    {
        if (!FrequencyEntry.TryParseSplitOffsetMhz(Text, out int khz)) { Current = "Type MHz, e.g. -0.600"; return; }
        await WriteAsync(khz);
        Current = Format(khz);
        Text = "";
    }

    public static string Format(int khz) =>
        (khz < 0 ? "−" : "+") + (Math.Abs(khz) / 1000.0).ToString("0.000", CultureInfo.InvariantCulture) + " MHz";

    public override void ApplyBytes(byte[] bytes)
    {
        var d = RadioMenuCatalog.Decode(Def, bytes);
        if (d is null) return;
        Current = Format(d.Value);
    }
}

/// Band-scope edges (type "edges": lower and upper edge in one command) → two MHz boxes and Set.
/// Nothing is sent until both boxes hold a pair inside the item's band, lower below upper.
public partial class EdgesItemViewModel : SetItemViewModel
{
    [ObservableProperty] private string _lowText = "";
    [ObservableProperty] private string _highText = "";
    [ObservableProperty] private string _current = "";

    public EdgesItemViewModel(Transceiver tx, SetItemDef def) : base(tx, def) { }

    public string BandHint => $"{Def.Min / 1000.0:0.000}-{Def.Max / 1000.0:0.000} MHz";

    [RelayCommand]
    private async Task Apply()
    {
        if (!RadioMenuCatalog.TryParseEdgeMhz(LowText, out int lo) || !RadioMenuCatalog.TryParseEdgeMhz(HighText, out int hi))
        { Current = "Type both edges in MHz, e.g. 7.000"; return; }
        if (RadioMenuCatalog.CheckEdges(Def, lo, hi) is { } why) { Current = why; return; }
        await WriteBytesAsync(RadioMenuCatalog.EncodeEdges(Def, lo, hi));
        Current = Format(lo, hi);
    }

    public static string Format(int lo, int hi) =>
        (lo / 1000.0).ToString("0.000", CultureInfo.InvariantCulture) + " - " + (hi / 1000.0).ToString("0.000", CultureInfo.InvariantCulture) + " MHz";

    public override void ApplyBytes(byte[] bytes)
    {
        var d = RadioMenuCatalog.DecodeEdges(Def, bytes);
        if (d is null) return;
        Current = Format(d.Value.Low, d.Value.High);
        LowText = (d.Value.Low / 1000.0).ToString("0.000", CultureInfo.InvariantCulture);
        HighText = (d.Value.High / 1000.0).ToString("0.000", CultureInfo.InvariantCulture);
    }
}

/// A sub-section within a category (e.g. Tone Control/TBW → "RX", "TX"): items that share a
/// sub-path, shown under a small sub-header, the way the radio groups them on its own screen.
public sealed class RadioMenuSubsection
{
    public string? Name { get; }
    public bool HasName => !string.IsNullOrWhiteSpace(Name);
    public ObservableCollection<SetItemViewModel> Items { get; } = new();
    public RadioMenuSubsection(string? name) => Name = name;
}

/// One category of items (Function, Display, Connectors …), collapsible like the radio's SET
/// menu: tap the header to open it. Items are grouped into sub-sections by their sub-path.
public sealed partial class RadioMenuCategory : ObservableObject
{
    public string Name { get; }
    public ObservableCollection<RadioMenuSubsection> Subsections { get; } = new();
    [ObservableProperty] private bool _isExpanded;

    public RadioMenuCategory(string name) => Name = name;

    public int Count => Subsections.Sum(s => s.Items.Count);
    public string HeaderGlyph => IsExpanded ? "▾" : "▸";
    partial void OnIsExpandedChanged(bool value) => OnPropertyChanged(nameof(HeaderGlyph));

    [RelayCommand] private void Toggle() => IsExpanded = !IsExpanded;
}

/// The Radio Menu window's VM: loads the selected radio's catalog, builds a typed editor
/// per item grouped by category, reads every value back on open, and keeps editors in sync
/// with front-panel changes via Transceiver.SetItemChanged.
public partial class RadioMenuViewModel : ObservableObject, IDisposable
{
    private readonly Transceiver _tx;
    private readonly Dictionary<(byte Hi, byte Lo), SetItemViewModel> _byItem = new();

    public string Title { get; }
    public string Source { get; }
    public ObservableCollection<RadioMenuCategory> Categories { get; } = new();

    [ObservableProperty] private string _status = "";

    public RadioMenuViewModel(Transceiver tx, RadioModel model)
    {
        _tx = tx;
        var cat = RadioMenuCatalog.Load(model);
        Title = $"{cat.ModelName} — Radio Menu";
        Source = cat.Source;

        foreach (var grp in cat.ByCategory)
        {
            var c = new RadioMenuCategory(grp.Key);
            RadioMenuSubsection? sub = null;
            string? curSub = "\u0001"; // sentinel so the first item always opens a sub-section
            foreach (var def in grp)
            {
                if (!def.Editable) continue; // read-only/info items aren't shown as editors in v1
                SetItemViewModel? vm = def.Type switch
                {
                    "toggle" => new ToggleItemViewModel(tx, def),
                    "enum"   => new EnumItemViewModel(tx, def),
                    "signed" => new SignedItemViewModel(tx, def),
                    "level"  => new LevelItemViewModel(tx, def),
                    "pair"   => new PairItemViewModel(tx, def),
                    "offset" => new OffsetItemViewModel(tx, def),
                    "color"  => new ColorItemViewModel(tx, def),
                    "edges"  => new EdgesItemViewModel(tx, def),
                    _        => null,
                };
                if (vm is null) continue;
                var sp = string.IsNullOrWhiteSpace(def.Subpath) ? null : def.Subpath;
                if (sub is null || sp != curSub)
                {
                    sub = new RadioMenuSubsection(sp);
                    c.Subsections.Add(sub);
                    curSub = sp;
                }
                sub.Items.Add(vm);
                _byItem[(def.Hi, def.Lo)] = vm;
            }
            if (c.Count > 0) Categories.Add(c);
        }

        Status = $"{_byItem.Count} settings in {Categories.Count} groups";
        _tx.SetItemChanged += OnSetItemChanged;
    }

    private void OnSetItemChanged(object? sender, (byte Hi, byte Lo, byte[] Value) e)
    {
        if (_byItem.TryGetValue((e.Hi, e.Lo), out var vm))
            Dispatcher.UIThread.Post(() => vm.ApplyBytes(e.Value));
    }

    /// Read every shown item's current value from the radio. Called on open and by the
    /// Refresh button. Paced so the read loop never floods the serial link.
    [RelayCommand]
    private async Task RefreshAsync()
    {
        Status = "Reading settings from the radio…";
        foreach (var (hi, lo) in _byItem.Keys.ToList())
        {
            try { await _tx.ReadSetItemAsync(hi, lo); await Task.Delay(15); }
            catch { /* a read failure must never break the loop */ }
        }
        Status = $"{_byItem.Count} settings in {Categories.Count} groups";
    }

    public void Dispose() => _tx.SetItemChanged -= OnSetItemChanged;
}

/// ToggleButton content for a Radio Menu on/off item (dedicated per the ToggleButton rule).
public sealed class RadioMenuOnOffConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? "On" : "Off";
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
