using System;

namespace IcomRigControl.Services;

/// <summary>
/// Turning an on-screen knob by moving the mouse round it in a circle (Jim, 2026-12-24: up-and-down drags
/// were how the knobs worked, and following the circle "stops turning" partway). Pure geometry, so it can
/// be tested without a window: the knob control calls <see cref="PositionChange"/> on every mouse move.
/// </summary>
/// <remarks>
/// The turn is RELATIVE: grabbing a knob never makes it jump to where the mouse is, and only the angle
/// moved since the last mouse position counts. The change is taken the short way round (never more than
/// half a turn per move), so crossing the gap at the bottom of the knob, or the -180/+180 line, does not
/// throw the value from one end to the other. Moves very close to the center are ignored, because the
/// angle there swings wildly for a pixel of movement.
/// </remarks>
public static class KnobTurn
{
    /// Radians of the knob's sweep from minimum to maximum (270 degrees, 7:30 to 4:30 o'clock).
    public const double SweepRadians = 1.5 * Math.PI;

    /// Closer than this to the center (pixels), a mouse move does not turn the knob.
    public const double DeadZonePixels = 4;

    /// <summary>
    /// How far (as a fraction of the knob's whole range) a mouse move from (x0, y0) to (x1, y1) turns a
    /// knob centered on (cx, cy). Screen coordinates (y grows downward), so clockwise is positive = up.
    /// </summary>
    public static double PositionChange(double cx, double cy, double x0, double y0, double x1, double y1)
    {
        if (Math.Sqrt((x0 - cx) * (x0 - cx) + (y0 - cy) * (y0 - cy)) < DeadZonePixels) return 0;
        if (Math.Sqrt((x1 - cx) * (x1 - cx) + (y1 - cy) * (y1 - cy)) < DeadZonePixels) return 0;
        double a0 = Math.Atan2(y0 - cy, x0 - cx);
        double a1 = Math.Atan2(y1 - cy, x1 - cx);
        double d = a1 - a0;
        while (d > Math.PI) d -= 2 * Math.PI;
        while (d < -Math.PI) d += 2 * Math.PI;
        return d / SweepRadians;
    }
}
