using System.Net.Http;

namespace IcomRigControl.Services;

/// <summary>
/// Pushes each QSO logged live in IcomRigControl to a Cloudlog or Wavelog logbook
/// over its v1 HTTP API (via <see cref="CloudlogClient"/>). It subscribes to
/// <see cref="QsoLogger.QsoLogged"/> — which fires only for contacts logged live
/// here, never for contacts mirrored in from another program — so it never
/// re-uploads a received contact. The upload is best-effort and asynchronous; a
/// failure is recorded in <see cref="LastResult"/> and never thrown back into the
/// logger (CLAUDE.md rule), so a down or misconfigured logbook can never block or
/// crash local logging (backup-of-record discipline).
/// </summary>
public class CloudlogUploader
{
    private readonly QsoLogger _qsoLogger;
    private readonly HttpClient _http;
    private readonly string _url;
    private readonly string _apiKey;
    private readonly string _stationProfileId;

    public bool IsRunning { get; private set; }
    public CloudlogUploadResult? LastResult { get; private set; }

    public CloudlogUploader(QsoLogger qsoLogger, HttpClient http,
        string url, string apiKey, string stationProfileId)
    {
        _qsoLogger = qsoLogger;
        _http = http;
        _url = url ?? "";
        _apiKey = apiKey ?? "";
        _stationProfileId = stationProfileId ?? "";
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
            LastResult = await CloudlogClient
                .UploadAsync(_http, _url, _apiKey, _stationProfileId, adif)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            LastResult = new CloudlogUploadResult(false, null, ex.Message);
        }
    }
}
