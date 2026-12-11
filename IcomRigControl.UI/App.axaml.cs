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
        var docsFolder = System.IO.Path.Combine(
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments), "IcomRigControl");
        try
        {
            var settings = new SettingsService(System.IO.Path.Combine(docsFolder, "settings.json")).Load();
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
            int ci = System.Array.IndexOf(cmd, "--capture-shots");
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