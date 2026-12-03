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
        try
        {
            var docsFolder = System.IO.Path.Combine(
                System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments), "IcomRigControl");
            var settings = new SettingsService(System.IO.Path.Combine(docsFolder, "settings.json")).Load();
            ThemeManager.Apply(settings);
        }
        catch
        {
            // Never let a theme problem stop the app from starting — fall back
            // to the built-in resource defaults.
        }

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainWindowViewModel(),
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}