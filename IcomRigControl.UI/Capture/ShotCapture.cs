using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using IcomRigControl.CivEngine;
using IcomRigControl.Services;
using IcomRigControl.UI.ViewModels;
using IcomRigControl.UI.Views;

namespace IcomRigControl.UI.Capture;

/// <summary>
/// Dev-only screenshot harness (not shipped behavior). Enabled by the
/// <c>--capture-shots &lt;outdir&gt;</c> command-line argument. Opens every app
/// window in demo mode via its existing Open* command (fully wired, demo data)
/// (on a throw-away folder, never the operator's own settings or logs: <see cref="AppPaths.RedirectTo"/>)
/// and renders each to a PNG with Avalonia's RenderTargetBitmap — no desktop
/// screen-capture needed, so it is repeatable whenever the UI changes.
/// </summary>
public static class ShotCapture
{
    /// <summary>The command-line argument that starts this tool, followed by the folder for the pictures.</summary>
    public const string Argument = "--capture-shots";

    // Each tool window's Open* command (property name without the "Command"
    // suffix). The main window is rendered separately.
    private static readonly string[] Commands =
    {
        "OpenQsoLogger", "OpenMemoryEditor", "OpenAwards", "OpenGridMap", "OpenAnalytics",
        "OpenCwKeyer", "OpenCwDecode", "OpenCwTrainer", "OpenCwSendTrainer", "OpenRttyDecode",
        "OpenPskDecode", "OpenPskBand", "OpenOlivia", "OpenMt63Transmit", "OpenMt63Receive", "OpenFeldHellTransmit",
        "OpenFeldHellReceive", "OpenSstvTransmit", "OpenSstvReceive", "OpenWsprTransmit",
        "OpenWsprReceive", "OpenVoiceKeyer", "OpenAutoDrive", "OpenAntennaTune", "OpenRxAudio",
        "OpenDxCluster", "OpenPropagation", "OpenGreyLine", "OpenNcdxfBeacons", "OpenSatellite",
        "OpenFt8Traffic", "OpenBandmap", "OpenIcsForms", "OpenNetControl", "OpenStationBook", "OpenRadiogram",
        "OpenGoKit", "OpenAprsReceive", "OpenDStar", "OpenGpsDPrs", "OpenBattery",
        "OpenScheduler", "OpenSetClock", "OpenRadioMenu", "OpenBandEdges", "OpenOperatingProfiles", "OpenMacros",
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
            // Second lock on the door (Program.Main is the first): this tool changes settings as it goes.
            if (!AppPaths.IsRedirected)
                throw new InvalidOperationException("Refusing to run on the operator's own settings and logs.");
            var main = desktop.MainWindow!;

            // Give the demo a moment to produce a real waveform and let the scope size
            // its waterfall bitmap, then PUMP the waterfall completely full so there is no
            // un-filled white band at the bottom when the dashboard is captured.
            await Task.Delay(4000);
            Dispatcher.UIThread.RunJobs();
            FillWaterfall(main, vm);
            await CaptureAsync(main, Path.Combine(outDir, "MainWindow.png"), log);

            // A second dashboard shot with Receive-Only engaged, for the figures
            // that show the red TX-inhibit banner (transmitting-safely, coexistence).
            try
            {
                var pi = vm.GetType().GetProperty("TransmitInhibited");
                if (pi?.CanWrite == true)
                {
                    pi.SetValue(vm, true);
                    await Task.Delay(500); Dispatcher.UIThread.RunJobs();
                    FillWaterfall(main, vm);
                    await CaptureAsync(main, Path.Combine(outDir, "MainWindow_Inhibited.png"), log);
                    pi.SetValue(vm, false);
                    await Task.Delay(200); Dispatcher.UIThread.RunJobs();
                }
            }
            catch (Exception ex) { log.AppendLine("inhibited shot: " + ex.Message); }

            // The Console layout (Settings > Appearance > Main window layout), then back to Classic.
            try
            {
                vm.UseConsoleLayout = true;
                vm.LayoutName = MainLayoutName.Describe("Console", null,
                    Application.Current?.ActualThemeVariant == Avalonia.Styling.ThemeVariant.Dark ? "Dark" : "Light");
                await Task.Delay(1500); Dispatcher.UIThread.RunJobs();
                FillWaterfall(main, vm);
                await CaptureAsync(main, Path.Combine(outDir, "MainWindow_Console.png"), log);
                // The same view with the needle S-meter (Settings > Appearance > Signal meter).
                vm.Panel.UseNeedleMeter = true;
                await Task.Delay(500); Dispatcher.UIThread.RunJobs();
                FillWaterfall(main, vm);
                await CaptureAsync(main, Path.Combine(outDir, "MainWindow_Console_Needle.png"), log);
                vm.Panel.UseNeedleMeter = false;
                await Task.Delay(300); Dispatcher.UIThread.RunJobs();
                vm.Panel.ConsoleMoreExpanded = true;
                await Task.Delay(500); Dispatcher.UIThread.RunJobs();
                FillWaterfall(main, vm); // the waterfall shrank, so its picture starts empty again
                await CaptureAsync(main, Path.Combine(outDir, "MainWindow_Console_More.png"), log);
                vm.Panel.ConsoleMoreExpanded = false;
                vm.UseConsoleLayout = false;
                vm.LayoutName = MainLayoutName.Classic;
                await Task.Delay(500); Dispatcher.UIThread.RunJobs();
            }
            catch (Exception ex) { log.AppendLine("console shot: " + ex.Message); }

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
                    SeedDemoData(win);
                    await Task.Delay(300); Dispatcher.UIThread.RunJobs();
                    await CaptureAsync(win, Path.Combine(outDir, key + ".png"), log);
                    if (win.DataContext is NetControlViewModel netVm && netVm.CreateScriptReader() is { } reader)
                    {
                        reader.Index = 0;
                        var scriptWin = new NetScriptWindow { DataContext = reader };
                        scriptWin.Show();
                        await Task.Delay(500); Dispatcher.UIThread.RunJobs();
                        await CaptureAsync(scriptWin, Path.Combine(outDir, "NetScript.png"), log);
                        scriptWin.Close();
                    }
                    if (win.DataContext is StationBookViewModel bookVm)
                    {
                        bookVm.SeedDemoImport();
                        await Task.Delay(400); Dispatcher.UIThread.RunJobs();
                        await CaptureAsync(win, Path.Combine(outDir, "StationBook_Import.png"), log);
                    }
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

    /// <summary>
    /// Populate the two IC-705 receive windows (D-STAR, GPS/D-PRS) with a realistic
    /// worked example, so their figures show live received data instead of the empty
    /// "ready to receive" panels demo mode would otherwise leave. Any other window is
    /// left untouched. Dev-only (screenshot harness).
    /// </summary>
    /// <summary>
    /// Pump the dashboard's spectrum waterfall completely full before a capture, so the
    /// bottom of the panel is never left as an un-filled white band (the demo only scrolls
    /// in ~1 row per frame, so a timed wait can't reliably fill a tall panel). Pushes a few
    /// hundred lightly-jittered copies of the current demo waveform — stable carriers read
    /// as the same vertical streaks the live scope draws. Dev-only (screenshot harness).
    /// </summary>
    private static void FillWaterfall(Window main, MainWindowViewModel vm)
    {
        var scope = main.GetVisualDescendants().OfType<SpectrumScopeControl>().FirstOrDefault();
        if (scope == null) return;
        int[] baseWave = vm.Panel.Transceiver.LastWaveform;
        if (baseWave.Length == 0) return;
        var rnd = new Random(20261211);
        for (int i = 0; i < 400; i++)
        {
            var row = new int[baseWave.Length];
            for (int j = 0; j < row.Length; j++)
            {
                int v = baseWave[j] + rnd.Next(-8, 9);
                row[j] = v < 0 ? 0 : (v > 255 ? 255 : v);
            }
            scope.PushSweep(row);
        }
        Dispatcher.UIThread.RunJobs();
    }

    private static void SeedDemoData(Window win)
    {
        switch (win.DataContext)
        {
            case AntennaTuneViewModel tune:
                tune.SeedDemo();
                break;
            case NetControlViewModel net:
                net.SeedDemo();
                break;
            case StationBookViewModel book:
                book.SeedDemo();
                break;
            case PskBandViewModel band:
                band.SeedDemo();
                break;
            case SstvTransmitViewModel sstvSend:
                sstvSend.SeedDemo(SstvTestCard(sstvSend.SelectedMode.Mode));
                break;
            case SstvReceiveViewModel sstvRead:
                SeedSstvReceive(sstvRead);
                break;
            case DStarViewModel dv:
                dv.MyCall = "KE4CON";
                dv.MyNote = "705";
                dv.UrCall = "CQCQCQ";
                dv.Rpt1 = "";
                dv.Rpt2 = "";
                dv.TxMessage = "KE4CON mobile - Illinois";
                dv.RxCaller = "W1AW  (ARRL HQ)";
                dv.RxCalled = "CQCQCQ";
                dv.RxRepeaters = "W1AW  B / W1AW  G";
                dv.RxMessage = "Testing D-STAR from HQ 73";
                dv.Status = "Heard W1AW at 14:32:07.";
                // Grow the window so the whole Received (DV) block is in the shot, not cut off.
                win.SizeToContent = SizeToContent.Manual;
                win.MaxHeight = double.PositiveInfinity;
                win.Height = 900;
                break;
            case GpsDPrsViewModel gv:
                gv.HasMyFix = true;
                gv.MyPosition = "41.85000°N, 87.65000°W";
                gv.MyDetails = "180 m (591 ft)   ·   270°   ·   5.0 km/h   ·   2026-12-11 21:32:04Z";
                gv.MyGrid = "Grid: EN61";
                gv.Status = "Own GPS fix read at 14:32:04.";
                gv.Stations.Insert(0, new DPrsStationRow("W9XYZ-9")
                {
                    LastHeard = "14:31:12", Symbol = "/>",
                    Position = "41.88000°N, 87.63000°W",
                    Details = "200 m (656 ft)   ·   90°   ·   45.0 km/h",
                });
                gv.Stations.Insert(0, new DPrsStationRow("KC9ABC-7")
                {
                    LastHeard = "14:33:40", Symbol = "/[",
                    Position = "42.05000°N, 88.01000°W",
                    Details = "260 m (853 ft)   ·   0°",
                });
                break;
        }
    }

    // A picture of our own making to send: sky, hills, sun and a callsign.
    private static SstvImage SstvTestCard(SstvMode mode)
    {
        const int w = 640, h = 496;
        using var card = new RenderTargetBitmap(new PixelSize(w, h), new Vector(96, 96));
        using (var ctx = card.CreateDrawingContext())
        {
            var sky = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
                GradientStops = { new GradientStop(Color.FromRgb(30, 90, 190), 0), new GradientStop(Color.FromRgb(250, 190, 120), 1) },
            };
            ctx.FillRectangle(sky, new Rect(0, 0, w, h));
            ctx.DrawEllipse(new SolidColorBrush(Color.FromRgb(255, 235, 130)), null, new Point(480, 230), 55, 55);
            ctx.DrawEllipse(new SolidColorBrush(Color.FromRgb(60, 130, 70)), null, new Point(150, 520), 380, 190);
            ctx.DrawEllipse(new SolidColorBrush(Color.FromRgb(35, 95, 55)), null, new Point(540, 540), 330, 170);
            void Write(string text, double size, double y) => ctx.DrawText(new FormattedText(text,
                System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Bold), size, Brushes.White), new Point(36, y));
            Write("CQ SSTV", 76, 40);
            Write("KE4CON", 76, 380);
        }
        return SstvImageLoader.Fit(card, mode);
    }

    // The real receiver at work: the test card sent as sound, with noise added, read part of the way.
    private static void SeedSstvReceive(SstvReceiveViewModel vm)
    {
        const int rate = 44100;
        var mode = SstvMode.ScottieS1;
        float[] audio = SstvModulator.Modulate(SstvTestCard(mode), mode.Id, rate);
        var rnd = new Random(20261229);
        for (int i = 0; i < audio.Length; i++) audio[i] += (float)(0.5 * (rnd.NextDouble() + rnd.NextDouble() - 1));
        var result = SstvReceiver.Decode(audio[..(int)(audio.Length * 0.8)], rate);
        if (result.Image is { } image) vm.SeedDemo(new SstvProgress(result.Mode, image, result.LinesDecoded, mode.Lines));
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
