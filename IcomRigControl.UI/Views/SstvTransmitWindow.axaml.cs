using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using IcomRigControl.UI.ViewModels;

namespace IcomRigControl.UI.Views;

public partial class SstvTransmitWindow : Window
{
    public SstvTransmitWindow()
    {
        InitializeComponent();
    }

    /// Opens a file picker for an image and hands the chosen file to the view-model to fit + preview.
    private async void OnChooseImageClick(object? sender, RoutedEventArgs e)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null || DataContext is not SstvTransmitViewModel vm) return;

        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choose an image to transmit",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Images")
                {
                    Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.bmp", "*.gif" }
                },
                FilePickerFileTypes.All
            }
        });

        var path = files.FirstOrDefault()?.TryGetLocalPath();
        if (!string.IsNullOrEmpty(path))
            vm.LoadImage(path);
    }
}
