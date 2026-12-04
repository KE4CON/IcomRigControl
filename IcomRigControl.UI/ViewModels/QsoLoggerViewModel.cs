using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

public partial class QsoLoggerViewModel : ViewModelBase
{
    private readonly QsoLogger _qsoLogger;
    private readonly ICallsignLookupSource? _lookupSource;
    private readonly LotwBridge? _lotwBridge;
    private readonly AppSettings _settings;

    public ObservableCollection<QsoRecord> Qsos { get; } = new();

    /// Callsigns confirmed via LoTW download-and-match (Phase 8d). A QSO's
    /// callsign appearing here means at least one contact with that station
    /// has a matching LoTW confirmation — checked by the UI to show a
    /// confirmed indicator next to matching rows.
    public ObservableCollection<string> ConfirmedCallsigns { get; } = new();

    [ObservableProperty]
    private string _callsignInput = "";

    [ObservableProperty]
    private string _rstSentInput = "59";

    [ObservableProperty]
    private string _rstReceivedInput = "59";

    [ObservableProperty]
    private string _nameInput = "";

    [ObservableProperty]
    private string _gridSquareInput = "";

    [ObservableProperty]
    private string _stateInput = "";

    [ObservableProperty]
    private string _notesInput = "";

    [ObservableProperty]
    private string _lookupStatus = "";

    [ObservableProperty]
    private string _logStatus = "";

    [ObservableProperty]
    private bool _isContestMode;

    [ObservableProperty]
    private string _contestExchangeSentInput = "";

    [ObservableProperty]
    private string _contestExchangeReceivedInput = "";

    [ObservableProperty]
    private string _serialNumberSentInput = "";

    [ObservableProperty]
    private string _serialNumberReceivedInput = "";

    [ObservableProperty]
    private string _contestScoreDisplay = "";

    /// "Rules verified <date> · click to view official rules", shown under the
    /// contest picker so stale built-in rules are obvious and the official source
    /// is one click away (rules change year to year).
    [ObservableProperty]
    private string _rulesVerifiedDisplay = "";

    /// Status line for ADIF import (contacts found / imported / duplicates).
    [ObservableProperty]
    private string _importStatus = "";

    [ObservableProperty]
    private string _lotwStatus = "";

    [ObservableProperty]
    private bool _lotwOperationInProgress;

    /// Contest selection. The list is loaded from the editable JSON catalog
    /// (Documents/IcomRigControl/contests.json), seeded from the verified built-in
    /// rules on first run, so the operator can correct a rule or add a contest
    /// without a rebuild. Changing the selection while contest mode is active
    /// switches which contest's rules (exchange labels, scoring, dupe check) apply.
    [ObservableProperty]
    private ContestDefinition _selectedContest;

    public List<ContestDefinition> AvailableContests { get; }

    private int _nextSerialNumber = 1;

    public QsoLoggerViewModel(QsoLogger qsoLogger, ICallsignLookupSource? lookupSource,
        LotwBridge? lotwBridge = null, AppSettings? settings = null)
    {
        _qsoLogger = qsoLogger;
        _lookupSource = lookupSource;
        _lotwBridge = lotwBridge;
        _settings = settings ?? new AppSettings();

        AvailableContests = ContestCatalog.Load();
        _selectedContest = AvailableContests.Count > 0 ? AvailableContests[0] : ContestCatalog.FieldDay;

        foreach (var qso in _qsoLogger.Qsos)
        {
            Qsos.Add(qso);
        }

        UpdateScoreDisplay();
        UpdateRulesDisplay();

        if (_lotwBridge == null)
        {
            LotwStatus = "LoTW not configured (see Settings)";
        }
    }

    /// Plays the audio clip attached to a QSO (opens it in the default player).
    [RelayCommand]
    private void PlayQsoAudio(QsoRecord? qso)
    {
        if (qso?.AudioFile is not { } path || !System.IO.File.Exists(path)) return;
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true }); }
        catch { /* no default handler — ignore */ }
    }

    [RelayCommand]
    private async Task LookupCallsign()
    {
        if (string.IsNullOrWhiteSpace(CallsignInput))
        {
            LookupStatus = "Enter a callsign first.";
            return;
        }

        if (_lookupSource == null)
        {
            LookupStatus = "No lookup source configured (see Settings).";
            return;
        }

        LookupStatus = "Looking up...";

        // ICallsignLookupSource implementations are contractually never supposed
        // to throw, but this UI command must stay robust even if a future/custom
        // source violates that — a lookup failure should never take down the
        // logger window. Defense in depth around the contract.
        CallsignInfo? result;
        try
        {
            result = await _lookupSource.LookupAsync(CallsignInput);
        }
        catch (Exception ex)
        {
            LookupStatus = $"Lookup failed: {ex.Message}";
            return;
        }

        if (result == null)
        {
            LookupStatus = "Not found or lookup unavailable.";
            return;
        }

        NameInput = result.Name ?? NameInput;
        GridSquareInput = result.GridSquare ?? GridSquareInput;
        LookupStatus = $"Found via {_lookupSource.SourceName}.";
    }

    [RelayCommand]
    private void LogQso()
    {
        if (string.IsNullOrWhiteSpace(CallsignInput))
        {
            LogStatus = "Enter a callsign first.";
            return;
        }

        try
        {
            if (IsContestMode && SelectedContest.IsDuplicate(_qsoLogger.Qsos, CallsignInput, GetCurrentBand(), GetCurrentMode()))
            {
                LogStatus = $"DUPE: {CallsignInput.ToUpperInvariant()} already worked on this band.";
                return;
            }

            int? serialSent = IsContestMode && int.TryParse(SerialNumberSentInput, out int ss) ? ss : null;
            int? serialReceived = IsContestMode && int.TryParse(SerialNumberReceivedInput, out int sr) ? sr : null;

            var qso = _qsoLogger.LogQso(
                CallsignInput,
                RstSentInput,
                RstReceivedInput,
                string.IsNullOrWhiteSpace(NameInput) ? null : NameInput,
                string.IsNullOrWhiteSpace(GridSquareInput) ? null : GridSquareInput,
                string.IsNullOrWhiteSpace(NotesInput) ? null : NotesInput,
                IsContestMode && !string.IsNullOrWhiteSpace(ContestExchangeSentInput) ? ContestExchangeSentInput : null,
                IsContestMode && !string.IsNullOrWhiteSpace(ContestExchangeReceivedInput) ? ContestExchangeReceivedInput : null,
                serialSent,
                serialReceived,
                string.IsNullOrWhiteSpace(StateInput) ? null : StateInput);

            Qsos.Insert(0, qso);
            LogStatus = $"Logged {qso.Callsign} at {qso.DateTimeUtc:HH:mm} UTC.";

            CallsignInput = "";
            NameInput = "";
            GridSquareInput = "";
            StateInput = "";
            NotesInput = "";
            ContestExchangeReceivedInput = "";
            LookupStatus = "";

            if (IsContestMode)
            {
                _nextSerialNumber++;
                SerialNumberSentInput = _nextSerialNumber.ToString();
                UpdateScoreDisplay();
            }
        }
        catch (Exception ex)
        {
            LogStatus = $"Error logging QSO: {ex.Message}";
        }
    }

    [RelayCommand]
    private void ExportAdif()
    {
        try
        {
            var path = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "IcomRigControl", "Logs", $"export_{DateTime.Now:yyyyMMdd_HHmmss}.adi");

            _qsoLogger.ExportToAdif(path);
            LogStatus = $"Exported to {System.IO.Path.GetFileName(path)}.";
        }
        catch (Exception ex)
        {
            LogStatus = $"Export error: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task UploadToLotw()
    {
        if (_lotwBridge == null)
        {
            LotwStatus = "LoTW not configured (see Settings — set TQSL path).";
            return;
        }

        if (Qsos.Count == 0)
        {
            LotwStatus = "No QSOs to upload.";
            return;
        }

        LotwOperationInProgress = true;
        LotwStatus = "Signing and uploading...";

        try
        {
            var tempAdif = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(), $"lotw_upload_{DateTime.Now:yyyyMMdd_HHmmss}.adi");

            _qsoLogger.ExportToAdif(tempAdif);

            var result = await _lotwBridge.UploadAsync(tempAdif);

            LotwStatus = result.Success
                ? $"Upload successful ({Qsos.Count} QSOs)."
                : $"Upload failed: {result.Message}";
        }
        catch (Exception ex)
        {
            LotwStatus = $"Upload error: {ex.Message}";
        }
        finally
        {
            LotwOperationInProgress = false;
        }
    }

    [RelayCommand]
    private async Task DownloadFromLotw()
    {
        if (_lotwBridge == null)
        {
            LotwStatus = "LoTW not configured (see Settings — set TQSL path).";
            return;
        }

        LotwOperationInProgress = true;
        LotwStatus = "Checking for confirmations...";

        try
        {
            // Check confirmations from the last 90 days by default — a
            // reasonable window for "recent activity" without re-fetching
            // a station's entire multi-year history every time.
            var sinceDate = DateTime.UtcNow.AddDays(-90);
            var confirmed = await _lotwBridge.DownloadConfirmedQsosAsync(sinceDate);

            int matchCount = 0;
            foreach (var confirmedQso in confirmed)
            {
                bool hasLocalMatch = Qsos.Any(q =>
                    q.Callsign.Equals(confirmedQso.Callsign, StringComparison.OrdinalIgnoreCase) &&
                    q.Band.Equals(confirmedQso.Band, StringComparison.OrdinalIgnoreCase) &&
                    q.DateTimeUtc.Date == confirmedQso.DateTimeUtc.Date);

                if (hasLocalMatch && !ConfirmedCallsigns.Contains(confirmedQso.Callsign))
                {
                    ConfirmedCallsigns.Add(confirmedQso.Callsign);
                    matchCount++;
                }
            }

            LotwStatus = $"Checked {confirmed.Count} LoTW confirmations, matched {matchCount} against local log.";

            // The per-row LoTW "confirmed" column binds to ConfirmedCallsigns via
            // a MultiBinding. Adding items to the ObservableCollection does NOT
            // change its reference, so those bindings won't re-evaluate on their
            // own — the ✓ marks would not appear until the rows were rebuilt.
            // Raise PropertyChanged so the MultiBindings re-run their converter.
            if (matchCount > 0)
                OnPropertyChanged(nameof(ConfirmedCallsigns));
        }
        catch (Exception ex)
        {
            LotwStatus = $"Download error: {ex.Message}";
        }
        finally
        {
            LotwOperationInProgress = false;
        }
    }

    partial void OnIsContestModeChanged(bool value)
    {
        if (value)
        {
            SerialNumberSentInput = _nextSerialNumber.ToString();
            RstSentInput = "59";
            PrefillSentExchange();
            UpdateScoreDisplay();
            UpdateRulesDisplay();
        }
    }

    partial void OnSelectedContestChanged(ContestDefinition value)
    {
        PrefillSentExchange();
        UpdateScoreDisplay();
        UpdateRulesDisplay();
    }

    /// Opens the selected contest's official rules page in the default browser.
    /// Contest rules change year to year, so this is the way to confirm the
    /// current rules against the (dated) built-in copy.
    [RelayCommand]
    private void ViewRules()
    {
        var url = SelectedContest.OfficialRulesUrl;
        if (string.IsNullOrWhiteSpace(url)) return;
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); }
        catch { /* no browser available — ignore */ }
    }

    /// Imports contacts from an ADIF file (e.g. a log exported by N1MM+, HRD, or
    /// WSJT-X) into this app's own log — keeping it the backup/master record even
    /// for contacts made in another program. Duplicates are skipped. Called by the
    /// window code-behind after the file picker returns a path.
    public void ImportAdif(string path)
    {
        var result = _qsoLogger.ImportFromAdif(path);
        if (result.Error != null)
        {
            ImportStatus = $"Import failed: {result.Error}";
            return;
        }

        // Reflect the newly-imported contacts in the on-screen list (newest first),
        // matching how LogQso inserts.
        Qsos.Clear();
        foreach (var qso in _qsoLogger.Qsos.OrderByDescending(q => q.DateTimeUtc))
            Qsos.Add(qso);

        ImportStatus = result.Imported == 0 && result.Duplicates > 0
            ? $"Imported 0 — all {result.Duplicates} already in the log."
            : $"Imported {result.Imported} of {result.Found} ({result.Duplicates} already logged).";

        if (IsContestMode) UpdateScoreDisplay();
    }

    /// Pre-fills the "sent exchange" box from My Station (Settings) so the operator
    /// doesn't retype their own state/section/grid for every QSO. Only fills an
    /// empty box, never overwriting what was typed.
    private void PrefillSentExchange()
    {
        if (!string.IsNullOrWhiteSpace(ContestExchangeSentInput)) return;

        string? value = SelectedContest.MultiplierStrategy switch
        {
            MultiplierStrategy.Grid => NullIfBlank(_settings.MyGrid),
            // Field Day / Winter Field Day exchanges are Class + Section; we know
            // the section but not the class, so seed the section the operator can
            // prefix with their class.
            MultiplierStrategy.ExchangeToken when SelectedContest.Name.Contains("Field Day", StringComparison.OrdinalIgnoreCase)
                => NullIfBlank(_settings.MySection),
            MultiplierStrategy.ExchangeToken => NullIfBlank(_settings.MyState),
            MultiplierStrategy.Country => NullIfBlank(_settings.MyState), // ARRL DX: W/VE send state/prov
            _ => null // CQ WW (zone) / WPX (serial) — nothing to pre-fill
        };

        if (value != null) ContestExchangeSentInput = value;
    }

    private static string? NullIfBlank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private void UpdateRulesDisplay()
    {
        if (!IsContestMode)
        {
            RulesVerifiedDisplay = "";
            return;
        }

        RulesVerifiedDisplay = string.IsNullOrWhiteSpace(SelectedContest.RulesVerifiedOn)
            ? ""
            : $"Rules verified {SelectedContest.RulesVerifiedOn} — confirm the current year's rules before operating.";
    }

    private void UpdateScoreDisplay()
    {
        if (!IsContestMode)
        {
            ContestScoreDisplay = "";
            return;
        }

        var result = ContestScoreCalculator.CalculateScore(SelectedContest, _qsoLogger.Qsos);

        var parts = new List<string> { $"{result.QsoCount} QSOs" };
        // Suppress a meaningless "0 pts" for contests whose per-QSO points we can't
        // compute (CQ WW/WPX); show points everywhere else.
        if (result.TotalPoints > 0 || result.ClaimedScore != null)
            parts.Add($"{result.TotalPoints} pts");
        parts.Add($"{result.Multipliers.Count} {result.MultiplierLabel}");

        if (result.ClaimedScore is { } claimed)
            parts.Add($"claimed {claimed}");
        else if (!string.IsNullOrWhiteSpace(result.ScoreNote))
            parts.Add(result.ScoreNote);

        ContestScoreDisplay = $"{SelectedContest.Name}: {string.Join(" · ", parts)}";
    }

    // Best-effort current band/mode for dupe checking, based on the most
    // recently logged QSO's own captured values (QsoLogger auto-fills from
    // the live radio at log time, so we don't have direct radio access here).
    private string GetCurrentBand() => _qsoLogger.Qsos.Count > 0 ? _qsoLogger.Qsos[^1].Band : "";
    private string GetCurrentMode() => _qsoLogger.Qsos.Count > 0 ? _qsoLogger.Qsos[^1].Mode : "";
}