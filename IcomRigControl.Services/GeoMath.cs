namespace IcomRigControl.Services;

/// <summary>
/// Great-circle geometry on a spherical earth — path distance, initial bearing, and the
/// midpoint of a path. Standard haversine and spherical-trig formulas (Ed Williams'
/// Aviation Formulary / movable-type.co.uk "Calculate distance, bearing and more between
/// Latitude/Longitude points"), pure and unit-testable. The propagation forecaster uses
/// these to reason about how long a path is and where its ionospheric midpoint falls.
/// Longitude is east-positive; latitude north-positive; all angles in degrees.
/// </summary>
public static class GeoMath
{
    private const double Deg = Math.PI / 180.0;
    // Mean earth radius (km), the IUGG value used by the standard formulas above.
    public const double EarthRadiusKm = 6371.0;

    /// Great-circle (shortest-path) distance in kilometers between two points.
    public static double DistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        double dLat = (lat2 - lat1) * Deg, dLon = (lon2 - lon1) * Deg;
        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                 + Math.Cos(lat1 * Deg) * Math.Cos(lat2 * Deg) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * EarthRadiusKm * Math.Asin(Math.Min(1.0, Math.Sqrt(a)));
    }

    /// Initial great-circle bearing in degrees (0..360, 0 = due north) from point 1 to 2.
    public static double BearingDeg(double lat1, double lon1, double lat2, double lon2)
    {
        double p1 = lat1 * Deg, p2 = lat2 * Deg, dLon = (lon2 - lon1) * Deg;
        double y = Math.Sin(dLon) * Math.Cos(p2);
        double x = Math.Cos(p1) * Math.Sin(p2) - Math.Sin(p1) * Math.Cos(p2) * Math.Cos(dLon);
        return ((Math.Atan2(y, x) / Deg) + 360) % 360;
    }

    /// The half-way point along the great-circle path between the two points.
    public static (double Lat, double Lon) Midpoint(double lat1, double lon1, double lat2, double lon2)
    {
        double p1 = lat1 * Deg, p2 = lat2 * Deg, l1 = lon1 * Deg, dLon = (lon2 - lon1) * Deg;
        double bx = Math.Cos(p2) * Math.Cos(dLon);
        double by = Math.Cos(p2) * Math.Sin(dLon);
        double pm = Math.Atan2(Math.Sin(p1) + Math.Sin(p2),
                               Math.Sqrt((Math.Cos(p1) + bx) * (Math.Cos(p1) + bx) + by * by));
        double lm = l1 + Math.Atan2(by, Math.Cos(p1) + bx);
        // Normalize longitude to -180..+180.
        return (pm / Deg, (((lm / Deg) + 540) % 360) - 180);
    }
}
