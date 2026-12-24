using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.RigModel;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// "TX Band Edges" window (group 5 of "control every radio feature Icom documents", command 1E).
/// Shows the radio's fixed TX bands, read only, and its user band edges, which can be changed.
/// An edge can be changed only after it has been read, so nothing is replaced unseen.
/// </summary>
public partial class BandEdgesViewModel : ViewModelBase, IDisposable
{
    private readonly Transceiver _transceiver;

    /// The radio's fixed TX bands (1E 01), for reference.
    public ObservableCollection<string> FixedBands { get; } = new();

    /// The radio's user band edges (1E 03).
    public ObservableCollection<UserBandEdgeRow> UserEdges { get; } = new();

    [ObservableProperty] private string _status;

    public BandEdgesViewModel(Transceiver transceiver)
    {
        _transceiver = transceiver;
        _status = transceiver.IsConnected
            ? "Click Read from radio to see the radio's TX band edges."
            : "Connect to the radio first, then click Read from radio.";
        _transceiver.BandEdgesChanged += OnBandEdgesChanged;
        Rebuild();
    }

    private void OnBandEdgesChanged(object? sender, EventArgs e) => Dispatcher.UIThread.Post(Rebuild);

    private static string Mhz(long hz) => (hz / 1_000_000.0).ToString("0.000000", CultureInfo.InvariantCulture);

    private void Rebuild()
    {
        FixedBands.Clear();
        foreach (var (n, edge) in _transceiver.BandEdges.OrderBy(kv => kv.Key).Select(kv => (kv.Key, kv.Value)))
            FixedBands.Add($"{n,2}:  {Mhz(edge.Lower)} – {Mhz(edge.Higher)} MHz");

        foreach (var (n, edge) in _transceiver.UserBandEdges.OrderBy(kv => kv.Key).Select(kv => (kv.Key, kv.Value)))
        {
            var row = UserEdges.FirstOrDefault(r => r.Edge == n);
            if (row is null)
            {
                row = new UserBandEdgeRow(n);
                int at = 0;
                while (at < UserEdges.Count && UserEdges[at].Edge < n) at++;
                UserEdges.Insert(at, row);
            }
            row.SetFromRadio(Mhz(edge.Lower), Mhz(edge.Higher));
        }
    }

    [RelayCommand]
    private async Task ReadFromRadio()
    {
        if (!_transceiver.IsConnected)
        {
            Status = "Connect to the radio first.";
            return;
        }
        try
        {
            Status = "Reading the band edges…";
            await _transceiver.ReadBandEdgesAsync();
            Status = _transceiver.BandEdgeCount is null && _transceiver.UserBandEdgeCount is null
                ? "The radio did not answer. Check the connection and try again."
                : $"Read {_transceiver.BandEdgeCount ?? 0} fixed TX bands and {_transceiver.UserBandEdgeCount ?? 0} user band edges.";
        }
        catch (Exception ex)
        {
            Status = $"Read error: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task WriteEdge(UserBandEdgeRow? row)
    {
        if (row is null) return;
        if (!_transceiver.IsConnected)
        {
            Status = "Connect to the radio first.";
            return;
        }
        if (!TryMhz(row.Lower, out long lo) || !TryMhz(row.Higher, out long hi) || hi <= lo)
        {
            Status = $"Edge {row.Edge}: type the lower and higher edges in MHz, lower first (for example 14.000000 and 14.350000).";
            return;
        }
        try
        {
            bool sent = await _transceiver.SetUserBandEdgeAsync(row.Edge, lo, hi);
            Status = sent
                ? $"Sent edge {row.Edge}: {Mhz(lo)} – {Mhz(hi)} MHz. The box now shows what the radio kept."
                : $"Edge {row.Edge} was not sent: read the edges from the radio first.";
        }
        catch (Exception ex)
        {
            Status = $"Write error: {ex.Message}";
        }
    }

    private static bool TryMhz(string? text, out long hz)
    {
        hz = 0;
        if (!decimal.TryParse((text ?? "").Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var mhz))
            return false;
        if (mhz <= 0 || mhz >= 10_000) return false;
        hz = (long)decimal.Round(mhz * 1_000_000m);
        return true;
    }

    public void Dispose() => _transceiver.BandEdgesChanged -= OnBandEdgesChanged;
}

/// One user band edge (1E 03): editable lower and higher edges in MHz.
public partial class UserBandEdgeRow : ObservableObject
{
    public int Edge { get; }

    [ObservableProperty] private string _lower = "";
    [ObservableProperty] private string _higher = "";

    public UserBandEdgeRow(int edge) => Edge = edge;

    public void SetFromRadio(string lower, string higher)
    {
        Lower = lower;
        Higher = higher;
    }
}
