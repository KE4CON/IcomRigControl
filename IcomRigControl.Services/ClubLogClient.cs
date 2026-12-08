using System.Collections.Generic;
using System.Net.Http;

namespace IcomRigControl.Services;

/// <summary>The outcome of one Club Log real-time upload attempt.</summary>
public record ClubLogUploadResult(bool Success, int? StatusCode, string Message);

/// <summary>
/// Posts a single QSO (as an ADIF record) to Club Log's real-time upload API, so a
/// contact logged in IcomRigControl lands in the operator's Club Log automatically.
/// Club Log is the big DXCC/award-tracking service, so this is the DXCC half of the
/// "works with other online logs" story (the companion to the Cloudlog/Wavelog push
/// and the N1MM contact broadcast). It is best-effort ON TOP of IcomRigControl's own
/// backup-of-record log, never a dependency of it.
///
/// GROUNDED, not guessed, against Club Log's OWN official example form,
/// https://clublog.org/test_realtime.html (read 2026-12-08), whose &lt;form&gt; is:
///   action = https://clublog.org/realtime.php, method = POST,
///   enctype = multipart/form-data, with exactly these field names:
///     • email    — the registered Club Log account e-mail (NOT a callsign)
///     • password — the Club Log account password (an Application Password is best)
///     • callsign — the station callsign the log is filed under
///     • api      — the application API key issued by Club Log
///     • adif     — ONE ADIF record string (ends in &lt;eor&gt;)
/// Club Log's docs: realtime.php is for INDIVIDUAL QSOs only (batches go to
/// putlogs.php — serially bulk-posting here gets the client IP firewalled); a clean
/// store replies HTTP 200 "QSO OK", an adjusted one HTTP 200 "QSO Modified", and a
/// failure is a non-200 with an explanatory body, on which a client should stop.
/// </summary>
public static class ClubLogClient
{
    /// <summary>Club Log's real-time single-QSO endpoint (from the official form).</summary>
    public const string Endpoint = "https://clublog.org/realtime.php";

    /// <summary>
    /// Builds the exact POST fields Club Log's form sends, in order. Pure/testable so
    /// the field names (email/password/callsign/api/adif) are locked to the real form.
    /// </summary>
    public static IReadOnlyList<KeyValuePair<string, string>> BuildFormFields(
        string email, string password, string callsign, string apiKey, string adifRecord)
        => new[]
        {
            new KeyValuePair<string, string>("email", email ?? ""),
            new KeyValuePair<string, string>("password", password ?? ""),
            new KeyValuePair<string, string>("callsign", callsign ?? ""),
            new KeyValuePair<string, string>("api", apiKey ?? ""),
            new KeyValuePair<string, string>("adif", adifRecord ?? ""),
        };

    /// <summary>
    /// Uploads one ADIF record to Club Log. The <see cref="HttpClient"/> is injected so
    /// the call is unit-testable against a stub handler (no live server). Posts
    /// multipart/form-data exactly as Club Log's own example form does. Never throws —
    /// a transport error or non-200 status comes back in the result. Guards up front so
    /// a blank credential never hits the network (Club Log firewalls IPs that present
    /// repeated failed requests).
    /// </summary>
    public static async Task<ClubLogUploadResult> UploadAsync(
        HttpClient http, string email, string password, string callsign,
        string apiKey, string adifRecord, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email))
            return new ClubLogUploadResult(false, null, "No Club Log e-mail set.");
        if (string.IsNullOrWhiteSpace(password))
            return new ClubLogUploadResult(false, null, "No Club Log password set.");
        if (string.IsNullOrWhiteSpace(callsign))
            return new ClubLogUploadResult(false, null, "No Club Log callsign set.");
        if (string.IsNullOrWhiteSpace(apiKey))
            return new ClubLogUploadResult(false, null, "No Club Log API key set.");
        if (string.IsNullOrWhiteSpace(adifRecord))
            return new ClubLogUploadResult(false, null, "No QSO to upload.");

        try
        {
            // multipart/form-data, matching the official test_realtime.html form exactly.
            using var content = new MultipartFormDataContent();
            foreach (var f in BuildFormFields(email, password, callsign, apiKey, adifRecord))
                content.Add(new StringContent(f.Value), f.Key);

            using var req = new HttpRequestMessage(HttpMethod.Post, Endpoint) { Content = content };
            using var resp = await http.SendAsync(req, ct).ConfigureAwait(false);
            string respBody = (await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false)).Trim();
            int code = (int)resp.StatusCode;

            // Club Log replies HTTP 200 for an accepted QSO ("QSO OK" / "QSO Modified");
            // anything else is a failure whose body explains why (and the client should
            // stop rather than retry, per Club Log's anti-firewall guidance).
            if (resp.IsSuccessStatusCode)
            {
                string msg = respBody.Length > 0 ? respBody : "QSO OK";
                return new ClubLogUploadResult(true, code, $"Club Log: {msg}");
            }

            string why = respBody.Length > 0 ? respBody : $"HTTP {code}";
            return new ClubLogUploadResult(false, code, $"Club Log rejected the QSO: {why}");
        }
        catch (OperationCanceledException)
        {
            return new ClubLogUploadResult(false, null, "Upload canceled.");
        }
        catch (Exception ex)
        {
            return new ClubLogUploadResult(false, null, $"Could not reach Club Log: {ex.Message}");
        }
    }
}
