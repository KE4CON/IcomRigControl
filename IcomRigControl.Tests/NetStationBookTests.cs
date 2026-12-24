using System;
using System.IO;
using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// Net logging: the station address book. Corrections made there are the NCO's own word and
/// must be what fills in at the station's next check-in (Jim, 2026-12-24).
public class NetStationBookTests
{
    private static readonly DateTime T = new(2026, 12, 1, 1, 0, 0, DateTimeKind.Utc);

    private static NetSessionRecord Net(DateTime start, params NetCheckIn[] checkIns)
        => new("Tuesday ARES", "KE4CON", 3_923_000, start, checkIns.ToList());

    [Fact]
    public void Edit_WinsOverPastNetsAndTheMemberList_IncludingABlankedBox()
    {
        var past = new[] { Net(T, new NetCheckIn("W4ABC", T, "Annie", "Maryville", State: "TN", County: "Blount")) };
        var members = new[] { new NetRegular("W4ABC", "Ann B.", "Alcoa") };
        var edits = new[] { new NetStationEdit("w4abc", "Ann", "Maryville", "tn", "", "EOC liaison") };

        var r = NetLog.BuildRegulars(past, members, edits)["W4ABC"];

        Assert.Equal("Ann", r.Name);
        Assert.Equal("Maryville", r.Location);
        Assert.Equal("TN", r.State);
        Assert.Equal("", r.County);            // blanked on purpose: stays blank
        Assert.Equal("EOC liaison", r.Notes);
        Assert.True(r.Edited);
        Assert.True(r.OnMemberList);
        Assert.Equal(1, r.NetsAttended);      // attendance still comes from the nets
        Assert.Equal(T, r.LastSeenUtc);
    }

    [Fact]
    public void LaterNets_DoNotOverwriteACorrection()
    {
        // A station that keeps checking in with an old name: the correction still wins.
        var past = new[]
        {
            Net(T, new NetCheckIn("K4XYZ", T, "Robert", "Sevierville")),
            Net(T.AddDays(7), new NetCheckIn("K4XYZ", T.AddDays(7), "Robert", "Sevierville")),
        };
        var r = NetLog.BuildRegulars(past, null, new[] { new NetStationEdit("K4XYZ", "Bob", "Sevierville") })["K4XYZ"];
        Assert.Equal("Bob", r.Name);
        Assert.Equal(2, r.NetsAttended);
    }

    [Fact]
    public void StationAddedByHand_IsKnown_AndHintCarriesTheNote()
    {
        var map = NetLog.BuildRegulars(Array.Empty<NetSessionRecord>(), null,
            new[] { new NetStationEdit("WB4NEW", "Erin", "Clinton", "TN", "Anderson", "New member, first net soon") });
        var r = map["WB4NEW"];
        Assert.Equal(0, r.NetsAttended);
        string hint = NetLog.FillInHint(r);
        Assert.Contains("address book", hint);
        Assert.Contains("Note: New member, first net soon", hint);
    }

    [Fact]
    public void UpsertAndRemove_KeepOneEditPerCall()
    {
        var list = NetLog.UpsertEdit(Array.Empty<NetStationEdit>(), new NetStationEdit("ke4con", "Jim"));
        list = NetLog.UpsertEdit(list, new NetStationEdit("KE4CON", "James"));
        list = NetLog.UpsertEdit(list, new NetStationEdit("W4ABC", "Ann"));
        Assert.Equal(new[] { "KE4CON", "W4ABC" }, list.Select(e => e.Callsign));
        Assert.Equal("James", list[0].Name);
        list = NetLog.RemoveEdit(list, "ke4con");
        Assert.Equal(new[] { "W4ABC" }, list.Select(e => e.Callsign));
    }

    [Fact]
    public void AddressBook_IsByCallsign_AndFindsNotesToo()
    {
        var map = NetLog.BuildRegulars(
            new[] { Net(T, new NetCheckIn("W4ABC", T, "Ann"), new NetCheckIn("K4XYZ", T, "Bob")) }, null,
            new[] { new NetStationEdit("K4XYZ", "Bob", Notes: "Has a generator") });
        Assert.Equal(new[] { "K4XYZ", "W4ABC" }, NetLog.AddressBook(map).Select(r => r.Callsign));
        Assert.Equal(new[] { "K4XYZ" }, NetLog.AddressBook(map, "generator").Select(r => r.Callsign));
        Assert.Equal(new[] { "W4ABC" }, NetLog.AddressBook(map, "ann").Select(r => r.Callsign));
    }

    [Fact]
    public void Store_SavesEdits_LoadStationsCombinesAll_AndADamagedFileFallsBack()
    {
        string dir = Path.Combine(Path.GetTempPath(), "stationbook-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new NetSessionStore(dir);
            Assert.Null(store.SaveMembers(new[] { new NetRegular("N4QRP", "Carol") }));
            Assert.Null(store.SaveStationEdits(new[] { new NetStationEdit("W4ABC", "Ann") }));
            Assert.Null(store.SaveStationEdits(new[] { new NetStationEdit("W4ABC", "Ann"), new NetStationEdit("KJ4DEF", "Dave") }));

            var (stations, error) = store.ForSlot(2).LoadStations(); // every window shares one book
            Assert.Null(error);
            Assert.Equal(new[] { "KJ4DEF", "N4QRP", "W4ABC" }, NetLog.AddressBook(stations).Select(r => r.Callsign));

            File.WriteAllText(store.StationsFile, "[ broken");
            var (edits, err) = store.LoadStationEdits();
            Assert.NotNull(err);
            Assert.Equal(new[] { "W4ABC" }, edits.Select(e => e.Callsign)); // the copy before the last save
            Assert.Contains(Directory.GetFiles(dir), f => Path.GetFileName(f).StartsWith("stations.json.damaged"));
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch (IOException) { }
        }
    }

    [Fact]
    public void OldMemberFiles_StillLoad()
    {
        // members.json written by part 2 has no Notes / OnMemberList / Edited fields.
        string dir = Path.Combine(Path.GetTempPath(), "stationbook-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(dir);
            var store = new NetSessionStore(dir);
            File.WriteAllText(store.MembersFile, "[{\"Callsign\":\"N4QRP\",\"Name\":\"Carol\",\"Location\":\"Oak Ridge\",\"State\":\"TN\",\"County\":\"Anderson\",\"NetsAttended\":0,\"LastSeenUtc\":null}]");
            var (members, error) = store.LoadMembers();
            Assert.Null(error);
            Assert.Equal("Carol", members.Single().Name);
            Assert.Equal("", members.Single().Notes);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch (IOException) { }
        }
    }
}
