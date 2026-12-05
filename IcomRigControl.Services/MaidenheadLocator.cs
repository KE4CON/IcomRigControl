using System.Globalization;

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
}
