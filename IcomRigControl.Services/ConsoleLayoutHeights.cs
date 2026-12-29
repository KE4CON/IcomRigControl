using System;

namespace IcomRigControl.Services;

/// <summary>
/// How tall the Console layout's two control areas may grow (Jim, 2026-12-29). On a laptop screen the knob
/// sections stop at 270 points and "More controls" at 240, and they scroll; the rest goes to the waterfall,
/// which Jim approved on his MacBook. On a taller screen (a desktop monitor) those caps used to stay put,
/// so every extra point went to the waterfall and the knobs still scrolled. Now, above
/// <see cref="StartGrowingAt"/>, half of the extra height goes to the knob sections, a quarter to More
/// controls and the rest stays with the waterfall. Below it nothing changes, so the laptop look stays as
/// approved. The threshold is a design choice: taller than any MacBook's full-screen panel.
/// </summary>
public static class ConsoleLayoutHeights
{
    /// <summary>Panel height, in points, below which the caps stay at their laptop values.</summary>
    public const double StartGrowingAt = 1000;

    public const double KnobSectionsCap = 270;
    public const double MoreControlsCap = 240;

    public const double KnobSectionsShare = 0.5;
    public const double MoreControlsShare = 0.25;

    /// <summary>The two caps for a Console panel this many points tall.</summary>
    public static (double KnobSections, double MoreControls) For(double panelHeight)
    {
        double extra = double.IsFinite(panelHeight) ? Math.Max(0, panelHeight - StartGrowingAt) : 0;
        return (KnobSectionsCap + extra * KnobSectionsShare, MoreControlsCap + extra * MoreControlsShare);
    }
}
