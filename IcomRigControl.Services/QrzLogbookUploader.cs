using System.Net.Http;

namespace IcomRigControl.Services;

/// <summary>
/// Pushes each QSO logged live in IcomRigControl to the operator's QRZ.com logbook via
/// the QRZ Logbook API (<see cref="QrzLogbookClient"/>). It subscribes to
/// <see cref="QsoLogger.QsoLogged"/> — which fires only for contacts logged live here,
/// never for contacts mirrored in from another program or imported from ADIF — so it
/// never re-uploads a received contact. The upload is best-effort and asynchronous; a
/// failure is recorded in <see cref="LastResult"/> and never thrown back into the
/// logger (CLAUDE.md rule), so a down or misconfigured QRZ can never block or crash
/// local logging (backup-of-record discipline).
/// </summary>
public class QrzLogbookUploader
{
    private readonly QsoLogger _qsoLogger;
    private readonly HttpClient _http;
    private readonly string _apiKey;

    public bool IsRunning { get; private set; }
    public QrzUploadResult? LastResult { get; private set; }

    public QrzLogbookUploader(QsoLogger qsoLogger, HttpClient http, string apiKey)
    {
        _qsoLogger = qsoLogger;
        _http = http;
        _apiKey = apiKey ?? "";
    }

    public void Start()
    {
        if (IsRunning) return;
        _qsoLogger.QsoLogged += OnQsoLogged;
        IsRunning = true;
    }

    public void Stop()
    {
        if (!IsRunning) return;
        _qsoLogger.QsoLogged -= OnQsoLogged;
        IsRunning = false;
    }

    private async void OnQsoLogged(object? sender, QsoRecord qso)
    {
        // Fired synchronously from LogQso. Wrap the whole body so nothing — the
        // ADIF format, the HTTP call — can throw back into the logger's dispatch.
        try
        {
            string adif = AdifWriter.FormatQso(qso);
            LastResult = await QrzLogbookClient
                .UploadAsync(_http, _apiKey, adif)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            LastResult = new QrzUploadResult(false, null, ex.Message);
        }
    }
}
