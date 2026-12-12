using System;
using System.Diagnostics;

namespace IcomRigControl.Services;

/// <summary>Opens a web address in the default browser. Never throws: a failure is reported through
/// <see cref="Failed"/> (the main window shows it in its status line).</summary>
public static class HelpLinks
{
    /// <summary>Replaced in tests with a fake that records the address.</summary>
    public static Action<string> Opener { get; set; } =
        url => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });

    public static event Action<string>? Failed;

    public static void Open(string url)
    {
        try { Opener(url); }
        catch (Exception ex)
        {
            Failed?.Invoke($"Could not open the web browser ({ex.Message}). The address is {url}");
        }
    }
}
