using Avalonia;
using Avalonia.Controls;

namespace IcomRigControl.UI.Theming;

/// <summary>
/// Makes any window fit the screen it opens on. A window's designed size can
/// exceed the usable area of a small display, pushing content (and buttons)
/// off-screen where no scrollbar can reach. Turning this on clamps the window
/// to ~95% of its screen's working area when it opens and re-centers it.
///
/// It is enabled app-wide by a single <c>Style Selector="Window"</c> setter in
/// App.axaml, so every window — including ones added later — gets the behavior
/// with no per-window code.
/// </summary>
public static class WindowFit
{
    public static readonly AttachedProperty<bool> AutoFitProperty =
        AvaloniaProperty.RegisterAttached<Window, bool>("AutoFit", typeof(WindowFit));

    public static void SetAutoFit(Window w, bool value) => w.SetValue(AutoFitProperty, value);
    public static bool GetAutoFit(Window w) => w.GetValue(AutoFitProperty);

    static WindowFit()
    {
        AutoFitProperty.Changed.AddClassHandler<Window>((window, e) =>
        {
            if (e.GetNewValue<bool>())
                window.Opened += (_, _) => Fit(window);
        });
    }

    private static void Fit(Window w)
    {
        var screen = w.Screens?.ScreenFromWindow(w) ?? w.Screens?.Primary;
        if (screen is null) return;

        double scale = screen.Scaling <= 0 ? 1.0 : screen.Scaling;
        double maxW = screen.WorkingArea.Width / scale * 0.95;
        double maxH = screen.WorkingArea.Height / scale * 0.95;

        bool resized = false;
        if (!double.IsNaN(w.Width) && w.Width > maxW) { w.Width = maxW; resized = true; }
        if (!double.IsNaN(w.Height) && w.Height > maxH) { w.Height = maxH; resized = true; }

        if (resized)
        {
            w.Position = new PixelPoint(
                screen.WorkingArea.X + (int)((screen.WorkingArea.Width - w.Width * scale) / 2),
                screen.WorkingArea.Y + (int)((screen.WorkingArea.Height - w.Height * scale) / 2));
        }
    }
}
