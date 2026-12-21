using System;
using System.IO;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// The Console layout's knobs (2026-12-21): the up/down resize cursor sat on top of the small knob and hid
/// the adjustment, so the knob uses the ordinary arrow. The tests do not reference the UI project, so the
/// control's source is read, as HelpMenuTests does.
/// </summary>
public class RotaryKnobCursorTests
{
    [Fact]
    public void Knob_UsesTheOrdinaryArrow_NotTheUpDownCursor()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "IcomRigControl.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        string code = File.ReadAllText(Path.Combine(dir!.FullName, "IcomRigControl.UI", "Views", "RotaryKnobControl.cs"));
        Assert.Contains("StandardCursorType.Arrow", code);
        Assert.DoesNotContain("SizeNorthSouth", code);
    }
}
