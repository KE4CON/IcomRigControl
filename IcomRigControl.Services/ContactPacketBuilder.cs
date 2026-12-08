using System.Globalization;
using System.Xml.Linq;

namespace IcomRigControl.Services;

/// <summary>
/// Builds the XML "contactinfo" packet broadcast by N1MM Logger+ (and the
/// compatible protocol family — WSJT-X, HRD, and the loggers that ingest it,
/// e.g. Log4OM) whenever a QSO is logged. This is the SEND mirror of
/// <see cref="ContactPacketParser"/>: when a contact is logged live in
/// IcomRigControl, we emit one of these so any logger listening on the
/// contactinfo port records the QSO automatically — no manual re-entry, and
/// IcomRigControl still keeps its own backup-of-record log regardless.
///
/// GROUNDED, not guessed, against N1MM's own "External UDP Messages"
/// specification (n1mmwp.hamdocs.com/appendices/external-udp-broadcasts/,
/// read 2026-12-07):
///   • root element is &lt;contactinfo&gt; with an &lt;app&gt; child (no version envelope);
///   • the FREQUENCY fields rxfreq/txfreq are "in units of 10 Hz" — so a value
///     is Hz / 10 (the spec's example rxfreq 352519 = 3,525,190 Hz). This is the
///     one easy-to-get-wrong field, and it is the whole reason this builder
///     exists as its own verified unit rather than reusing a Hz value;
///   • &lt;band&gt; is the band in MHz as text (e.g. "3.5");
///   • &lt;timestamp&gt; is UTC formatted "yyyy-MM-dd HH:mm:ss".
/// (NOTE: the sibling receive-side ContactPacketParser treats rxfreq as plain
/// Hz, which is inconsistent with this verified 10-Hz unit; that is a
/// pre-existing receive-side issue, out of scope here — this SEND side follows
/// the real N1MM unit so third-party loggers display the right frequency.)
/// </summary>
public static class ContactPacketBuilder
{
    /// The N1MM default contactinfo UDP port, used as the default destination.
    public const int DefaultContactPort = 12060;

    /// <summary>
    /// Builds a contactinfo XML packet for a logged QSO. Pure and deterministic
    /// so it can be unit-tested without a socket. Station identity
    /// (<paramref name="myCall"/>, <paramref name="gridSquare"/>,
    /// <paramref name="stationName"/>) is supplied by the caller from settings;
    /// <paramref name="contestName"/> is empty for everyday (non-contest) QSOs.
    /// </summary>
    public static string Build(
        QsoRecord qso,
        string myCall,
        string? gridSquare = null,
        string? stationName = null,
        string? contestName = null)
    {
        // Frequency: QsoRecord carries MHz; convert to Hz, then to N1MM's 10-Hz
        // unit. Round the MHz→Hz step so floating-point MHz can't shave a hertz.
        long hz = (long)System.Math.Round(qso.FrequencyMHz * 1_000_000.0);
        long tensOfHz = hz / 10;

        // Band in MHz as text, invariant decimal point (the N1MM example uses "3.5").
        string band = qso.FrequencyMHz.ToString("0.###", CultureInfo.InvariantCulture);

        string timestamp = qso.DateTimeUtc.ToUniversalTime()
            .ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

        // XElement handles XML-escaping of every value (callsign, name, comment,
        // exchange), so a stray & or < in an operator-typed field can never break
        // the packet.
        var contact = new XElement("contactinfo",
            new XElement("app", "IcomRigControl"),
            new XElement("contestname", contestName ?? ""),
            new XElement("timestamp", timestamp),
            new XElement("mycall", (myCall ?? "").ToUpperInvariant()),
            new XElement("band", band),
            new XElement("rxfreq", tensOfHz.ToString(CultureInfo.InvariantCulture)),
            new XElement("txfreq", tensOfHz.ToString(CultureInfo.InvariantCulture)),
            new XElement("operator", (myCall ?? "").ToUpperInvariant()),
            new XElement("mode", qso.Mode ?? ""),
            new XElement("call", (qso.Callsign ?? "").ToUpperInvariant()),
            new XElement("snt", qso.RstSent ?? ""),
            new XElement("sntnr", qso.SerialNumberSent?.ToString(CultureInfo.InvariantCulture) ?? "0"),
            new XElement("rcv", qso.RstReceived ?? ""),
            new XElement("rcvnr", qso.SerialNumberReceived?.ToString(CultureInfo.InvariantCulture) ?? "0"),
            new XElement("gridsquare", gridSquare ?? ""),
            new XElement("exchange1", qso.ContestExchangeSent ?? ""),
            new XElement("section", qso.ContestExchangeReceived ?? ""),
            new XElement("name", qso.Name ?? ""),
            new XElement("comment", qso.Notes ?? ""),
            new XElement("StationName", stationName ?? ""),
            new XElement("IsOriginal", "True"),
            new XElement("IsClaimedQso", "1"));

        // UTF-8 declaration + the element, matching the N1MM packet shape.
        var doc = new XDocument(new XDeclaration("1.0", "utf-8", null), contact);
        return doc.Declaration + "\r\n" + contact.ToString(SaveOptions.DisableFormatting);
    }
}
