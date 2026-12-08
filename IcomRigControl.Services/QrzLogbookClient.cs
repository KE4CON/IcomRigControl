using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;

namespace IcomRigControl.Services;

/// <summary>The outcome of one QRZ.com Logbook upload attempt.</summary>
public record QrzUploadResult(bool Success, string? Result, string Message);

/// <summary>
/// Posts a single QSO (as an ADIF record) to the operator's QRZ.com logbook via the
/// QRZ Logbook API, so a contact logged in IcomRigControl lands in QRZ automatically.
/// Part of the "works with other online logs" set (alongside the Cloudlog/Wavelog and
/// Club Log uploads and the N1MM contact broadcast). Best-effort ON TOP of
/// IcomRigControl's own backup-of-record log, never a dependency of it.
///
/// GROUNDED, not guessed, against QRZ's own "QRZ Logbook API Developer Guide"
/// (qrz.com/docs/logbook/QRZLogbookAPI.html, read 2026-12-08, last updated 2025-03-07):
///   • endpoint: POST https://logbook.qrz.com/api, name=value pairs,
///     application/x-www-form-urlencoded (ADIF carried as the ADIF=... parameter);
///   • an INSERT needs KEY (the per-logbook ACCESS KEY — NOT the XML-lookup login)
///     and ACTION=INSERT and ADIF (one record);
///   • response is a URL-encoded key=value string: RESULT=OK + LOGID + COUNT=1 on a
///     clean insert, RESULT=REPLACE if a duplicate was overwritten, RESULT=FAIL +
///     REASON on refusal (a duplicate with no OPTION=REPLACE fails this way), and
///     RESULT=AUTH when the key lacks the needed subscription;
///   • an identifiable User-Agent is REQUIRED — generic ones (python-requests, etc.)
///     get rate-limited, so we send the product form "IcomRigControl/1.0".
/// We deliberately do NOT send OPTION=REPLACE: that overwrites even confirmed QSOs, so
/// a duplicate is simply reported, never force-overwritten.
/// </summary>
public static class QrzLogbookClient
{
    /// <summary>QRZ's Logbook API endpoint (from the developer guide).</summary>
    public const string Endpoint = "https://logbook.qrz.com/api";

    /// <summary>
    /// Identifiable product User-Agent QRZ requires. A named app UA (not a generic
    /// "python-requests") and carries no personal detail.
    /// </summary>
    public const string UserAgent = "IcomRigControl/1.0";

    /// <summary>
    /// Parses QRZ's URL-encoded "name=value&amp;name=value" response into a
    /// case-insensitive map. Pure/testable. Values are URL-decoded.
    /// </summary>
    public static IReadOnlyDictionary<string, string> ParseResponse(string? body)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(body)) return map;
        foreach (var pair in body.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            int eq = pair.IndexOf('=');
            if (eq < 0) { map[WebUtility.UrlDecode(pair.Trim())] = ""; continue; }
            string k = WebUtility.UrlDecode(pair[..eq]).Trim();
            string v = WebUtility.UrlDecode(pair[(eq + 1)..]).Trim();
            if (k.Length > 0) map[k] = v;
        }
        return map;
    }

    /// <summary>
    /// Uploads one ADIF record to the QRZ logbook identified by <paramref name="apiKey"/>.
    /// The <see cref="HttpClient"/> is injected so the call is unit-testable against a
    /// stub handler (no live server). Never throws — a transport error or a QRZ refusal
    /// comes back in the result. Guards up front so a blank key never hits the network.
    /// </summary>
    public static async Task<QrzUploadResult> UploadAsync(
        HttpClient http, string apiKey, string adifRecord, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            return new QrzUploadResult(false, null, "No QRZ logbook API key set.");
        if (string.IsNullOrWhiteSpace(adifRecord))
            return new QrzUploadResult(false, null, "No QSO to upload.");

        try
        {
            var form = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("KEY", apiKey),
                new KeyValuePair<string, string>("ACTION", "INSERT"),
                new KeyValuePair<string, string>("ADIF", adifRecord),
            });

            using var req = new HttpRequestMessage(HttpMethod.Post, Endpoint) { Content = form };
            // QRZ requires an identifiable user agent (generic ones get throttled).
            req.Headers.UserAgent.ParseAdd(UserAgent);

            using var resp = await http.SendAsync(req, ct).ConfigureAwait(false);
            string body = (await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false)).Trim();
            var fields = ParseResponse(body);
            fields.TryGetValue("RESULT", out string? result);
            result ??= "";

            // OK = inserted; REPLACE = duplicate overwritten (we never ask for that, but
            // honor it if it ever comes back). Anything else is a failure.
            if (result.Equals("OK", StringComparison.OrdinalIgnoreCase) ||
                result.Equals("REPLACE", StringComparison.OrdinalIgnoreCase))
                return new QrzUploadResult(true, result, "Uploaded to QRZ logbook.");

            fields.TryGetValue("REASON", out string? reason);
            string why = !string.IsNullOrWhiteSpace(reason) ? reason!
                        : (result.Length > 0 ? $"QRZ replied {result}"
                           : (body.Length > 0 ? body : $"HTTP {(int)resp.StatusCode}"));
            // AUTH = the key lacked the needed subscription — say so plainly.
            if (result.Equals("AUTH", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(reason))
                why = "QRZ access key lacks the required subscription (AUTH).";
            return new QrzUploadResult(false, result.Length > 0 ? result : null,
                $"QRZ rejected the QSO: {why}");
        }
        catch (OperationCanceledException)
        {
            return new QrzUploadResult(false, null, "Upload canceled.");
        }
        catch (Exception ex)
        {
            return new QrzUploadResult(false, null, $"Could not reach QRZ: {ex.Message}");
        }
    }
}
