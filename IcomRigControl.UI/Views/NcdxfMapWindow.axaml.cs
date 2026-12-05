using Avalonia.Controls;

namespace IcomRigControl.UI.Views;

public partial class NcdxfMapWindow : Window
{
    public NcdxfMapWindow()
    {
        InitializeComponent();
    }

    // The DataContext (NcdxfBeaconMonitorViewModel) is owned by the Beacons window and
    // shared with this map so the live signal tally is the same — so this window must
    // NOT dispose it on close.
}
