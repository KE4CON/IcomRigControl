using System.Globalization;
using System.Text;

namespace IcomRigControl.Services;

/// <summary>
/// Converts a Maidenhead grid locator (e.g. "FN30as", "JN58td") to latitude/longitude.
///
/// The Maidenhead system nests three levels:
///   * Field    (chars 1-2, A-R): 20° wide × 10° tall.
///   * Square   (chars 3-4, 0-9): 2° wide × 1° tall.
///   * Subsquare(chars 5-6, a-x): 5′ wide × 2.5′ tall  (2/24° × 1/24°).
/// We return the CENTER of the smallest cell given (4- or 6-character locator), so a grid
/// maps to a single representative point.
///
/// Grounded, not guessed: verified against the Wikipedia Maidenhead worked example —
/// Munich 48°08′N 11°36′E ⇒ JN58td — which decodes back to ≈ (48.146°N, 11.625°E).
/// See MaidenheadLocatorTests.
/// </summary>
public static class MaidenheadLocator
{
    /// <summary>
    /// Decode a 4- or 6-character locator to the center (Latitude, Longitude) in degrees.
    /// Returns null for anything that is not a well-formed locator (never throws).
    /// </summary>
    public static (double Latitude, double Longitude)? ToLatLon(string? locator)
    {
        if (string.IsNullOrWhiteSpace(locator)) return null;
        string g = locator.Trim().ToUpperInvariant();
        if (g.Length != 4 && g.Length != 6) return null;

        // Field (A-R).
        if (g[0] < 'A' || g[0] > 'R' || g[1] < 'A' || g[1] > 'R') return null;
        double lon = (g[0] - 'A') * 20.0 - 180.0;
        double lat = (g[1] - 'A') * 10.0 - 90.0;

        // Square (0-9).
        if (g[2] < '0' || g[2] > '9' || g[3] < '0' || g[3] > '9') return null;
        lon += (g[2] - '0') * 2.0;
        lat += (g[3] - '0') * 1.0;

        if (g.Length == 4)
        {
            // Center of a 2° × 1° square.
            lon += 1.0;
            lat += 0.5;
            return (lat, lon);
        }

        // Subsquare (A-X).
        if (g[4] < 'A' || g[4] > 'X' || g[5] < 'A' || g[5] > 'X') return null;
        lon += (g[4] - 'A') * (2.0 / 24.0);
        lat += (g[5] - 'A') * (1.0 / 24.0);
        // Center of a (2/24)° × (1/24)° subsquare.
        lon += (2.0 / 24.0) / 2.0;
        lat += (1.0 / 24.0) / 2.0;
        return (lat, lon);
    }

    /// <summary>
    /// The latitude/longitude bounds of a grid SQUARE (the 4-character field+square, e.g.
    /// "FN31"), as (South, West, North, East) in degrees. A square is exactly 2° wide
    /// (longitude) and 1° tall (latitude). A 6-character locator is accepted and its
    /// containing square is used. Returns null for anything that is not a well-formed
    /// locator (never throws).
    ///
    /// Derived from the already-verified <see cref="ToLatLon"/> center ± half a cell, so it
    /// cannot drift from the decoder. Example (grounded): "FN31" → South 41, West −74,
    /// North 42, East −72 (center 41.5°N, 73°W). See MaidenheadLocatorTests.
    /// </summary>
    public static (double South, double West, double North, double East)? GridSquareBounds(string? locator)
    {
        if (string.IsNullOrWhiteSpace(locator)) return null;
        string g = locator.Trim();
        if (g.Length > 4) g = g[..4];        // the containing square of a 6-char locator
        if (g.Length != 4) return null;
        if (ToLatLon(g) is not { } c) return null;
        return (c.Latitude - 0.5, c.Longitude - 1.0, c.Latitude + 0.5, c.Longitude + 1.0);
    }

    /// <summary>
    /// Encode a latitude/longitude (degrees) to a Maidenhead locator — the inverse of
    /// <see cref="ToLatLon"/>. <paramref name="chars"/> is 6 (default, subsquare precision,
    /// e.g. "EN60ek") or 4 (square only, e.g. "EN60"); any other value is treated as 6.
    /// Fields are upper-case A–R and subsquares lower-case a–x, the usual convention.
    /// Returns null for a NaN or out-of-range coordinate (never throws).
    ///
    /// Grounded, not guessed: verified against the Wikipedia worked example (Munich
    /// 48.146°N, 11.625°E ⇒ JN58td) and round-trips with <see cref="ToLatLon"/>. See
    /// MaidenheadLocatorTests.
    /// </summary>
    public static string? FromLatLon(double latitude, double longitude, int chars = 6)
    {
        if (double.IsNaN(latitude) || double.IsNaN(longitude)) return null;
        if (latitude < -90.0 || latitude > 90.0 || longitude < -180.0 || longitude > 180.0) return null;
        if (chars != 4) chars = 6;

        // Shift into positive ranges: longitude 0..360, latitude 0..180.
        double lon = longitude + 180.0;
        double lat = latitude + 90.0;
        // Guard the exact upper edge so a pole / antimeridian stays in the last field (R/R).
        if (lon >= 360.0) lon = 359.999999;
        if (lat >= 180.0) lat = 179.999999;

        var sb = new StringBuilder(6);

        // Field: 18 columns of 20° / 18 rows of 10°, lettered A–R.
        int fieldLon = (int)(lon / 20.0);
        int fieldLat = (int)(lat / 10.0);
        sb.Append((char)('A' + fieldLon));
        sb.Append((char)('A' + fieldLat));
        lon -= fieldLon * 20.0;
        lat -= fieldLat * 10.0;

        // Square: 10 columns of 2° / 10 rows of 1°, digits 0–9.
        int sqLon = (int)(lon / 2.0);
        int sqLat = (int)(lat / 1.0);
        sb.Append((char)('0' + sqLon));
        sb.Append((char)('0' + sqLat));
        if (chars == 4) return sb.ToString();
        lon -= sqLon * 2.0;
        lat -= sqLat * 1.0;

        // Subsquare: 24 columns of (2/24)° / 24 rows of (1/24)°, letters a–x.
        int subLon = (int)(lon / (2.0 / 24.0));
        int subLat = (int)(lat / (1.0 / 24.0));
        if (subLon > 23) subLon = 23;
        if (subLat > 23) subLat = 23;
        sb.Append((char)('a' + subLon));
        sb.Append((char)('a' + subLat));
        return sb.ToString();
    }
}
