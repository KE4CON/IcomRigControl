using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace IcomRigControl.UI.Views;

/// <summary>
/// A small reusable "are you absolutely sure?" modal confirmation, used before any
/// destructive (irreversible) file delete so an accidental click can't wipe a recording
/// or transcript. Returns true only if the user clicks Delete. See CLAUDE.md /
/// confirm-before-destructive-delete.
/// </summary>
public partial class ConfirmDialog : Window
{
    public ConfirmDialog()
    {
        InitializeComponent();
    }

    private void OnConfirm(object? sender, RoutedEventArgs e) => Close(true);
    private void OnCancel(object? sender, RoutedEventArgs e) => Close(false);

    /// <summary>Shows the dialog modally over <paramref name="owner"/> and resolves to
    /// the user's choice (true = Delete, false = Cancel/closed).</summary>
    public static async Task<bool> ShowAsync(Window owner, string message, string confirmLabel = "Delete")
    {
        var dlg = new ConfirmDialog();
        dlg.MessageText.Text = message;
        dlg.DeleteButton.Content = confirmLabel;
        return await dlg.ShowDialog<bool>(owner);
    }
}
