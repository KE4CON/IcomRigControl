using System;
using System.IO;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Net logging part 3: several nets open at once. Each open net has its own slot (its own
/// saved file), slot 1 is the file part 1 always used, and every slot comes back after a crash.
/// </summary>
public sealed class NetSlotsTests : IDisposable
{
    private static readonly DateTime T0 = new(2026, 12, 23, 1, 0, 0, DateTimeKind.Utc);
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "irc-netslots-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_folder, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private static NetSessionRecord Net(string name, int checkins = 1, DateTime? started = null)
    {
        var list = new NetCheckIn[checkins];
        for (int i = 0; i < checkins; i++) list[i] = new NetCheckIn($"K{i}ABC", T0.AddMinutes(i));
        return new NetSessionRecord(name, "KE4CON", 3_923_000, started ?? T0, list);
    }

    [Fact]
    public void SlotOne_IsTheOriginalFile_OtherSlotsAreNumbered()
    {
        var store = new NetSessionStore(_folder);
        Assert.Equal(1, store.Slot);
        Assert.Equal(Path.Combine(_folder, NetSessionStore.CurrentFileName), store.CurrentFile);
        Assert.Equal(Path.Combine(_folder, "current-net-2.json"), store.ForSlot(2).CurrentFile);
        Assert.Equal(Path.Combine(_folder, "current-net-6.json"), store.ForSlot(NetSessionStore.MaxOpenNets).CurrentFile);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public void SlotOutsideTheRange_IsRefused(int slot)
        => Assert.Throws<ArgumentOutOfRangeException>(() => new NetSessionStore(_folder, slot));

    [Fact]
    public void TwoSlots_KeepTheirOwnNets()
    {
        var hf = new NetSessionStore(_folder, 1);
        var vhf = hf.ForSlot(2);
        Assert.Null(hf.SaveCurrent(Net("HF Net", 2)));
        Assert.Null(vhf.SaveCurrent(Net("2 m Net", 3)));

        Assert.Equal("HF Net", hf.LoadCurrent().Net!.NetName);
        Assert.Equal(2, hf.LoadCurrent().Net!.CheckIns.Count);
        Assert.Equal("2 m Net", vhf.LoadCurrent().Net!.NetName);
        Assert.Equal(3, vhf.LoadCurrent().Net!.CheckIns.Count);
    }

    [Fact]
    public void SlotsInProgress_ListsNetsWithCheckIns_AndUnreadableFiles_NotEmptyOnes()
    {
        var store = new NetSessionStore(_folder);
        Assert.Empty(store.SlotsInProgress());

        Assert.Null(store.SaveCurrent(Net("HF Net")));                     // slot 1, in progress
        Assert.Null(store.ForSlot(2).SaveCurrent(Net("Empty", 0)));         // slot 2, nothing to bring back
        Assert.Null(store.ForSlot(3).SaveCurrent(Net("2 m Net")));          // slot 3, in progress
        File.WriteAllText(store.ForSlot(5).CurrentFile, "{ not json");      // slot 5, damaged: its window reports it

        Assert.Equal(new[] { 1, 3, 5 }, store.SlotsInProgress());
    }

    [Fact]
    public void ArchivingOneSlot_LeavesTheOthers()
    {
        var store = new NetSessionStore(_folder);
        Assert.Null(store.SaveCurrent(Net("HF Net")));
        Assert.Null(store.ForSlot(2).SaveCurrent(Net("2 m Net", 1, T0.AddHours(1))));

        Assert.Null(store.ForSlot(2).Archive(store.ForSlot(2).LoadCurrent().Net!, T0.AddHours(2)));

        Assert.Equal(new[] { 1 }, store.SlotsInProgress());
        Assert.Single(store.ListHistory());
        Assert.Equal("HF Net", store.LoadCurrent().Net!.NetName);
    }

    [Fact]
    public void OtherSlotHolding_FindsTheSameNetOpenElsewhere()
    {
        var store = new NetSessionStore(_folder);
        var net = Net("HF Net");
        Assert.Null(store.ForSlot(2).SaveCurrent(net));

        Assert.Equal(2, store.OtherSlotHolding(net));
        Assert.Null(store.ForSlot(2).OtherSlotHolding(net));               // its own slot doesn't count
        Assert.Null(store.OtherSlotHolding(Net("HF Net", 1, T0.AddDays(1)))); // another night's net
        Assert.Null(store.OtherSlotHolding(Net("Other Net")));
    }
}
