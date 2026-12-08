using System.Collections.ObjectModel;
using Avalonia.Threading;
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
    private readonly SettingsService? _settingsService;
    private readonly MasterScpStore _masterScp = new();

    public ObservableCollection<QsoRecord> Qsos { get; } = new();

    /// Super-check-partial suggestions for the callsign being typed (contest mode):
    /// full callsigns from your own log and the optional MASTER.SCP master list that
    /// contain what you've typed so far. Click one to fill the callsign box.
    public ObservableCollection<string> ScpSuggestions { get; } = new();

    /// Editable contest function-key macros (F1-F8). Persisted via Save Macros.
    public ObservableCollection<ContestMacroSlot> MacroSlots { get; } = new();

    /// Raised with the expanded macro text so the window can copy it to the clipboard.
    public event Action<string>? MacroExpandedToClipboard;

    /// The most recently expanded macro, shown read-only so the operator can see /
    /// select / re-copy it (and paste it into the RTTY transmit box to send).
    [ObservableProperty]
    private string _macroPreview = "";

    /// Live "is this a dupe / a new multiplier?" line, updated as the callsign and
    /// received exchange are typed in contest mode. Empty outside contest mode.
    [ObservableProperty]
    private string _liveQsoStatus = "";

    /// True when LiveQsoStatus reports a duplicate (drives red coloring in the UI).
    [ObservableProperty]
    private bool _liveQsoIsDupe;

    /// True when working the typed station would be a new multiplier (gold coloring).
    [ObservableProperty]
    private bool _liveQsoIsNewMultiplier;

    /// Status line for MASTER.SCP import/download.
    [ObservableProperty]
    private string _masterScpStatus = "";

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

    /// Live QSO-rate readout (QSOs/hour) for contesting, recomputed as QSOs are
    /// logged/imported. Empty when the log is empty.
    [ObservableProperty]
    private string _contestRateDisplay = "";

    /// The Cabrillo CONTEST: id for the export, pre-filled from the selected contest
    /// (or a sanitized fallback) and editable so the operator confirms it — sponsor
    /// ids are not part of the Cabrillo spec, so the app never asserts a guess.
    [ObservableProperty]
    private string _cabrilloContestId = "";

    /// True when CabrilloContestId was pre-filled from a fallback rather than a
    /// grounded id — drives a "confirm this id" hint and a SOAPBOX note in the file.
    [ObservableProperty]
    private bool _cabrilloContestIdUnconfirmed;

    /// Operator's Cabrillo entry class, persisted (load-then-modify) so it sticks.
    [ObservableProperty]
    private string _cabrilloCategoryOperator = "SINGLE-OP";

    [ObservableProperty]
    private string _cabrilloCategoryPower = "LOW";

    /// Status line for the Cabrillo export.
    [ObservableProperty]
    private string _cabrilloStatus = "";

    /// Valid Cabrillo category values (WWROF spec) for the export pickers.
    public List<string> CabrilloOperatorChoices { get; } = new() { "SINGLE-OP", "MULTI-OP", "CHECKLOG" };
    public List<string> CabrilloPowerChoices { get; } = new() { "HIGH", "LOW", "QRP" };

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
        LotwBridge? lotwBridge = null, AppSettings? settings = null,
        SettingsService? settingsService = null)
    {
        _qsoLogger = qsoLogger;
        _lookupSource = lookupSource;
        _lotwBridge = lotwBridge;
        _settings = settings ?? new AppSettings();
        _settingsService = settingsService;

        AvailableContests = ContestCatalog.Load();
        _selectedContest = AvailableContests.Count > 0 ? AvailableContests[0] : ContestCatalog.FieldDay;

        // Load the F1-F8 contest macros from settings.
        for (int i = 0; i < 8; i++)
            MacroSlots.Add(new ContestMacroSlot(i + 1,
                i < _settings.ContestMacros.Count ? _settings.ContestMacros[i] : ""));

        // Load the optional MASTER.SCP master list for super-check-partial.
        if (!string.IsNullOrWhiteSpace(_settings.MasterScpPath))
        {
            var r = _masterScp.LoadFromFile(_settings.MasterScpPath);
            MasterScpStatus = r.Success ? r.Message : "";
        }
        else if (_masterScp.HasCachedFile)
        {
            var r = _masterScp.LoadCachedIfPresent();
            MasterScpStatus = r.Success ? r.Message : "";
        }

        foreach (var qso in _qsoLogger.Qsos)
        {
            Qsos.Add(qso);
        }

        // When a QSO's audio finishes transcribing in the background, swap the matching
        // row for a copy carrying the transcript so the "view transcript" button appears.
        _qsoLogger.QsoTranscribedEvent += OnQsoTranscribed;

        // Cabrillo export defaults from settings; pre-fill the contest id for the
        // initially-selected contest.
        _cabrilloCategoryOperator = string.IsNullOrWhiteSpace(_settings.CabrilloCategoryOperator)
            ? "SINGLE-OP" : _settings.CabrilloCategoryOperator;
        _cabrilloCategoryPower = string.IsNullOrWhiteSpace(_settings.CabrilloCategoryPower)
            ? "LOW" : _settings.CabrilloCategoryPower;
        PrefillCabrilloContestId();

        UpdateScoreDisplay();
        UpdateRateDisplay();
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

    /// Opens the background transcription of a QSO's audio in the default text viewer.
    /// The durable copy is a .txt beside the WAV clip.
    [RelayCommand]
    private void ViewTranscript(QsoRecord? qso)
    {
        if (qso?.AudioFile is not { } audio) return;
        string txt = System.IO.Path.ChangeExtension(audio, ".txt");
        if (!System.IO.File.Exists(txt)) return;
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(txt) { UseShellExecute = true }); }
        catch { /* no default handler — ignore */ }
    }

    /// Background transcription finished: replace the matching row (by its unique audio
    /// clip path) with a copy carrying the transcript, so HasTranscript flips and the
    /// view-transcript button shows. Marshaled to the UI thread.
    private void OnQsoTranscribed(object? sender, QsoTranscribed e)
    {
        Dispatcher.UIThread.Post(() =>
        {
            for (int i = 0; i < Qsos.Count; i++)
            {
                if (Qsos[i].AudioFile == e.Qso.AudioFile)
                {
                    Qsos[i] = Qsos[i] with { Transcript = e.Transcript };
                    break;
                }
            }
        });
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
            UpdateRateDisplay();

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
            UpdateRateDisplay();
            UpdateRulesDisplay();
        }
        RefreshContestLive();
    }

    partial void OnSelectedContestChanged(ContestDefinition value)
    {
        PrefillSentExchange();
        PrefillCabrilloContestId();
        UpdateScoreDisplay();
        UpdateRulesDisplay();
        RefreshContestLive();
    }

    // Persist the Cabrillo entry-class pickers (load-then-modify so nothing else resets).
    partial void OnCabrilloCategoryOperatorChanged(string value) => PersistCabrilloCategories();
    partial void OnCabrilloCategoryPowerChanged(string value) => PersistCabrilloCategories();

    private void PersistCabrilloCategories()
    {
        _settings.CabrilloCategoryOperator = CabrilloCategoryOperator;
        _settings.CabrilloCategoryPower = CabrilloCategoryPower;
        if (_settingsService is not null)
        {
            var s = _settingsService.Load();
            s.CabrilloCategoryOperator = CabrilloCategoryOperator;
            s.CabrilloCategoryPower = CabrilloCategoryPower;
            _settingsService.Save(s);
        }
    }

    // Live dupe / new-multiplier feedback and super-check-partial update as the
    // operator types the callsign and received exchange (contest mode only).
    partial void OnCallsignInputChanged(string value) => RefreshContestLive();
    partial void OnContestExchangeReceivedInputChanged(string value) => RefreshContestLive();
    partial void OnStateInputChanged(string value) => RefreshContestLive();

    /// Recomputes the SCP suggestion list and the live dupe/new-multiplier banner.
    private void RefreshContestLive()
    {
        if (!IsContestMode)
        {
            ScpSuggestions.Clear();
            LiveQsoStatus = "";
            LiveQsoIsDupe = false;
            LiveQsoIsNewMultiplier = false;
            return;
        }

        // Super-check-partial: candidates = calls already in the log ∪ the master list.
        var candidates = _qsoLogger.Qsos.Select(q => q.Callsign).Concat(_masterScp.Calls);
        ScpSuggestions.Clear();
        foreach (var match in SuperCheckPartial.Match(CallsignInput, candidates, 12))
            ScpSuggestions.Add(match);

        string call = (CallsignInput ?? "").Trim();
        if (call.Length < 3)
        {
            LiveQsoStatus = "";
            LiveQsoIsDupe = false;
            LiveQsoIsNewMultiplier = false;
            return;
        }

        string band = GetCurrentBand();
        string mode = GetCurrentMode();

        if (SelectedContest.IsDuplicate(_qsoLogger.Qsos, call, band, mode))
        {
            LiveQsoStatus = string.IsNullOrEmpty(band)
                ? $"DUPE — {call.ToUpperInvariant()} already worked"
                : $"DUPE — {call.ToUpperInvariant()} already worked on {band}";
            LiveQsoIsDupe = true;
            LiveQsoIsNewMultiplier = false;
            return;
        }

        // Build a prospective QSO carrying what's been typed, and ask the same scorer
        // that tallies the finished log whether it would add a new multiplier.
        var prospective = new QsoRecord(call, 0, band, mode, DateTime.UtcNow, "", "",
            ContestExchangeReceived: string.IsNullOrWhiteSpace(ContestExchangeReceivedInput) ? null : ContestExchangeReceivedInput,
            State: string.IsNullOrWhiteSpace(StateInput) ? null : StateInput);

        bool newMult = ContestScoreCalculator.WouldBeNewMultiplier(SelectedContest, _qsoLogger.Qsos, prospective);
        LiveQsoIsDupe = false;
        LiveQsoIsNewMultiplier = newMult;
        LiveQsoStatus = newMult ? "★ NEW — new multiplier!" : "✓ new station";
    }

    /// Fills the callsign box from a super-check-partial suggestion (clicked in the UI).
    [RelayCommand]
    private void UseSuggestion(string? call)
    {
        if (!string.IsNullOrWhiteSpace(call)) CallsignInput = call.Trim();
    }

    /// Expands a contest macro against the live QSO context and makes the result
    /// available (shown in the preview box and copied to the clipboard, so it can be
    /// pasted into the RTTY transmit box). Empty macros do nothing.
    [RelayCommand]
    private void ExpandMacro(ContestMacroSlot? slot)
    {
        if (slot is null || string.IsNullOrWhiteSpace(slot.Text)) return;

        string myCall = FirstNonBlank(_settings.MyCallsign, _settings.AprsCallsign, _settings.DxClusterLoginCall);
        var ctx = new ContestMacroContext(
            MyCall: myCall,
            TheirCall: CallsignInput,
            RstSent: RstSentInput,
            SerialSent: SerialNumberSentInput,
            ExchangeSent: ContestExchangeSentInput,
            TheirName: NameInput);

        string expanded = ContestMacroExpander.Expand(slot.Text, ctx);
        MacroPreview = expanded;
        MacroExpandedToClipboard?.Invoke(expanded);
    }

    /// Saves the F1-F8 macros back to settings (load-then-modify so no other setting is reset).
    [RelayCommand]
    private void SaveMacros()
    {
        var macros = MacroSlots.Select(m => m.Text ?? "").ToList();
        _settings.ContestMacros = macros;
        if (_settingsService is not null)
        {
            var s = _settingsService.Load();
            s.ContestMacros = macros;
            _settingsService.Save(s);
        }
        MacroPreview = "Macros saved.";
    }

    /// Imports a MASTER.SCP file the operator supplies (window file picker → here).
    public void ImportMasterScp(string path)
    {
        var r = _masterScp.Import(path);
        MasterScpStatus = r.Message;
        if (r.Success)
        {
            _settings.MasterScpPath = _masterScp.CachePath;
            if (_settingsService is not null)
            {
                var s = _settingsService.Load();
                s.MasterScpPath = _masterScp.CachePath;
                _settingsService.Save(s);
            }
            RefreshContestLive();
        }
    }

    /// Best-effort download of the latest MASTER.SCP master list.
    [RelayCommand]
    private async Task DownloadMasterScp()
    {
        MasterScpStatus = "Downloading master list…";
        var r = await _masterScp.DownloadLatestAsync();
        MasterScpStatus = r.Message;
        if (r.Success)
        {
            _settings.MasterScpPath = _masterScp.CachePath;
            if (_settingsService is not null)
            {
                var s = _settingsService.Load();
                s.MasterScpPath = _masterScp.CachePath;
                _settingsService.Save(s);
            }
            RefreshContestLive();
        }
    }

    private static string FirstNonBlank(params string?[] values)
        => values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v))?.Trim() ?? "";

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
        UpdateRateDisplay();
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

    /// Recomputes the live QSO-rate readout from the log's timestamps.
    private void UpdateRateDisplay()
    {
        var r = ContestRateMeter.Compute(_qsoLogger.Qsos, DateTime.UtcNow);
        ContestRateDisplay = r.TotalQsos == 0
            ? ""
            : $"Rate: {r.Last10MinRatePerHour:0}/hr (last 10 min) · {r.Last60MinQsos} last hour · " +
              $"{r.OverallRatePerHour:0}/hr avg · best hour {r.BestHourQsos} · {r.TotalQsos} total";
    }

    /// Pre-fills the editable Cabrillo contest-id box for the selected contest: the
    /// grounded id when the catalog has one, otherwise a sanitized fallback flagged
    /// as unconfirmed so the operator knows to verify it before submitting.
    private void PrefillCabrilloContestId()
    {
        if (!string.IsNullOrWhiteSpace(SelectedContest.CabrilloName))
        {
            CabrilloContestId = SelectedContest.CabrilloName.Trim();
            CabrilloContestIdUnconfirmed = false;
        }
        else
        {
            CabrilloContestId = CabrilloWriter.SanitizeContestId(SelectedContest.Name);
            CabrilloContestIdUnconfirmed = true;
        }
    }

    /// Exports the current log as a Cabrillo v3 file for contest submission. Builds
    /// the header from My Station (Settings) + the confirmed contest id/categories,
    /// includes a claimed score only when this contest's score is honestly points ×
    /// multipliers, and writes to Documents/IcomRigControl/Logs.
    [RelayCommand]
    private void ExportCabrillo()
    {
        var qsos = _qsoLogger.Qsos;
        if (qsos.Count == 0)
        {
            CabrilloStatus = "No QSOs to export yet.";
            return;
        }

        string myCall = FirstNonBlank(_settings.MyCallsign, _settings.AprsCallsign, _settings.DxClusterLoginCall);
        if (string.IsNullOrWhiteSpace(myCall))
        {
            CabrilloStatus = "Set your callsign in Settings → My Station first (Cabrillo needs CALLSIGN).";
            return;
        }

        try
        {
            // A claimed score only when the contest's real formula is points × mults
            // and both are computable (ClaimedScore is null otherwise — see scorer).
            int? claimed = ContestScoreCalculator.CalculateScore(SelectedContest, qsos).ClaimedScore;

            var info = new CabrilloStationInfo(
                Callsign: myCall,
                ContestId: string.IsNullOrWhiteSpace(CabrilloContestId)
                    ? CabrilloWriter.SanitizeContestId(SelectedContest.Name)
                    : CabrilloContestId.Trim(),
                CategoryOperator: CabrilloCategoryOperator,
                CategoryPower: CabrilloCategoryPower,
                CategoryBand: "ALL",
                CategoryMode: "",
                Location: NullIfBlank(_settings.MySection),
                GridLocator: NullIfBlank(_settings.MyGrid),
                Operators: myCall,
                Name: null,
                ClaimedScore: claimed,
                ContestIdUnconfirmed: CabrilloContestIdUnconfirmed);

            string text = CabrilloWriter.Generate(info, qsos);

            var dir = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "IcomRigControl", "Logs");
            System.IO.Directory.CreateDirectory(dir);
            string idPart = CabrilloWriter.SanitizeContestId(info.ContestId);
            if (string.IsNullOrEmpty(idPart)) idPart = "LOG";
            var path = System.IO.Path.Combine(dir, $"cabrillo_{idPart}_{DateTime.Now:yyyyMMdd_HHmmss}.log");
            System.IO.File.WriteAllText(path, text);

            CabrilloStatus = CabrilloContestIdUnconfirmed
                ? $"Exported {qsos.Count} QSOs to {System.IO.Path.GetFileName(path)} — confirm the CONTEST id “{info.ContestId}” against the sponsor's rules before submitting."
                : $"Exported {qsos.Count} QSOs to {System.IO.Path.GetFileName(path)}.";
        }
        catch (Exception ex)
        {
            CabrilloStatus = $"Cabrillo export error: {ex.Message}";
        }
    }

    // Best-effort current band/mode for dupe checking, based on the most
    // recently logged QSO's own captured values (QsoLogger auto-fills from
    // the live radio at log time, so we don't have direct radio access here).
    private string GetCurrentBand() => _qsoLogger.Qsos.Count > 0 ? _qsoLogger.Qsos[^1].Band : "";
    private string GetCurrentMode() => _qsoLogger.Qsos.Count > 0 ? _qsoLogger.Qsos[^1].Mode : "";
}

/// A single editable contest function-key macro slot (F1-F8).
public partial class ContestMacroSlot : ObservableObject
{
    public int Index { get; }

    /// Button label, e.g. "F1".
    public string Label => $"F{Index}";

    [ObservableProperty]
    private string _text;

    public ContestMacroSlot(int index, string text)
    {
        Index = index;
        _text = text;
    }
}