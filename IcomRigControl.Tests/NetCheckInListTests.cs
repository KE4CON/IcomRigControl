using System;
using System.IO;
using System.Linq;
using IcomRigControl.Services;
using Xunit;

namespace IcomRigControl.Tests;

/// <summary>
/// Net logging part 2: the NetLogger-style check-in list — statuses, roles, state and county,
/// calling order, find, the regulars lookup, the member list import and the ADIF export — plus
/// the promise that a net saved before these fields existed still loads.
/// </summary>
public sealed class NetCheckInListTests : IDisposable
{
    private static readonly DateTime T0 = new(2026, 12, 23, 1, 0, 0, DateTimeKind.Utc);
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "irc-netlist-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_folder, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private static NetCheckIn Ci(string call, int minute, CheckInPriority p = CheckInPriority.Routine,
        bool traffic = false, bool ack = false, CheckInStatus status = CheckInStatus.Normal)
        => new(call, T0.AddMinutes(minute), Priority: p, HasTraffic: traffic, Acknowledged: ack, Status: status);

    [Fact]
    public void OldSavedNet_WithoutTheNewFields_StillLoads_WithDefaults()
    {
        // Exactly the shape part 1 (PR 200) wrote: no State, County, Status, Role, Mobile, Qrp,
        // FrequencyHz, Mode or Logged on the check-in.
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, NetSessionStore.CurrentFileName), """
            {
              "NetName": "Tuesday Night ARES Net",
              "NetControlCall": "KE4CON",
              "FrequencyHz": 3923000,
              "StartedUtc": "2026-12-23T01:00:00Z",
              "CheckIns": [
                {
                  "Callsign": "W1ABC",
                  "TimeUtc": "2026-12-23T01:02:00Z",
                  "Name": "John",
                  "Location": "Springfield",
                  "Priority": "Priority",
                  "HasTraffic": true,
                  "Comment": "two messages",
                  "Acknowledged": true
                }
              ],
              "ClosedUtc": null,
              "FormatVersion": 1
            }
            """);

        var (net, error) = new NetSessionStore(_folder).LoadCurrent();

        Assert.Null(error);
        NetCheckIn c = Assert.Single(net!.CheckIns);
        Assert.Equal("W1ABC", c.Callsign);
        Assert.Equal(CheckInPriority.Priority, c.Priority);
        Assert.True(c.Acknowledged);
        Assert.Equal("", c.State);
        Assert.Equal("", c.County);
        Assert.Equal(CheckInStatus.Normal, c.Status);
        Assert.Equal(NetRole.None, c.Role);
        Assert.False(c.Mobile);
        Assert.False(c.Qrp);
        Assert.Equal(0, c.FrequencyHz);
        Assert.Equal("", c.Mode);
        Assert.False(c.Logged);
    }

    [Fact]
    public void NewFields_RoundTripThroughTheStore()
    {
        var store = new NetSessionStore(_folder);
        var c = new NetCheckIn("W1ABC", T0, "John", "Springfield", State: "IL", County: "Sangamon",
            Status: CheckInStatus.ShortTime, Role: NetRole.Relay, Mobile: true, Qrp: true,
            FrequencyHz: 146_940_000, Mode: "FM", Logged: true);
        Assert.Null(store.SaveCurrent(new NetSessionRecord("Net", "KE4CON", 146_940_000, T0, new[] { c })));

        var (net, _) = store.LoadCurrent();

        Assert.Equal(c, Assert.Single(net!.CheckIns));
    }

    [Fact]
    public void Labels_ArePlainWords()
    {
        Assert.Equal("In net", NetLog.StatusLabel(CheckInStatus.Normal));
        Assert.Equal("Short time", NetLog.StatusLabel(CheckInStatus.ShortTime));
        Assert.Equal("Checked out", NetLog.StatusLabel(CheckInStatus.CheckedOut));
        Assert.Equal("Not heard", NetLog.StatusLabel(CheckInStatus.NotHeard));
        Assert.Equal("No response", NetLog.StatusLabel(CheckInStatus.NoResponse));
        Assert.Equal("", NetLog.RoleLabel(NetRole.None));
        Assert.Equal("Net control", NetLog.RoleLabel(NetRole.NetControl));
        Assert.Equal("Alternate NCO", NetLog.RoleLabel(NetRole.AlternateNco));
        Assert.Equal("Logger", NetLog.RoleLabel(NetRole.Logger));
        Assert.Equal("Relay", NetLog.RoleLabel(NetRole.Relay));
        Assert.Equal("Liaison", NetLog.RoleLabel(NetRole.Liaison));
        Assert.Equal("Calling order", NetLog.SortLabel(NetSortOrder.CallingOrder));
    }

    [Fact]
    public void CanCheckInAgain_OnlyWhenNoLongerInTheNet()
    {
        Assert.False(NetLog.CanCheckInAgain(Ci("W1ABC", 0)));
        Assert.False(NetLog.CanCheckInAgain(Ci("W1ABC", 0, status: CheckInStatus.ShortTime)));
        Assert.True(NetLog.CanCheckInAgain(Ci("W1ABC", 0, status: CheckInStatus.CheckedOut)));
        Assert.True(NetLog.CanCheckInAgain(Ci("W1ABC", 0, status: CheckInStatus.NotHeard)));
        Assert.True(NetLog.CanCheckInAgain(Ci("W1ABC", 0, status: CheckInStatus.NoResponse)));
    }

    [Fact]
    public void CallingOrder_PutsWaitingEmergencyFirst_CalledNext_GoneLast()
    {
        var roster = new[]
        {
            Ci("K1AAA", 0),                                               // routine, waiting
            Ci("K2BBB", 1, status: CheckInStatus.CheckedOut),             // gone
            Ci("K3CCC", 2, CheckInPriority.Emergency, ack: true),         // called already
            Ci("K4DDD", 3, traffic: true),                                // traffic, waiting
            Ci("K5EEE", 4, CheckInPriority.Emergency),                    // emergency, waiting
            Ci("K6FFF", 5, status: CheckInStatus.ShortTime),              // short time, waiting
            Ci("K7GGG", 6, CheckInPriority.Welfare),                      // welfare, waiting
            Ci("K8HHH", 7, CheckInPriority.Priority),                     // priority, waiting
        };

        var order = NetLog.Order(roster, NetSortOrder.CallingOrder).Select(c => c.Callsign).ToArray();

        Assert.Equal(new[] { "K5EEE", "K8HHH", "K7GGG", "K4DDD", "K6FFF", "K1AAA", "K3CCC", "K2BBB" }, order);
    }

    [Fact]
    public void Order_CheckInOrderAndCallsign()
    {
        var roster = new[] { Ci("W9ZZZ", 0), Ci("AA1AA", 1), Ci("K1AAA", 2) };

        Assert.Equal(new[] { "W9ZZZ", "AA1AA", "K1AAA" },
            NetLog.Order(roster, NetSortOrder.CheckInOrder).Select(c => c.Callsign));
        Assert.Equal(new[] { "AA1AA", "K1AAA", "W9ZZZ" },
            NetLog.Order(roster, NetSortOrder.Callsign).Select(c => c.Callsign));
    }

    [Fact]
    public void Matches_FindsAnyFieldIgnoringCase_BlankMatchesAll()
    {
        var c = new NetCheckIn("W1ABC", T0, "John", "Springfield", State: "IL", County: "Sangamon", Comment: "EOC");
        Assert.True(NetLog.Matches(c, ""));
        Assert.True(NetLog.Matches(c, null));
        Assert.True(NetLog.Matches(c, "w1a"));
        Assert.True(NetLog.Matches(c, "john"));
        Assert.True(NetLog.Matches(c, "SPRING"));
        Assert.True(NetLog.Matches(c, "il"));
        Assert.True(NetLog.Matches(c, "sangamon"));
        Assert.True(NetLog.Matches(c, "eoc"));
        Assert.False(NetLog.Matches(c, "K9"));
    }

    [Fact]
    public void Summary_CountsShortTimeCheckedOutAndNotWorked_AndOnlyWaitingAsNotYetCalled()
    {
        var roster = new[]
        {
            Ci("K1AAA", 0),
            Ci("K2BBB", 1, status: CheckInStatus.ShortTime),
            Ci("K3CCC", 2, status: CheckInStatus.CheckedOut),
            Ci("K4DDD", 3, status: CheckInStatus.NotHeard),
            Ci("K5EEE", 4, status: CheckInStatus.NoResponse),
        };

        var s = NetLog.Summarize(roster);

        Assert.Equal(5, s.Total);
        Assert.Equal(1, s.ShortTime);
        Assert.Equal(1, s.CheckedOut);
        Assert.Equal(2, s.NotWorked);
        Assert.Equal(2, s.Unacknowledged);   // K1AAA and K2BBB are still waiting
        string line = NetLog.SummaryLine(s);
        Assert.Contains("1 short time", line);
        Assert.Contains("2 not yet called", line);
        Assert.Contains("1 checked out", line);
        Assert.Contains("2 not heard / no response", line);
    }

    [Fact]
    public void Subject_NamesStatusRoleMobileQrpAndPlace()
    {
        var c = new NetCheckIn("W1ABC", T0, "John", "Springfield", State: "IL", County: "Sangamon",
            Status: CheckInStatus.ShortTime, Role: NetRole.Relay, Mobile: true, Qrp: true);

        string s = NetLog.CheckInSubject(c);

        Assert.Contains("short time", s);
        Assert.Contains("Relay", s);
        Assert.Contains("mobile", s);
        Assert.Contains("QRP", s);
        Assert.Contains("John, Springfield, Sangamon, IL", s);
    }

    [Fact]
    public void Csv_KeepsTheOldColumnsFirst_ThenAddsTheNewOnes()
    {
        var info = new NetSessionInfo("Net", "KE4CON", 3_923_000, T0);
        var c = new NetCheckIn("W1ABC", T0, State: "IL", County: "Sangamon", Status: CheckInStatus.CheckedOut,
            Role: NetRole.Logger, Mobile: true, Logged: true);

        string[] lines = NetLog.ToCsv(info, new[] { c }).Split("\r\n");

        Assert.Contains("Time (UTC),Call,Priority,Called,Traffic,Name,Location,Comment,State,County,Status,Role,Mobile,QRP,Logged", lines);
        Assert.Contains(lines, l => l.StartsWith("2026-12-23 0100,W1ABC,Routine,,,,,,IL,Sangamon,Checked out,Logger,Y,,Y"));
    }

    [Fact]
    public void Text_HasStatusAndRoleColumns()
    {
        var info = new NetSessionInfo("Net", "KE4CON", 3_923_000, T0);
        string text = NetLog.ToText(info, new[] { new NetCheckIn("W1ABC", T0, Status: CheckInStatus.ShortTime, Role: NetRole.Relay) });

        Assert.Contains("Status", text);
        Assert.Contains("Role", text);
        Assert.Contains("Short time", text);
        Assert.Contains("Relay", text);
    }

    [Fact]
    public void Regulars_NewestValuesWin_CountNets_SkipNotHeard_MemberListOnTop()
    {
        var older = new NetSessionRecord("Net", "KE4CON", 0, T0.AddDays(-7), new[]
        {
            new NetCheckIn("w1abc", T0.AddDays(-7), "Jon", "Springfield", State: "IL"),
            new NetCheckIn("K2BBB", T0.AddDays(-7), "Bob"),
        });
        var newer = new NetSessionRecord("Net", "KE4CON", 0, T0, new[]
        {
            new NetCheckIn("W1ABC", T0, "John", "", County: "Sangamon"),
            new NetCheckIn("K9NOT", T0, "Never", Status: CheckInStatus.NotHeard),
        });
        var members = new[] { new NetRegular("K2BBB", Name: "Robert", State: "TN"), new NetRegular("N0NEW", "Nell") };

        var map = NetLog.BuildRegulars(new[] { newer, older }, members);

        NetRegular w1 = map["W1ABC"];
        Assert.Equal("John", w1.Name);                 // newer name wins
        Assert.Equal("Springfield", w1.Location);      // blank newer value keeps the older one
        Assert.Equal("IL", w1.State);
        Assert.Equal("Sangamon", w1.County);
        Assert.Equal(2, w1.NetsAttended);
        Assert.Equal(T0, w1.LastSeenUtc);
        Assert.Equal("Robert", map["K2BBB"].Name);     // member list wins
        Assert.Equal("TN", map["K2BBB"].State);
        Assert.Equal(1, map["K2BBB"].NetsAttended);
        Assert.Equal(0, map["N0NEW"].NetsAttended);
        Assert.False(map.ContainsKey("K9NOT"));
    }

    [Fact]
    public void ParseMemberList_ReadsCommasTabsQuotesAndSkipsHeaderCommentsAndBadLines()
    {
        string text = "Call,Name,Location,State,County\r\n"
                    + "# club roster\n"
                    + "w1abc, John , \"Springfield, east\", il, Sangamon\n"
                    + "\n"
                    + "K2BBB\tBob\tKnoxville\tTN\tKnox\n"
                    + "not a call,x\n"
                    + "W1ABC,Again\n"
                    + "KE4CON/M\n";

        var (members, problems) = NetLog.ParseMemberList(text);

        Assert.Equal(3, members.Count);
        Assert.Equal(new NetRegular("W1ABC", "John", "Springfield, east", "IL", "Sangamon"), members[0]);
        Assert.Equal(new NetRegular("K2BBB", "Bob", "Knoxville", "TN", "Knox"), members[1]);
        Assert.Equal("KE4CON/M", members[2].Callsign);
        Assert.Equal(2, problems.Count);
        Assert.Contains(problems, p => p.StartsWith("Line 6:") && p.Contains("not a call"));
        Assert.Contains(problems, p => p.StartsWith("Line 7:") && p.Contains("listed twice"));
    }

    [Theory]
    [InlineData("KE4CON", true)]
    [InlineData("w1aw", true)]
    [InlineData("VE3/W1ABC", true)]
    [InlineData("K1", false)]
    [InlineData("CALLSIGN", false)]
    [InlineData("12345", false)]
    [InlineData("W1-ABC", false)]
    [InlineData("", false)]
    public void LooksLikeCallsign(string call, bool expected)
        => Assert.Equal(expected, NetLog.LooksLikeCallsign(call));

    [Fact]
    public void MemberList_RoundTripsThroughTheStore_AndMissingFileIsEmpty()
    {
        var store = new NetSessionStore(_folder);
        Assert.Empty(store.LoadMembers().Members);

        var members = new[] { new NetRegular("W1ABC", "John", "Springfield", "IL", "Sangamon") };
        Assert.Null(store.SaveMembers(members));
        var (back, error) = store.LoadMembers();

        Assert.Null(error);
        Assert.Equal(members, back);
    }

    [Fact]
    public void LoadMembers_DamagedFile_GivesAnErrorAndAnEmptyList()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, NetSessionStore.MembersFileName), "{ not json");

        var (members, error) = new NetSessionStore(_folder).LoadMembers();

        Assert.Empty(members);
        Assert.NotNull(error);
    }

    [Fact]
    public void LoadAllHistory_ReturnsEveryArchivedNetOldestFirst()
    {
        var store = new NetSessionStore(_folder);
        Assert.Null(store.Archive(new NetSessionRecord("B", "KE4CON", 0, T0, new[] { Ci("K1AAA", 0) }), T0.AddHours(1)));
        Assert.Null(store.Archive(new NetSessionRecord("A", "KE4CON", 0, T0.AddDays(-1), new[] { Ci("K1AAA", 0) }), T0));

        var all = store.LoadAllHistory();

        Assert.Equal(new[] { "A", "B" }, all.Select(n => n.NetName));
    }

    [Fact]
    public void Adif_OneRecordPerStationWorked_WithItsOwnFrequencyModeAndState()
    {
        var info = new NetSessionInfo("Tuesday Net", "KE4CON", 3_923_000, T0);
        var roster = new[]
        {
            new NetCheckIn("W1ABC", T0, "John", State: "il", FrequencyHz: 146_940_000, Mode: "FM"),
            new NetCheckIn("K2BBB", T0.AddMinutes(1), Mode: "CW"),                         // net frequency
            new NetCheckIn("K3CCC", T0.AddMinutes(2), Status: CheckInStatus.NotHeard),     // not worked
            new NetCheckIn("K4DDD", T0.AddMinutes(3), Status: CheckInStatus.NoResponse),   // not worked
            new NetCheckIn("K5EEE", T0.AddMinutes(4), Status: CheckInStatus.CheckedOut),   // worked, then left
        };

        var rows = NetLog.ToQsoRecords(info, roster);
        string adif = NetLog.ToAdif(info, roster);

        Assert.Equal(new[] { "W1ABC", "K2BBB", "K5EEE" }, rows.Select(r => r.Callsign));
        Assert.Equal("2M", rows[0].Band);
        Assert.Equal(146.94, rows[0].FrequencyMHz, 6);
        Assert.Equal("FM", rows[0].Mode);
        Assert.Equal("59", rows[0].RstSent);
        Assert.Equal("IL", rows[0].State);
        Assert.Equal("80M", rows[1].Band);
        Assert.Equal("599", rows[1].RstSent);
        Assert.Equal("", rows[2].Mode);                   // never recorded, so never guessed
        Assert.StartsWith("Tuesday Net · Check-in", rows[0].Notes);
        Assert.Contains("<EOH>", adif);
        Assert.Contains("<CALL:5>W1ABC", adif);
        Assert.Contains("<STATE:2>IL", adif);
        Assert.DoesNotContain("K3CCC", adif);
        Assert.DoesNotContain("K4DDD", adif);
        Assert.Equal(3, adif.Split("<EOR>").Length - 1);
    }

    [Theory]
    [InlineData("CW", "599")]
    [InlineData("CW-R", "599")]
    [InlineData("rtty", "599")]
    [InlineData("USB", "59")]
    [InlineData("FM", "59")]
    [InlineData("", "59")]
    public void ReportFor_Mode(string mode, string expected) => Assert.Equal(expected, NetLog.ReportFor(mode));
}
