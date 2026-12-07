using System;
using System.Collections.Generic;
using System.Linq;

namespace IcomRigControl.Services;

/// <summary>
/// One station on the band map: the latest report that a callsign was heard on a
/// frequency. Pure data — no UI, no VFO knowledge (the view-model adds the
/// offset-from-your-dial for display).
/// </summary>
public record BandmapEntry(
    string Callsign,
    long FrequencyHz,
    string Spotter,
    string Comment,
    DateTime HeardUtc,
    bool IsNew)
{
    /// Frequency in kHz (as clusters report it), for display.
    public double FrequencyKHz => FrequencyHz / 1000.0;

    /// The amateur band this entry falls in (e.g. "20M"), via the shared classifier.
    public string Band => Bands.FromHz(FrequencyHz);
}

/// <summary>
/// A frequency-ordered, self-aging store of DX spots for a band map. Keeps exactly
/// one entry per callsign (the most recent report wins, so a station that moves is
/// shown at its new frequency), filters to a band, and prunes spots older than the
/// retention window so the map reflects who is on the band *now*.
///
/// Pure and unit-testable: no sockets, no UI, no clock of its own (callers pass the
/// current time to <see cref="Prune"/>), per the project's layering rules.
/// </summary>
public class Bandmap
{
    private readonly Dictionary<string, BandmapEntry> _byCall = new(StringComparer.OrdinalIgnoreCase);

    /// Spots older than this are dropped by <see cref="Prune"/>. 30 minutes is the
    /// usual band-map retention — long enough to be useful, short enough to stay current.
    public TimeSpan Retention { get; set; } = TimeSpan.FromMinutes(30);

    public int Count => _byCall.Count;

    /// <summary>
    /// Records a spot. Ignored if the callsign is blank or the frequency is not
    /// positive. If the call is already present, the entry is replaced only when
    /// this report is at least as recent as the stored one (so an out-of-order older
    /// spot can't overwrite a newer position).
    /// </summary>
    public void Add(string callsign, long frequencyHz, string spotter, string comment, DateTime heardUtc, bool isNew)
    {
        if (string.IsNullOrWhiteSpace(callsign) || frequencyHz <= 0) return;
        string key = callsign.Trim().ToUpperInvariant();
        if (_byCall.TryGetValue(key, out var existing) && existing.HeardUtc > heardUtc) return;
        _byCall[key] = new BandmapEntry(key, frequencyHz, spotter ?? "", comment ?? "", heardUtc, isNew);
    }

    /// Drops every entry older than <see cref="Retention"/> relative to nowUtc.
    /// Returns how many were removed.
    public int Prune(DateTime nowUtc)
    {
        var stale = _byCall.Where(kv => nowUtc - kv.Value.HeardUtc > Retention)
                           .Select(kv => kv.Key)
                           .ToList();
        foreach (var k in stale) _byCall.Remove(k);
        return stale.Count;
    }

    public void Clear() => _byCall.Clear();

    /// All entries on the given band, sorted by frequency ascending (low to high).
    public IReadOnlyList<BandmapEntry> Visible(string band) =>
        _byCall.Values.Where(e => e.Band == band)
                      .OrderBy(e => e.FrequencyHz)
                      .ToList();

    /// Every entry, sorted by frequency ascending (no band filter).
    public IReadOnlyList<BandmapEntry> All() =>
        _byCall.Values.OrderBy(e => e.FrequencyHz).ToList();

    /// The entry on the given band whose frequency is closest to referenceHz, or
    /// null if the band has no entries. Used to mark "nearest to your dial".
    public BandmapEntry? Nearest(string band, long referenceHz)
    {
        BandmapEntry? best = null;
        long bestDelta = long.MaxValue;
        foreach (var e in _byCall.Values)
        {
            if (e.Band != band) continue;
            long d = Math.Abs(e.FrequencyHz - referenceHz);
            if (d < bestDelta) { bestDelta = d; best = e; }
        }
        return best;
    }
}
