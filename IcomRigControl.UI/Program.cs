using Avalonia;
using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using IcomRigControl.Services;

namespace IcomRigControl.UI;

sealed class Program
{
    [DllImport("kernel32.dll")]
    private static extern bool AttachConsole(int dwProcessId);
    private const int ATTACH_PARENT_PROCESS = -1;

    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        if (Array.IndexOf(args, "--headless-server") >= 0)
        {
            // The project is built as OutputType=WinExe (no console window
            // by default, since this is normally a GUI app). Attach to the
            // launching terminal's console so Console.WriteLine output from
            // headless mode is actually visible, on Windows specifically —
            // this is a no-op (and harmless) on macOS/Linux, where console
            // I/O works normally regardless of OutputType.
            if (OperatingSystem.IsWindows())
            {
                AttachConsole(ATTACH_PARENT_PROCESS);
            }

            // Phase 9: headless remote-control server mode. Skips Avalonia
            // entirely — intended for running on a Pi next to the radio with
            // no display attached, serving CivTcpServer to remote clients.
            HeadlessServer.RunAsync(args).GetAwaiter().GetResult();
            return;
        }

        // Developer-only picture-taking tool. It opens every window and flips settings such as
        // Receive-Only, so it must never run on the operator's own files or radio: move every folder to a
        // new throw-away one BEFORE anything is loaded, and do not start at all if that fails.
        int shots = Array.IndexOf(args, Capture.ShotCapture.Argument);
        if (shots >= 0)
        {
            if (shots + 1 >= args.Length)
            {
                Console.Error.WriteLine($"Usage: {Capture.ShotCapture.Argument} <folder for the pictures>");
                Environment.ExitCode = 2;
                return;
            }
            string throwaway = System.IO.Directory.CreateTempSubdirectory("irc-shots-").FullName;
            using (AppPaths.RedirectTo(throwaway))
                BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
            // Left behind only if a log file is still open; it holds demo data, nothing of the operator's.
            try { System.IO.Directory.Delete(throwaway, recursive: true); }
            catch (Exception ex) { Console.Error.WriteLine($"Could not delete {throwaway}: {ex.Message}"); }
            return;
        }

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}