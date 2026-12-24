using System;
using System.IO;
using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// Loading a club roster into the address book's member list: columns matched by heading in any order.
public class NetRosterTests
{
    [Fact]
    public void ColumnsAreMatchedByTheirHeadings_InAnyOrder_AndUnknownColumnsAreLeftOut()
    {
        var table = NetRoster.Read("\uFEFFState,E-mail,First Name,Last Name,Call Sign,City,County\n" +
                                   "tn,a@b.c,Ann,Baker,w4abc,Maryville,Blount\n");
        Assert.True(table.HasHeadingRow);
        var fields = NetRoster.GuessFields(table);
        Assert.Equal(new[] { RosterField.State, RosterField.Ignore, RosterField.Name, RosterField.LastName,
            RosterField.Callsign, RosterField.Location, RosterField.County }, fields);

        var (members, problems) = NetRoster.Apply(table, fields);
        Assert.Empty(problems);
        Assert.Equal(new NetRegular("W4ABC", "Ann Baker", "Maryville", "TN", "Blount"), Assert.Single(members));
    }

    [Fact]
    public void AFileWithNoHeadingRow_IsReadInTheOldOrder()
    {
        var table = NetRoster.Read("KE4CON,Jim,Knoxville,TN,Knox,Net manager\nK4XYZ,Bob\n");
        Assert.False(table.HasHeadingRow);
        var (members, _) = NetRoster.Apply(table, NetRoster.GuessFields(table));
        Assert.Equal(new NetRegular("KE4CON", "Jim", "Knoxville", "TN", "Knox", Notes: "Net manager"), members[0]);
        Assert.Equal("Bob", members[1].Name);
    }

    [Fact]
    public void HeadingsWithNoCallColumn_FindTheColumnThatHoldsCallsigns()
    {
        var table = NetRoster.Read("Member,Who\nW1ABC,Al\nK2BBB,Bea\n");
        var fields = NetRoster.GuessFields(table);
        Assert.Equal(RosterField.Callsign, fields[0]);
        Assert.Equal(RosterField.Ignore, fields[1]); // "Who" is not a known heading: left for the NCO to set in the preview
    }

    [Fact]
    public void CheckFields_NeedsOneCallColumn_AndNoFieldTwice()
    {
        Assert.Contains("callsigns", NetRoster.CheckFields(new[] { RosterField.Name, RosterField.State }));
        Assert.Contains("Two columns", NetRoster.CheckFields(new[] { RosterField.Callsign, RosterField.State, RosterField.State }));
        Assert.Null(NetRoster.CheckFields(new[] { RosterField.Ignore, RosterField.Callsign, RosterField.Ignore }));
    }

    [Fact]
    public void Apply_SkipsBadAndRepeatedCallsAndNamesTheLine()
    {
        var table = NetRoster.Read("Call,Name\n# comment\nW1ABC,Al\nnot a call,X\nW1ABC,Again\n");
        var (members, problems) = NetRoster.Apply(table, NetRoster.GuessFields(table));
        Assert.Single(members);
        Assert.Contains(problems, p => p.StartsWith("Line 4:") && p.Contains("not a callsign"));
        Assert.Contains(problems, p => p.StartsWith("Line 5:") && p.Contains("listed twice"));
    }

    [Fact]
    public void Merge_AddKeepsEveryoneAndNeverBlanksADetail_ReplaceStartsOver()
    {
        var existing = new[] { new NetRegular("W1ABC", "Al", "Boston", "MA", "Suffolk", Notes: "ARES"), new NetRegular("K2BBB", "Bea") };
        var second = new[] { new NetRegular("W1ABC", "Albert", "", "", ""), new NetRegular("N4NEW", "Nan") };

        var added = NetRoster.Merge(existing, second, replace: false);
        Assert.Equal(1, added.Added);
        Assert.Equal(1, added.Updated);
        Assert.Equal(new[] { "K2BBB", "N4NEW", "W1ABC" }, added.Members.Select(m => m.Callsign));
        var w1 = added.Members.Single(m => m.Callsign == "W1ABC");
        Assert.Equal(("Albert", "Boston", "MA", "Suffolk", "ARES"), (w1.Name, w1.Location, w1.State, w1.County, w1.Notes));

        var replaced = NetRoster.Merge(existing, second, replace: true);
        Assert.Equal(new[] { "N4NEW", "W1ABC" }, replaced.Members.Select(m => m.Callsign));
    }

    [Fact]
    public void AddressBookCorrections_StillWinOverALoadedRoster()
    {
        var members = new[] { new NetRegular("W1ABC", "Albert", "Boston", Notes: "from the roster") };
        var edits = new[] { new NetStationEdit("W1ABC", "Al", "Quincy", "MA", "", "my note") };
        var r = NetLog.BuildRegulars(Array.Empty<NetSessionRecord>(), members, edits)["W1ABC"];
        Assert.Equal(("Al", "Quincy", "my note"), (r.Name, r.Location, r.Notes));
        Assert.True(r.OnMemberList);

        var plain = NetLog.BuildRegulars(Array.Empty<NetSessionRecord>(), members)["W1ABC"];
        Assert.Equal("from the roster", plain.Notes); // a roster's notes now reach the address book
    }

    [Fact]
    public void TheBlankRosterFile_ReadsBackAsAllSixFields()
    {
        var table = NetRoster.Read(NetRoster.TemplateHeadings + "\r\n");
        Assert.True(table.HasHeadingRow);
        Assert.Empty(table.Rows);
        Assert.Equal(NetRoster.NoHeadingOrder, NetRoster.GuessFields(table));
    }
}
