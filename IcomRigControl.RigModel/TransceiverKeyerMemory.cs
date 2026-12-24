using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IcomRigControl.CivEngine;

namespace IcomRigControl.RigModel;

/// <summary>
/// Group 4 of "control every radio feature Icom documents": the radio's own memory keyer,
/// M1-M8 (1A 02). The same command on all three radios (IC-705 reference p.20, IC-7300MK2
/// reference p.19, IC-7300 full manual p.19-10). Storing text never keys the radio; sending a
/// memory is done on the radio itself (or with the CW macros, command 17).
/// </summary>
public partial class Transceiver
{
    private readonly Dictionary<int, string> _keyerMemories = new();

    /// The memory keyer channels read back from the radio (1 = M1 … 8 = M8).
    public IReadOnlyDictionary<int, string> KeyerMemories => _keyerMemories;

    /// Raised when the radio reports a memory keyer channel's text.
    public event EventHandler<(int Channel, string Text)>? KeyerMemoryChanged;

    public Task ReadKeyerMemoryAsync(int channel, CancellationToken ct = default)
    {
        if (channel is < 1 or > 8) return Task.CompletedTask;
        return _transport.WriteAsync(_builder.ReadKeyerMemory(channel), ct);
    }

    /// Ask the radio for M1-M8; the replies arrive as KeyerMemoryChanged.
    public async Task ReadKeyerMemoriesAsync(CancellationToken ct = default)
    {
        for (int ch = 1; ch <= 8; ch++)
        {
            await ReadKeyerMemoryAsync(ch, ct);
            await Task.Delay(30, ct);
        }
    }

    /// Store text in a memory keyer channel (empty text clears it), then read it back so the
    /// app shows what the radio really kept.
    public async Task WriteKeyerMemoryAsync(int channel, string? text, CancellationToken ct = default)
    {
        if (channel is < 1 or > 8) return;
        await _transport.WriteAsync(_builder.WriteKeyerMemory(channel, text), ct);
        await Task.Delay(30, ct);
        await ReadKeyerMemoryAsync(channel, ct);
    }

    /// Handle a 1A 02 reply. Returns true when it was one.
    private bool ApplyKeyerMemoryFrame(CivFrame frame)
    {
        if (frame.Command != CivCommands.MemorySetMenu || frame.SubCommand != CivCommands.KeyerMemorySub)
            return false;
        if (frame.Data.Length < 1) return false;
        int channel = BcdCodec.DecodeBcdByte(frame.Data[0]);
        if (channel is < 1 or > 8) return false;
        var chars = new char[frame.Data.Length - 1];
        for (int i = 1; i < frame.Data.Length; i++) chars[i - 1] = (char)frame.Data[i];
        string text = new string(chars).TrimEnd();
        _keyerMemories[channel] = text;
        KeyerMemoryChanged?.Invoke(this, (channel, text));
        return true;
    }
}
