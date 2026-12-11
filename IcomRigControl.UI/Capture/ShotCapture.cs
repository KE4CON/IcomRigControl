using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Capture;

/// <summary>
/// Dev-only screenshot harness (not shipped behavior). Enabled by the
/// <c>--capture-shots &lt;outdir&gt;</c> command-line argument. Opens every app
/// window in demo mode via its existing Open* command (fully wired, demo data)
/// and renders each to a PNG with Avalonia's RenderTargetBitmap — no desktop
/// screen-capture needed, so it is repeatable whenever the UI changes.
/// </summary>
public static class ShotCapture
{
    // Each tool window's Open* command (property name without the "Command"
    // suffix). The main window is rendered separately.
    private static readonly string[] Commands =
    {
        "OpenQsoLogger", "OpenMemoryEditor", "OpenAwards", "OpenGridMap", "OpenAnalytics",
        "OpenCwKeyer", "OpenCwDecode", "OpenCwTrainer", "OpenCwSendTrainer", "OpenRttyDecode",
        "OpenPskDecode", "OpenMt63Transmit", "OpenMt63Receive", "OpenFeldHellTransmit",
        "OpenFeldHellReceive", "OpenSstvTransmit", "OpenSstvReceive", "OpenWsprTransmit",
        "OpenWsprReceive", "OpenVoiceKeyer", "OpenAutoDrive", "OpenRxAudio",
        "OpenDxCluster", "OpenPropagation", "OpenGreyLine", "OpenNcdxfBeacons", "OpenSatellite",
        "OpenFt8Traffic", "OpenBandmap", "OpenIcsForms", "OpenNetControl", "OpenRadiogram",
        "OpenGoKit", "OpenAprsReceive", "OpenDStar", "OpenGpsDPrs", "OpenBattery",
        "OpenScheduler", "OpenSetClock", "OpenRadioMenu", "OpenOperatingProfiles", "OpenMacros",
        "OpenAlerts", "OpenBackupRestore", "OpenBandDvr",
        "OpenRigServer", "OpenCompanionLauncher", "OpenWinlink", "OpenMqtt", "OpenWebRemote",
        "OpenRemoteAudio", "OpenSettings",
    };

    public static async Task RunAsync(IClassicDesktopStyleApplicationLifetime desktop,
                                      MainWindowViewModel vm, string outDir)
    {
        var log = new System.Text.StringBuilder();
        try
        {
            Directory.CreateDirectory(outDir);
            var main = desktop.MainWindow!;

            // Let the demo waterfall run a while so it fills the whole panel
            // (no un-filled white block) before the dashboard is captured.
            await Task.Delay(12000);
            Dispatcher.UIThread.RunJobs();
            await CaptureAsync(main, Path.Combine(outDir, "MainWindow.png"), log);

            foreach (var cmdName in Commands)
            {
                try
                {
                    var prop = vm.GetType().GetProperty(cmdName + "Command");
                    if (prop?.GetValue(vm) is not ICommand cmd) { log.AppendLine($"{cmdName}: no command"); continue; }
                    int before = desktop.Windows.Count;
                    cmd.Execute(null);
                    await Task.Delay(700);
                    Dispatcher.UIThread.RunJobs();
                    var win = desktop.Windows.LastOrDefault(w => !ReferenceEquals(w, main));
                    if (win == null || desktop.Windows.Count <= before)
                    {
                        log.AppendLine($"{cmdName}: no window opened (likely model-gated)");
                        continue;
                    }
                    var key = cmdName.StartsWith("Open") ? cmdName.Substring(4) : cmdName;
                    await CaptureAsync(win, Path.Combine(outDir, key + ".png"), log);
                    win.Close();
                    await Task.Delay(150);
                }
                catch (Exception ex)
                {
                    log.AppendLine($"{cmdName}: ERROR {ex.GetType().Name}: {ex.Message}");
                }
            }
            log.AppendLine("DONE OK");
        }
        catch (Exception ex)
        {
            log.AppendLine("FATAL: " + ex);
        }
        finally
        {
            try { File.WriteAllText(Path.Combine(outDir, "_log.txt"), log.ToString()); } catch { }
            desktop.Shutdown();
        }
    }

    private static async Task CaptureAsync(Window w, string path, System.Text.StringBuilder log)
    {
        await Task.Delay(400);
        Dispatcher.UIThread.RunJobs();

        double width = w.Bounds.Width > 0 ? w.Bounds.Width : (w.Width > 0 ? w.Width : 1100);
        double height = w.Bounds.Height > 0 ? w.Bounds.Height : (w.Height > 0 ? w.Height : 750);
        w.Measure(new Size(width, height));
        w.Arrange(new Rect(0, 0, width, height));
        Dispatcher.UIThread.RunJobs();
        await Task.Delay(100);

        var px = new PixelSize(Math.Max(1, (int)Math.Round(width)), Math.Max(1, (int)Math.Round(height)));
        using var rtb = new RenderTargetBitmap(px, new Vector(96, 96));
        rtb.Render(w);
        rtb.Save(path, new PngBitmapEncoderOptions());
        log.AppendLine($"saved {Path.GetFileName(path)} {px.Width}x{px.Height}");
    }
}
