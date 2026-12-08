using IcomRigControl.RigModel;

namespace IcomRigControl.Services;

/// <summary>
/// Manages the in-memory log of contacts for the current session, auto-filling
/// frequency, mode, and band from the live Transceiver at the moment each QSO
/// is logged. Exports the full log to a standard ADIF file via AdifWriter.
///
/// If constructed with a log directory, writes each QSO through to a persistent
/// timestamped session file immediately as it's logged (not just on manual
/// export), so a crash does not lose the session. See CLAUDE.md's Core Design
/// Principle: this local log is the resilient backup of record, independent of
/// any external program's (HRD, N1MM, etc.) availability.
/// </summary>
public class QsoLogger
{
    private readonly Transceiver _transceiver;
    private readonly List<QsoRecord> _qsos = new();
    private readonly object _logLock = new();
    private bool _sessionFileHeaderWritten;

    /// A point-in-time snapshot of the logged QSOs. Returns a copy taken under
    /// the log lock so callers (UI binding, dupe checks, ADIF export) can never
    /// enumerate the list while another thread — e.g. the UDP contact listener —
    /// is appending to it.
    public IReadOnlyList<QsoRecord> Qsos
    {
        get { lock (_logLock) return _qsos.ToList(); }
    }

    /// The persistent session file path, or null if this logger was constructed
    /// without a log directory (in-memory only — used by existing tests/callers
    /// that don't need write-through persistence).
    public string? SessionFilePath { get; }

    /// Optional Band DVR (or similar) that saves each contact's audio. When set and
    /// monitoring, LogQso attaches a WAV clip to the QSO. See CLAUDE.md per-QSO audio.
    public IQsoAudioSource? AudioSource { get; set; }

    /// Optional offline speech-to-text service. When set AND a QSO got an audio clip,
    /// LogQso transcribes that clip IN THE BACKGROUND after the QSO is committed, writes
    /// the text to a .txt beside the WAV, and raises <see cref="QsoTranscribed"/>. This
    /// is strictly a bonus annotation: it runs off the logging path, never blocks a log
    /// write, and never throws toward the caller (backup-of-record discipline).
    public TranscriptionService? Transcription { get; set; }

    /// Raised (on a background thread) when a logged QSO's audio has been transcribed.
    /// Carries the original QSO, the transcript text, and the .txt file path. A UI
    /// subscriber should marshal to its own thread before touching UI state. Handlers
    /// must never throw back here.
    public event EventHandler<QsoTranscribed>? QsoTranscribedEvent;

    /// Raised when a NEW contact is logged live in THIS program (LogQso only) — not
    /// for contacts mirrored in from another program over UDP (LogReceivedQso) or
    /// bulk-imported from ADIF, so a subscriber that re-broadcasts logged QSOs to
    /// other loggers can never echo a received contact back out (no feedback loop).
    /// Fired after the QSO is durably committed. Handlers must never throw back here.
    public event EventHandler<QsoRecord>? QsoLogged;

    /// In-memory-only constructor (no write-through persistence).
    public QsoLogger(Transceiver transceiver)
    {
        _transceiver = transceiver;
        SessionFilePath = null;
    }

    /// Persistent constructor: creates a timestamped session file immediately
    /// in logDirectory, and writes each QSO through to it as LogQso is called.
    public QsoLogger(Transceiver transceiver, string logDirectory)
    {
        _transceiver = transceiver;

        Directory.CreateDirectory(logDirectory);
        var fileName = $"qsolog_{DateTime.Now:yyyyMMdd_HHmmss}.adi";
        SessionFilePath = Path.Combine(logDirectory, fileName);

        File.WriteAllText(SessionFilePath, AdifWriter.GenerateHeader());
        _sessionFileHeaderWritten = true;
    }

    /// Log a new QSO, auto-filling frequency/mode/band from the transceiver's
    /// current state at the moment of the call. If this logger was constructed
    /// with a log directory, also writes through to the session file immediately.
    public QsoRecord LogQso(
        string callsign,
        string rstSent,
        string rstReceived,
        string? name = null,
        string? gridSquare = null,
        string? notes = null,
        string? contestExchangeSent = null,
        string? contestExchangeReceived = null,
        int? serialNumberSent = null,
        int? serialNumberReceived = null,
        string? state = null)
    {
        // Attach a recording of the contact if the Band DVR is monitoring. Never let
        // an audio-save failure block the log write (backup-of-record discipline).
        string? audioFile = null;
        try { audioFile = AudioSource?.SaveQsoAudio(callsign); } catch { }

        var qso = new QsoRecord(
            Callsign: callsign.ToUpperInvariant(),
            FrequencyMHz: _transceiver.FrequencyHz / 1_000_000.0,
            Band: Bands.FromHz(_transceiver.FrequencyHz),
            Mode: _transceiver.Mode,
            DateTimeUtc: DateTime.UtcNow,
            RstSent: rstSent,
            RstReceived: rstReceived,
            Name: name,
            GridSquare: gridSquare,
            Notes: notes,
            ContestExchangeSent: contestExchangeSent,
            ContestExchangeReceived: contestExchangeReceived,
            SerialNumberSent: serialNumberSent,
            SerialNumberReceived: serialNumberReceived,
            AudioFile: audioFile,
            State: string.IsNullOrWhiteSpace(state) ? null : state.Trim().ToUpperInvariant()
        );

        Commit(qso);

        // Announce the live contact (e.g. for broadcasting to other loggers). The
        // QSO is already safely committed above, so a misbehaving handler can never
        // affect the log; guard anyway so nothing thrown here bubbles to the caller.
        try { QsoLogged?.Invoke(this, qso); } catch { }

        // Transcribe the clip in the background, if both a clip and a transcriber are
        // present. Fully isolated from the log path: Task.Run off this thread, every
        // step guarded, and failures silently yield no transcript.
        if (audioFile is not null && Transcription is { } transcription)
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    string? text = await transcription.TranscribeFileAsync(audioFile).ConfigureAwait(false);
                    if (string.IsNullOrWhiteSpace(text)) return;

                    // Durable copy: a .txt beside the WAV (QSO_<call>_<time>.txt).
                    string txtPath = Path.ChangeExtension(audioFile, ".txt");
                    try { File.WriteAllText(txtPath, text); } catch { /* disk/lock — keep the in-app text */ }

                    try { QsoTranscribedEvent?.Invoke(this, new QsoTranscribed(qso, text!, txtPath)); } catch { }
                }
                catch { /* transcription is a bonus — never disturb anything */ }
            });
        }

        return qso;
    }

    /// Adds a QsoRecord that was already fully constructed elsewhere (e.g. received
    /// over UDP from N1MM/WSJT-X/HRD via ContactUdpListener) directly into the log,
    /// without auto-filling frequency/mode from this instance's own Transceiver —
    /// the received record already carries its own correct frequency/mode/timestamp.
    public void LogReceivedQso(QsoRecord qso)
    {
        Commit(qso);
    }

    /// Commits a QSO to the log. The durable session file is the backup of
    /// record, so it is written FIRST; only if that append succeeds is the QSO
    /// added to the in-memory list. If the append throws (disk full, file locked
    /// by a cloud-sync client or antivirus), the exception surfaces to the caller
    /// and nothing is half-committed — the in-memory list and the durable file
    /// stay consistent, so the caller can retry without creating a phantom entry
    /// that lives only in RAM. The whole operation is serialized by _logLock so
    /// the UI thread and the UDP listener thread can log concurrently without
    /// corrupting the list or interleaving file writes.
    private void Commit(QsoRecord qso)
    {
        lock (_logLock)
        {
            if (SessionFilePath != null && _sessionFileHeaderWritten)
            {
                File.AppendAllText(SessionFilePath, AdifWriter.FormatQso(qso) + Environment.NewLine);
            }

            _qsos.Add(qso);
        }
    }

    public void ExportToAdif(string path)
    {
        lock (_logLock)
        {
            AdifWriter.WriteToFile(path, _qsos);
        }
    }

    /// Imports contacts from a standard ADIF file (as exported by N1MM+, Ham
    /// Radio Deluxe, WSJT-X, etc.) into this log, so this program stays the
    /// backup/master record even for contacts made in another program. Each
    /// imported QSO goes through the same Commit path as any other, so it is
    /// written to the durable session file too. Contacts that already exist in
    /// the log (same callsign + band + mode within one minute) are skipped, so
    /// re-importing the same file — or importing a file that overlaps the live
    /// UDP mirror — does not create duplicates. Never throws: a read failure is
    /// returned as the result's Error.
    public AdifImportResult ImportFromAdif(string path)
    {
        List<QsoRecord> incoming;
        try
        {
            incoming = AdifReader.ReadFromFile(path);
        }
        catch (Exception ex)
        {
            return new AdifImportResult(0, 0, 0, ex.Message);
        }

        int imported = 0;
        int duplicates = 0;
        foreach (var qso in incoming)
        {
            lock (_logLock)
            {
                if (_qsos.Any(existing => IsSameContact(existing, qso)))
                {
                    duplicates++;
                    continue;
                }
            }

            try
            {
                // Commit (re)acquires _logLock; Monitor is reentrant, and because
                // each committed QSO joins _qsos, later rows in this same file are
                // deduped against it too (handles a file that lists a QSO twice).
                Commit(qso);
                imported++;
            }
            catch
            {
                // A durable-write failure (disk full, file locked) stops this one
                // record from being half-committed; keep importing the rest.
            }
        }

        return new AdifImportResult(incoming.Count, imported, duplicates);
    }

    /// Duplicate rule for import reconciliation: same callsign, band, and mode,
    /// logged within one minute. The one-minute window absorbs the small clock
    /// differences between two programs logging the same contact.
    private static bool IsSameContact(QsoRecord a, QsoRecord b) =>
        a.Callsign.Equals(b.Callsign, StringComparison.OrdinalIgnoreCase) &&
        a.Band.Equals(b.Band, StringComparison.OrdinalIgnoreCase) &&
        a.Mode.Equals(b.Mode, StringComparison.OrdinalIgnoreCase) &&
        Math.Abs((a.DateTimeUtc - b.DateTimeUtc).TotalMinutes) < 1.0;

    public void ClearLog()
    {
        lock (_logLock)
        {
            _qsos.Clear();
        }
    }

    /// Map a frequency in Hz to its amateur radio band designation.
    /// Uses standard US/IARU band edges.
}

/// A completed background transcription of a logged QSO's audio clip.
public record QsoTranscribed(QsoRecord Qso, string Transcript, string TranscriptFile);