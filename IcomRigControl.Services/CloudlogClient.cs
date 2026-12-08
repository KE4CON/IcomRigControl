using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace IcomRigControl.Services;

/// <summary>The outcome of one Cloudlog/Wavelog upload attempt.</summary>
public record CloudlogUploadResult(bool Success, int? StatusCode, string Message);

/// <summary>
/// Posts a single QSO (as an ADIF record) to a Cloudlog or Wavelog logbook via its
/// v1 HTTP API, so a contact logged in IcomRigControl lands in a web logbook
/// automatically. The web half of the "works with other loggers" story (the
/// companion to the N1MM contact broadcast); it is best-effort ON TOP of
/// IcomRigControl's own backup-of-record log, never a dependency of it.
///
/// GROUNDED, not guessed, against Cloudlog's own API controller
/// (application/controllers/Api.php, qso()) and the Wavelog v1 API docs
/// (docs.wavelog.org/developer/api/), read 2026-12-07:
///   • endpoint: POST {base}/index.php/api/qso, Content-Type + Accept
///     application/json;
///   • JSON body fields are exactly key, station_profile_id, type ("adif"),
///     and string (the ADIF record ending in &lt;eor&gt;);
///   • success is HTTP 201 with {"status":"created","imported_count":N,...};
///   • failures are HTTP 401 with {"status":"failed","reason":"..."} (bad/missing
///     key, station id not owned by the key, callsign mismatch, empty call).
/// Works against both Cloudlog and its fork Wavelog (shared v1 route).
/// </summary>
public static class CloudlogClient
{
    /// <summary>
    /// Builds the full QSO-import endpoint from a user-entered base URL. Accepts
    /// "https://log.example.com", a trailing slash, a ".../index.php", or an
    /// already-complete ".../index.php/api/qso" — all resolve to the one real
    /// endpoint. Pure/testable. Returns null for blank input.
    /// </summary>
    public static string? NormalizeEndpoint(string? baseUrl)
    {
        if (string.IsNullOrWhiteSpace(baseUrl)) return null;
        string u = baseUrl.Trim().TrimEnd('/');
        if (u.Length == 0) return null;

        if (u.EndsWith("/api/qso", StringComparison.OrdinalIgnoreCase)) return u;
        if (u.EndsWith("/index.php", StringComparison.OrdinalIgnoreCase)) return u + "/api/qso";
        return u + "/index.php/api/qso";
    }

    /// <summary>
    /// Builds the JSON request body. Pure/testable. System.Text.Json escapes the
    /// ADIF string and the id/key, so odd characters can't break the payload.
    /// </summary>
    public static string BuildRequestBody(string apiKey, string stationProfileId, string adifRecord)
    {
        var payload = new
        {
            key = apiKey ?? "",
            station_profile_id = stationProfileId ?? "",
            type = "adif",
            @string = adifRecord ?? "",
        };
        return JsonSerializer.Serialize(payload);
    }

    /// <summary>
    /// Uploads one ADIF record. The <see cref="HttpClient"/> is injected so the
    /// call is unit-testable against a stub handler (no live server). Never throws
    /// — a transport error or non-success status comes back in the result.
    /// </summary>
    public static async Task<CloudlogUploadResult> UploadAsync(
        HttpClient http, string baseUrl, string apiKey, string stationProfileId,
        string adifRecord, CancellationToken ct = default)
    {
        string? endpoint = NormalizeEndpoint(baseUrl);
        if (endpoint is null)
            return new CloudlogUploadResult(false, null, "No Cloudlog/Wavelog URL set.");
        if (string.IsNullOrWhiteSpace(apiKey))
            return new CloudlogUploadResult(false, null, "No Cloudlog/Wavelog API key set.");

        try
        {
            string body = BuildRequestBody(apiKey, stationProfileId, adifRecord);
            using var req = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            };
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            using var resp = await http.SendAsync(req, ct).ConfigureAwait(false);
            string respBody = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            int code = (int)resp.StatusCode;

            // Success is 201 Created. Cloudlog also echoes {"status":"created",...};
            // a failure is 401 with {"status":"failed","reason":"..."}.
            string status = "", reason = "";
            try
            {
                using var doc = JsonDocument.Parse(respBody);
                if (doc.RootElement.ValueKind == JsonValueKind.Object)
                {
                    if (doc.RootElement.TryGetProperty("status", out var s)) status = s.GetString() ?? "";
                    if (doc.RootElement.TryGetProperty("reason", out var r)) reason = r.GetString() ?? "";
                }
            }
            catch { /* non-JSON body — fall back to the HTTP status code */ }

            bool created = code == 201 ||
                           (resp.IsSuccessStatusCode && status.Equals("created", StringComparison.OrdinalIgnoreCase));
            if (created)
                return new CloudlogUploadResult(true, code, "Uploaded to Cloudlog/Wavelog.");

            string why = !string.IsNullOrWhiteSpace(reason) ? reason
                        : (!string.IsNullOrWhiteSpace(respBody) ? respBody.Trim() : $"HTTP {code}");
            return new CloudlogUploadResult(false, code, $"Cloudlog/Wavelog rejected the QSO: {why}");
        }
        catch (OperationCanceledException)
        {
            return new CloudlogUploadResult(false, null, "Upload canceled.");
        }
        catch (Exception ex)
        {
            return new CloudlogUploadResult(false, null, $"Could not reach Cloudlog/Wavelog: {ex.Message}");
        }
    }
}
