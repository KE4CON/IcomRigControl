using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;

namespace IcomRigControl.Services;

/// <summary>The outcome of one eQSL.cc upload attempt.</summary>
public record EqslUploadResult(bool Success, string Message);

/// <summary>
/// Posts a single QSO (as an ADIF record) to eQSL.cc's real-time upload interface, so a
/// contact logged in IcomRigControl lands in the operator's eQSL.cc OutBox automatically.
/// The last of the "works with other online logs" set (alongside the Club Log, QRZ, and
/// Cloudlog/Wavelog uploads and the N1MM contact broadcast). Best-effort ON TOP of
/// IcomRigControl's own backup-of-record log, never a dependency of it.
///
/// GROUNDED, not guessed, against eQSL.cc's own real-time interface spec
/// (eqsl.cc/qslcard/ImportADIF.txt, read 2026-12-08, revised 2026-03-01):
///   • endpoint: POST https://www.eqsl.cc/qslcard/ImportADIF.cfm (HTTPS is REQUIRED —
///     the password is sent in plain text);
///   • the ADIF goes in a multipart file field named "Filename" (an optional header
///     ending in &lt;EOH&gt; plus one record ending in &lt;EOR&gt; — a file with no
///     &lt;EOR&gt; is rejected with no message);
///   • the username + password go as RAW form fields EQSL_USER and EQSL_PSWD (NOT wrapped
///     in ADIF tags) — we POST so the password never appears in a URL/query string;
///   • the reply is an HTML page; a stored record shows "Result: x out of y records
///     added" (x==y when all were accepted); problems appear as "Error: ..." /
///     "Warning: ..." lines (a duplicate is "Warning: ... Bad record: Duplicate").
/// The eQSL username is the operator's callsign (the eQSL account name).
/// </summary>
public static class EqslClient
{
    /// <summary>eQSL.cc's real-time ADIF upload endpoint (from the spec).</summary>
    public const string Endpoint = "https://www.eqsl.cc/qslcard/ImportADIF.cfm";

    private const string ProgramId = "IcomRigControl";

    private static readonly Regex ResultRx =
        new(@"Result:\s*(\d+)\s+out of\s+(\d+)\s+records added",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex MessageRx =
        new(@"(Error|Warning):[^<\r\n]*", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// Wraps one ADIF record in a minimal ADIF file (free-text header + PROGRAMID + EOH,
    /// then the record) as eQSL's file upload expects. Pure/testable. The PROGRAMID
    /// length is computed from the real string (never a hardcoded count).
    /// </summary>
    public static string BuildAdifFile(string adifRecord)
    {
        var sb = new StringBuilder();
        sb.Append("ADIF export from ").Append(ProgramId).Append('\n');
        sb.Append($"<PROGRAMID:{ProgramId.Length}>{ProgramId}\n");
        sb.Append("<EOH>\n");
        sb.Append(adifRecord ?? "");
        if (!(adifRecord ?? "").EndsWith('\n')) sb.Append('\n');
        return sb.ToString();
    }

    /// <summary>
    /// Parses eQSL's "Result: x out of y records added" line. Returns (added, total), or
    /// null if the line isn't present. Pure/testable.
    /// </summary>
    public static (int Added, int Total)? ParseResult(string? html)
    {
        if (string.IsNullOrEmpty(html)) return null;
        var m = ResultRx.Match(html);
        if (!m.Success) return null;
        return (int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value));
    }

    /// <summary>Extracts the first "Error:"/"Warning:" line from the reply, if any. Pure.</summary>
    public static string? FirstMessage(string? html)
    {
        if (string.IsNullOrEmpty(html)) return null;
        var m = MessageRx.Match(html);
        return m.Success ? m.Value.Trim() : null;
    }

    /// <summary>
    /// Uploads one ADIF record to eQSL.cc. The <see cref="HttpClient"/> is injected so the
    /// call is unit-testable against a stub handler (no live server). Never throws — a
    /// transport error or an eQSL refusal comes back in the result. Guards up front so a
    /// blank credential never hits the network.
    /// </summary>
    public static async Task<EqslUploadResult> UploadAsync(
        HttpClient http, string user, string password, string adifRecord, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(user))
            return new EqslUploadResult(false, "No eQSL callsign (username) set.");
        if (string.IsNullOrWhiteSpace(password))
            return new EqslUploadResult(false, "No eQSL password set.");
        if (string.IsNullOrWhiteSpace(adifRecord))
            return new EqslUploadResult(false, "No QSO to upload.");

        try
        {
            using var content = new MultipartFormDataContent();
            // Credentials as raw form fields (NOT ADIF tags), per the spec.
            content.Add(new StringContent(user), "EQSL_USER");
            content.Add(new StringContent(password), "EQSL_PSWD");
            // The ADIF goes in the "Filename" file field.
            var file = new StringContent(BuildAdifFile(adifRecord), Encoding.UTF8);
            file.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
            content.Add(file, "Filename", "log.adi");

            using var req = new HttpRequestMessage(HttpMethod.Post, Endpoint) { Content = content };
            req.Headers.UserAgent.ParseAdd("IcomRigControl/1.0");

            using var resp = await http.SendAsync(req, ct).ConfigureAwait(false);
            string body = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);

            if (!resp.IsSuccessStatusCode)
                return new EqslUploadResult(false, $"eQSL server error (HTTP {(int)resp.StatusCode}); try again shortly.");

            var result = ParseResult(body);
            if (result is { } r && r.Added >= 1 && r.Added == r.Total)
                return new EqslUploadResult(true, $"Uploaded to eQSL ({r.Added} of {r.Total}).");

            // Not added — surface eQSL's own Error/Warning text (e.g. a duplicate).
            string? why = FirstMessage(body);
            if (string.IsNullOrWhiteSpace(why))
                why = result is { } rr ? $"eQSL added {rr.Added} of {rr.Total}." : "eQSL did not confirm the upload.";
            return new EqslUploadResult(false, $"eQSL did not accept the QSO: {why}");
        }
        catch (OperationCanceledException)
        {
            return new EqslUploadResult(false, "Upload canceled.");
        }
        catch (Exception ex)
        {
            return new EqslUploadResult(false, $"Could not reach eQSL: {ex.Message}");
        }
    }
}
