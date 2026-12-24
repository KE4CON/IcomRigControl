using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;

namespace IcomRigControl.RigModel;

/// <summary>
/// Group 5 of "control every radio feature Icom documents": the TX band edges (command 1E). The
/// radio's fixed TX bands (1E 00 / 01) are read only; its user band edges (1E 02 / 03) can be read
/// and set. The same command on all three radios (IC-705 reference pp.16-17, IC-7300MK2 reference
/// p.16, IC-7300 manual p.19-7). Setting an edge never keys the radio.
/// </summary>
public partial class Transceiver
{
    private readonly Dictionary<int, (long Lower, long Higher)> _bandEdges = new();
    private readonly Dictionary<int, (long Lower, long Higher)> _userBandEdges = new();

    /// How many fixed TX bands the radio reports (1E 00), once read.
    public int? BandEdgeCount { get; private set; }

    /// How many user band edges the radio has (1E 02), once read.
    public int? UserBandEdgeCount { get; private set; }

    public IReadOnlyDictionary<int, (long Lower, long Higher)> BandEdges => _bandEdges;
    public IReadOnlyDictionary<int, (long Lower, long Higher)> UserBandEdges => _userBandEdges;

    /// Raised when a band-edge count or edge arrives from the radio.
    public event EventHandler? BandEdgesChanged;

    /// Ask for both counts, wait for them, then ask for every edge. The edges arrive as replies.
    public async Task ReadBandEdgesAsync(CancellationToken ct = default)
    {
        BandEdgeCount = null;
        UserBandEdgeCount = null;
        await _transport.WriteAsync(_builder.ReadBandEdgeCount(), ct);
        await Task.Delay(30, ct);
        await _transport.WriteAsync(_builder.ReadUserBandEdgeCount(), ct);
        for (int i = 0; i < 40 && (BandEdgeCount is null || UserBandEdgeCount is null); i++)
            await Task.Delay(50, ct);

        for (int n = 1; n <= (BandEdgeCount ?? 0); n++)
        {
            await _transport.WriteAsync(_builder.ReadBandEdge(n), ct);
            await Task.Delay(30, ct);
        }
        for (int n = 1; n <= (UserBandEdgeCount ?? 0); n++)
        {
            await _transport.WriteAsync(_builder.ReadUserBandEdge(n), ct);
            await Task.Delay(30, ct);
        }
    }

    /// Set one user band edge, then read it back so the app shows what the radio kept. Refuses an
    /// edge number the radio did not report, and a lower edge that is not below the higher edge.
    public async Task<bool> SetUserBandEdgeAsync(int edge, long lowerHz, long higherHz, CancellationToken ct = default)
    {
        if (UserBandEdgeCount is not int count || edge < 1 || edge > count) return false;
        if (lowerHz <= 0 || higherHz <= lowerHz || higherHz > 9_999_999_999L) return false;
        await _transport.WriteAsync(_builder.SetUserBandEdge(edge, lowerHz, higherHz), ct);
        await Task.Delay(30, ct);
        await _transport.WriteAsync(_builder.ReadUserBandEdge(edge), ct);
        return true;
    }

    /// Handle a 1E reply. Returns true when it was one.
    private bool ApplyBandEdgeFrame(CivFrame frame)
    {
        if (frame.Command != CivCommands.BandEdge || frame.SubCommand is not byte sub) return false;
        switch (sub)
        {
            case CivCommands.BandEdgeCountSub when frame.Data.Length >= 1:
                BandEdgeCount = Math.Clamp(BcdCodec.DecodeBcdByte(frame.Data[0]), 0, 30);
                break;
            case CivCommands.UserBandEdgeCountSub when frame.Data.Length >= 1:
                UserBandEdgeCount = Math.Clamp(BcdCodec.DecodeBcdByte(frame.Data[0]), 0, 30);
                break;
            case CivCommands.BandEdgeReadSub when CivFrameBuilder.TryParseBandEdge(frame.Data, out var n, out var lo, out var hi):
                _bandEdges[n] = (lo, hi);
                break;
            case CivCommands.UserBandEdgeSub when CivFrameBuilder.TryParseBandEdge(frame.Data, out var n, out var lo, out var hi):
                _userBandEdges[n] = (lo, hi);
                break;
            default:
                return false;
        }
        BandEdgesChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }
}
