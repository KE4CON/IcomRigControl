using Avalonia.Controls;
using Avalonia.Interactivity;
using IcomRigControl.Services;

namespace IcomRigControl.UI.Views;

/// <summary>Help → About IcomRigControl: name, version, copyright and the GPL notice.</summary>
public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        NameAndVersion.Text = AppInfo.NameAndVersion();
        CopyrightText.Text = AppInfo.Copyright;
        LicenseText.Text = AppInfo.LicenseNotice;
    }

    private void OnManual(object? sender, RoutedEventArgs e) => HelpLinks.Open(AppInfo.ManualUrl);
    private void OnLicense(object? sender, RoutedEventArgs e) => HelpLinks.Open(AppInfo.LicenseUrl);
    private void OnSource(object? sender, RoutedEventArgs e) => HelpLinks.Open(AppInfo.SourceUrl);
    private void OnClose(object? sender, RoutedEventArgs e) => Close();
}
