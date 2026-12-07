using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// The ICS Forms window: exports standard EMCOMM paperwork from this app's own QSO log,
/// or composes a single message. Three forms:
///   • ICS 309 Communications Log  — one row per radio contact (ARES/RACES/ACS form)
///   • ICS 214 Activity Log        — one notable-activity entry per contact (FEMA NIMS)
///   • ICS 213 General Message     — a single message you compose (FEMA NIMS)
/// All header/message values are operator-supplied and remembered between sessions; the
/// app never asserts a guessed field. The rendered text is shown in a preview and can be
/// saved as CSV or plain text (the window's code-behind owns the file picker).
/// </summary>
public partial class IcsFormsViewModel : ViewModelBase
{
    private readonly QsoLogger _qsoLogger;
    private readonly SettingsService _settings;

    public IReadOnlyList<string> FormChoices { get; } = new[]
    {
        "ICS 309 — Communications Log (radio contacts)",
        "ICS 214 — Activity Log (notable activities)",
        "ICS 213 — General Message (compose one message)",
    };

    [ObservableProperty] private int _selectedFormIndex;

    // Which panels are visible (driven by the selected form).
    [ObservableProperty] private bool _isLogForm = true;      // 309 or 214
    [ObservableProperty] private bool _is214;                 // 214 only (Position/Home Agency)
    [ObservableProperty] private bool _isGeneralMessage;      // 213 only

    // Shared log-form header fields.
    [ObservableProperty] private string _incidentName = "";
    [ObservableProperty] private string _operatorName = "";
    [ObservableProperty] private string _icsPosition = "";
    [ObservableProperty] private string _homeAgency = "";
    [ObservableProperty] private bool _limitToPeriod;
    [ObservableProperty] private string _periodFrom = "";     // "yyyy-MM-dd HHmm" UTC, optional
    [ObservableProperty] private string _periodTo = "";

    // ICS 213 message fields.
    [ObservableProperty] private string _msgTo = "";
    [ObservableProperty] private string _msgFrom = "";
    [ObservableProperty] private string _msgSubject = "";
    [ObservableProperty] private string _msgBody = "";
    [ObservableProperty] private string _msgApprovedByName = "";
    [ObservableProperty] private string _msgApprovedByPosition = "";

    [ObservableProperty] private string _preview = "";
    [ObservableProperty] private string _status = "";
    [ObservableProperty] private int _contactCount;

    private string EffectiveCall =>
        new[] { _loadedCall, OperatorName }.FirstOrDefault(s => !string.IsNullOrWhiteSpace(s))?.Trim() ?? "";
    private string _loadedCall = "";

    public IcsFormsViewModel(QsoLogger qsoLogger, SettingsService settings)
    {
        _qsoLogger = qsoLogger;
        _settings = settings;

        AppSettings s = _settings.Load();
        _loadedCall = new[] { s.MyCallsign, s.AprsCallsign, s.DxClusterLoginCall }
            .FirstOrDefault(c => !string.IsNullOrWhiteSpace(c))?.Trim() ?? "";
        _incidentName = s.IcsIncidentName;
        _operatorName = string.IsNullOrWhiteSpace(s.IcsOperatorName) ? _loadedCall : s.IcsOperatorName;
        _icsPosition = s.IcsPosition;
        _homeAgency = s.IcsHomeAgency;
        _msgFrom = _loadedCall;

        Generate();
    }

    partial void OnSelectedFormIndexChanged(int value)
    {
        IsLogForm = value is 0 or 1;
        Is214 = value == 1;
        IsGeneralMessage = value == 2;
        Generate();
    }

    /// <summary>Build the selected form and show it in the preview; persist the header fields.</summary>
    [RelayCommand]
    private void Generate()
    {
        PersistHeader();

        DateTime prepared = DateTime.UtcNow;
        DateTime? from = LimitToPeriod ? ParseUtc(PeriodFrom) : null;
        DateTime? to = LimitToPeriod ? ParseUtc(PeriodTo) : null;

        switch (SelectedFormIndex)
        {
            case 0: // ICS 309
            {
                var rows = Ics309Exporter.BuildEntries(_qsoLogger.Qsos, EffectiveCall, from, to);
                ContactCount = rows.Count;
                var header = new Ics309Header(IncidentName, OperatorName, EffectiveCall, from, to, prepared);
                Preview = Ics309Exporter.ToText(header, rows);
                break;
            }
            case 1: // ICS 214
            {
                var rows = Ics214Exporter.BuildEntries(_qsoLogger.Qsos, from, to);
                ContactCount = rows.Count;
                var header = new Ics214Header(IncidentName, OperatorName, IcsPosition, HomeAgency, from, to, prepared);
                Preview = Ics214Exporter.ToText(header, rows);
                break;
            }
            default: // ICS 213
            {
                ContactCount = 0;
                Preview = BuildMessage().ToText();
                break;
            }
        }

        Status = SelectedFormIndex == 2
            ? "Message ready. Edit the fields, then Save as text or CSV."
            : $"{ContactCount} contact(s) in this form. Save as text or CSV.";
    }

    private Ics213Message BuildMessage() => new(
        IncidentName, MsgTo, MsgFrom, MsgSubject, DateTime.UtcNow, MsgBody,
        MsgApprovedByName, MsgApprovedByPosition);

    /// <summary>The rendered CSV for the current form (used by the Save-as-CSV picker).</summary>
    public string RenderCsv()
    {
        DateTime prepared = DateTime.UtcNow;
        DateTime? from = LimitToPeriod ? ParseUtc(PeriodFrom) : null;
        DateTime? to = LimitToPeriod ? ParseUtc(PeriodTo) : null;
        return SelectedFormIndex switch
        {
            0 => Ics309Exporter.ToCsv(
                new Ics309Header(IncidentName, OperatorName, EffectiveCall, from, to, prepared),
                Ics309Exporter.BuildEntries(_qsoLogger.Qsos, EffectiveCall, from, to)),
            1 => Ics214Exporter.ToCsv(
                new Ics214Header(IncidentName, OperatorName, IcsPosition, HomeAgency, from, to, prepared),
                Ics214Exporter.BuildEntries(_qsoLogger.Qsos, from, to)),
            _ => BuildMessage().ToCsv(),
        };
    }

    /// <summary>The rendered plain text for the current form (used by the Save-as-text picker).</summary>
    public string RenderText() => Preview;

    /// <summary>Base filename (no extension) suggested for the current form.</summary>
    public string SuggestedBaseName
    {
        get
        {
            string form = SelectedFormIndex switch { 0 => "ICS-309", 1 => "ICS-214", _ => "ICS-213" };
            return $"{form}_{DateTime.UtcNow:yyyyMMdd_HHmm}";
        }
    }

    public void ReportSaved(string path) => Status = $"Saved to {path}";
    public void ReportError(string message) => Status = message;

    private void PersistHeader()
    {
        AppSettings s = _settings.Load();   // load-then-modify: preserve every other setting
        s.IcsIncidentName = IncidentName;
        s.IcsOperatorName = OperatorName;
        s.IcsPosition = IcsPosition;
        s.IcsHomeAgency = HomeAgency;
        _settings.Save(s);
    }

    /// Parse an optional "yyyy-MM-dd HHmm" (or any recognizable) UTC time; blank/garbage → null.
    private static DateTime? ParseUtc(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        string t = text.Trim();
        string[] formats = { "yyyy-MM-dd HHmm", "yyyy-MM-dd HH:mm", "yyyy-MM-dd" };
        if (DateTime.TryParseExact(t, formats, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var exact))
            return exact;
        if (DateTime.TryParse(t, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var any))
            return any;
        return null;
    }
}
