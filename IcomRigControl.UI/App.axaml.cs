using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core;
using Avalonia.Data.Core.Plugins;
using System.Linq;
using Avalonia.Markup.Xaml;
using IcomRigControl.Services;
using IcomRigControl.UI.Theming;
using IcomRigControl.UI.ViewModels;
using IcomRigControl.UI.Views;

namespace IcomRigControl.UI;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // Apply the saved theme (style / mode / accent) before any window is
        // created, so the first paint is already in the chosen look.
        var docsFolder = AppPaths.DataFolder;

        // One-time move of settings (and the passwords in them) out of Documents, which
        // OneDrive/iCloud can sync, into the per-user app-data folder. Never throws; what
        // happened is written to settings-migration.log beside the settings.
        string? moved = SettingsService.MoveFromOldFolder(docsFolder, AppPaths.SettingsFile);
        if (moved is not null)
        {
            try
            {
                System.IO.Directory.CreateDirectory(AppPaths.SettingsFolder);
                System.IO.File.AppendAllText(
                    System.IO.Path.Combine(AppPaths.SettingsFolder, "settings-migration.log"),
                    System.DateTime.Now + "  " + moved + System.Environment.NewLine);
            }
            catch { }
        }

        try
        {
            var settings = new SettingsService(AppPaths.SettingsFile).Load();
            ThemeManager.Apply(settings);
        }
        catch (System.Exception ex)
        {
            // Never let a theme problem stop the app from starting — fall back
            // to the built-in resource defaults — but log it (don't swallow).
            try
            {
                System.IO.Directory.CreateDirectory(docsFolder);
                System.IO.File.WriteAllText(
                    System.IO.Path.Combine(docsFolder, "theme-error.log"),
                    System.DateTime.Now + "\n" + ex);
            }
            catch { }
        }

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var mainVm = new MainWindowViewModel();
            desktop.MainWindow = new MainWindow
            {
                DataContext = mainVm,
            };

            // Dev-only screenshot harness: `--capture-shots <outdir>` renders app
            // windows to PNGs in demo mode, then exits. Not shipped behavior.
            var cmd = System.Environment.GetCommandLineArgs();
            int ci = System.Array.IndexOf(cmd, Capture.ShotCapture.Argument);
            if (ci >= 0 && ci + 1 < cmd.Length)
            {
                var outDir = cmd[ci + 1];
                Avalonia.Threading.Dispatcher.UIThread.Post(async () =>
                {
                    await System.Threading.Tasks.Task.Delay(1500); // let the main window show + settle
                    await Capture.ShotCapture.RunAsync(desktop, mainVm, outDir);
                }, Avalonia.Threading.DispatcherPriority.Background);
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}