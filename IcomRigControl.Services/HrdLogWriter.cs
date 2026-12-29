namespace IcomRigControl.Services;

/// <summary>
/// Adds each QSO logged live in IcomRigControl to HRD Logbook, through <see cref="HrdSqliteBridge"/>.
/// It listens to <see cref="QsoLogger.QsoLogged"/>, which fires after the contact is safely in this
/// program's own log, and never for contacts received from another program or imported from ADIF.
///
/// The work runs on a background thread, one contact at a time, so a busy or missing HRD can never
/// slow or stop local logging. Before the first contact of a run it copies HRD's logbook to the
/// backup folder; if the copy cannot be made, nothing is written (standard P4).
/// </summary>
public class HrdLogWriter
{
    /// How many copies of HRD's logbook to keep.
    public const int BackupsKept = 5;

    private const string BackupPrefix = "hrd-logbook-";

    private readonly QsoLogger _qsoLogger;
    private readonly HrdSqliteBridge _bridge;
    private readonly string _backupFolder;
    private readonly object _queueLock = new();
    private Task _queue = Task.CompletedTask;
    private bool _backedUp;

    public bool IsRunning { get; private set; }

    /// Says in plain words what happened to the last contact. Raised on a background thread.
    public event Action<string>? StatusChanged;

    public HrdLogWriter(QsoLogger qsoLogger, HrdSqliteBridge bridge, string backupFolder)
    {
        _qsoLogger = qsoLogger;
        _bridge = bridge;
        _backupFolder = backupFolder;
    }

    public void Start()
    {
        if (IsRunning) return;
        _qsoLogger.QsoLogged += OnQsoLogged;
        IsRunning = true;
    }

    /// Stops taking new contacts; any already waiting are still written.
    public void Stop()
    {
        if (!IsRunning) return;
        _qsoLogger.QsoLogged -= OnQsoLogged;
        IsRunning = false;
    }

    /// Completes when every contact logged so far has been dealt with.
    public Task WhenIdle()
    {
        lock (_queueLock) return _queue;
    }

    private void OnQsoLogged(object? sender, QsoRecord qso)
    {
        lock (_queueLock)
            _queue = _queue.ContinueWith(_ => Write(qso), CancellationToken.None,
                TaskContinuationOptions.None, TaskScheduler.Default);
    }

    private void Write(QsoRecord qso)
    {
        string text;
        try
        {
            string? backupProblem = _backedUp ? null : BackUp();
            var result = backupProblem is null
                ? _bridge.WriteQso(qso)
                : new HrdWriteResult(HrdWriteStatus.Failed, $"HRD's logbook could not be copied first ({backupProblem})");
            text = result.Status switch
            {
                HrdWriteStatus.Added => $"{qso.Callsign} added to HRD",
                HrdWriteStatus.AlreadyThere => $"{qso.Callsign} was already in HRD",
                _ => $"{qso.Callsign} NOT added to HRD: {result.Problem}. It is safe in this program's own log",
            };
        }
        catch (Exception ex)
        {
            text = $"{qso.Callsign} NOT added to HRD: {ex.Message}. It is safe in this program's own log";
        }

        try { StatusChanged?.Invoke(text); } catch { /* a listener's fault must not stop the next contact */ }
    }

    /// Copies HRD's logbook, then removes the oldest copies. Null when the copy was made.
    private string? BackUp()
    {
        Directory.CreateDirectory(_backupFolder);
        string name = $"{BackupPrefix}{DateTime.UtcNow:yyyyMMdd-HHmmssfff}.hrdsql";
        string path = Path.Combine(_backupFolder, name);
        if (_bridge.BackupTo(path) is { } problem)
        {
            try { File.Delete(path); } catch { /* a part-made copy left behind does no harm */ }
            return problem;
        }

        _backedUp = true;
        foreach (string old in Directory.GetFiles(_backupFolder, BackupPrefix + "*.hrdsql")
                     .OrderByDescending(f => f, StringComparer.Ordinal).Skip(BackupsKept))
        {
            try { File.Delete(old); } catch { /* in use: it goes next time */ }
        }
        return null;
    }
}
