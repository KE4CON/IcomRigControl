using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// "Radiogram (NTS)" window: compose, keep, and print ARRL / National Traffic System formal
/// messages. The "check" (text word count) is computed live as you type, the preamble is
/// formatted to the ARRL standard, and a running message log persists between sessions. This
/// window does not touch the radio — you send the message yourself (by voice, CW, or a
/// digital mode). Consumes only Services.
/// </summary>
public partial class RadiogramViewModel : ViewModelBase
{
    private readonly SettingsService _settings;
    private string _station = "";

    public ObservableCollection<Radiogram> Messages { get; } = new();

    public IReadOnlyList<RadiogramPrecedence> Precedences { get; } = new[]
    {
        RadiogramPrecedence.Routine, RadiogramPrecedence.Welfare,
        RadiogramPrecedence.Priority, RadiogramPrecedence.Emergency,
    };

    // Compose form.
    [ObservableProperty] private int _number = 1;
    [ObservableProperty] private RadiogramPrecedence _precedence = RadiogramPrecedence.Routine;
    [ObservableProperty] private string _handlingInstructions = "";
    [ObservableProperty] private string _placeOfOrigin = "";
    [ObservableProperty] private string _filedDate = "";
    [ObservableProperty] private string _timeFiled = "";
    [ObservableProperty] private string _toBlock = "";
    [ObservableProperty] private string _text = "";
    [ObservableProperty] private string _signature = "";
    [ObservableProperty] private bool _test;
    [ObservableProperty] private bool _arl;
    [ObservableProperty] private bool _received;

    [ObservableProperty] private string _stationLabel = "";
    [ObservableProperty] private string _checkLabel = "Check: 0";
    [ObservableProperty] private string _preview = "";
    [ObservableProperty] private string _status = "";

    public RadiogramViewModel(SettingsService settings)
    {
        _settings = settings;
        var s = _settings.Load();
        _station = FirstNonBlank(s.MyCallsign, s.AprsCallsign, s.DxClusterLoginCall);
        StationLabel = _station.Length > 0 ? _station : "(set your callsign in Settings)";
        Number = s.NextRadiogramNumber <= 0 ? 1 : s.NextRadiogramNumber;
        PlaceOfOrigin = s.RadiogramPlaceOfOrigin;
        FiledDate = DateTime.UtcNow.ToString("MMM d").ToUpperInvariant();
        foreach (var m in s.Radiograms) Messages.Add(m);
        RefreshPreview();
    }

    private static string FirstNonBlank(params string?[] values)
        => values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim().ToUpperInvariant() ?? "";

    // Live preview + check whenever a field that affects them changes.
    partial void OnTextChanged(string value) => RefreshPreview();
    partial void OnToBlockChanged(string value) => RefreshPreview();
    partial void OnSignatureChanged(string value) => RefreshPreview();
    partial void OnPrecedenceChanged(RadiogramPrecedence value) => RefreshPreview();
    partial void OnHandlingInstructionsChanged(string value) => RefreshPreview();
    partial void OnPlaceOfOriginChanged(string value) => RefreshPreview();
    partial void OnFiledDateChanged(string value) => RefreshPreview();
    partial void OnTimeFiledChanged(string value) => RefreshPreview();
    partial void OnNumberChanged(int value) => RefreshPreview();
    partial void OnTestChanged(bool value) => RefreshPreview();
    partial void OnArlChanged(bool value) => RefreshPreview();

    private Radiogram CurrentRadiogram() => new(
        Number: Number,
        Precedence: Precedence,
        StationOfOrigin: _station,
        PlaceOfOrigin: PlaceOfOrigin?.Trim() ?? "",
        FiledDate: FiledDate?.Trim() ?? "",
        ToBlock: ToBlock ?? "",
        Text: Text ?? "",
        Signature: Signature ?? "",
        HandlingInstructions: HandlingInstructions?.Trim() ?? "",
        TimeFiled: TimeFiled?.Trim() ?? "",
        Test: Test,
        Arl: Arl,
        Status: Received ? "Received" : "Draft",
        CreatedUtc: DateTime.UtcNow);

    private void RefreshPreview()
    {
        var r = CurrentRadiogram();
        CheckLabel = "Check: " + NtsRadiogram.CheckString(r);
        Preview = NtsRadiogram.ToText(r);
    }

    private void Persist()
    {
        var s = _settings.Load();           // load-then-modify: keep every other setting
        s.Radiograms = Messages.ToList();
        s.NextRadiogramNumber = Number;
        s.RadiogramPlaceOfOrigin = PlaceOfOrigin?.Trim() ?? "";
        _settings.Save(s);
    }

    /// <summary>Saves the composed radiogram to the message log and advances the message number.</summary>
    [RelayCommand]
    private void SaveMessage()
    {
        if (string.IsNullOrWhiteSpace(Text))
        {
            Status = "Type the message text before saving.";
            return;
        }
        var r = CurrentRadiogram();
        Messages.Add(r);
        Status = $"Saved {NtsRadiogram.Describe(r)}.";

        // Advance to the next message number and clear the body for the next message.
        Number += 1;
        ToBlock = ""; Text = ""; Signature = ""; HandlingInstructions = "";
        TimeFiled = ""; Test = false; Arl = false; Received = false;
        Precedence = RadiogramPrecedence.Routine;
        FiledDate = DateTime.UtcNow.ToString("MMM d").ToUpperInvariant();
        Persist();
    }

    [RelayCommand]
    private void Delete(Radiogram? r)
    {
        if (r is null || !Messages.Contains(r)) return;
        Messages.Remove(r);
        Persist();
        Status = $"Deleted NR {r.Number}.";
    }

    [RelayCommand]
    private void MarkSent(Radiogram? r) => SetStatus(r, "Sent");

    [RelayCommand]
    private void MarkDelivered(Radiogram? r) => SetStatus(r, "Delivered");

    private void SetStatus(Radiogram? r, string status)
    {
        if (r is null) return;
        int i = Messages.IndexOf(r);
        if (i < 0) return;
        Messages[i] = r with { Status = status };
        Persist();
        Status = $"NR {r.Number} marked {status}.";
    }

    [RelayCommand]
    private void SavePlace()
    {
        Persist();
        Status = "Place of origin and message number saved.";
    }

    // Export rendering (the window's save handlers call these).
    public string RenderText(Radiogram r) => NtsRadiogram.ToText(r);
    public string RenderTransmit(Radiogram r) => NtsRadiogram.ToTransmit(r);
    public string SuggestedBaseName(Radiogram r) => $"radiogram_NR{r.Number}_{r.CreatedUtc:yyyyMMdd_HHmm}";

    public void ReportSaved(string path) => Status = $"Saved to {path}";
    public void ReportError(string message) => Status = message;
}
