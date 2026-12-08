using System.Net.Http;

namespace IcomRigControl.Services;

/// <summary>
/// Pushes each QSO logged live in IcomRigControl to the operator's eQSL.cc account via
/// the real-time upload interface (<see cref="EqslClient"/>). It subscribes to
/// <see cref="QsoLogger.QsoLogged"/> — which fires only for contacts logged live here,
/// never for contacts mirrored in from another program or imported from ADIF — so it
/// never re-uploads a received contact. The upload is best-effort and asynchronous; a
/// failure is recorded in <see cref="LastResult"/> and never thrown back into the logger
/// (CLAUDE.md rule), so a down or misconfigured eQSL can never block or crash local
/// logging (backup-of-record discipline).
/// </summary>
public class EqslUploader
{
    private readonly QsoLogger _qsoLogger;
    private readonly HttpClient _http;
    private readonly string _user;
    private readonly string _password;

    public bool IsRunning { get; private set; }
    public EqslUploadResult? LastResult { get; private set; }

    public EqslUploader(QsoLogger qsoLogger, HttpClient http, string user, string password)
    {
        _qsoLogger = qsoLogger;
        _http = http;
        _user = user ?? "";
        _password = password ?? "";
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
            LastResult = await EqslClient
                .UploadAsync(_http, _user, _password, adif)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            LastResult = new EqslUploadResult(false, ex.Message);
        }
    }
}
