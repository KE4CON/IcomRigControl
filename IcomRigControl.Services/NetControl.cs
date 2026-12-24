using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace IcomRigControl.Services;

/// <summary>
/// How a check-in is prioritized on a directed net, lowest to highest. The net control
/// operator (NCO) clears Emergency and Priority traffic first. "Welfare" is the standard
/// EMCOMM category for health-and-welfare messages (routine personal messages), which sit
/// below Priority but are called out so the NCO can group them.
/// </summary>
public enum CheckInPriority
{
    Routine = 0,
    Welfare = 1,
    Priority = 2,
    Emergency = 3,
}

/// <summary>
/// Where a station stands in the net after checking in. <see cref="Normal"/> is "in the net";
/// <see cref="ShortTime"/> means the station asked to be called early because they must leave
/// soon; <see cref="CheckedOut"/> means they have left; <see cref="NotHeard"/> and
/// <see cref="NoResponse"/> record a station that was on the list but could not be worked.
/// </summary>
public enum CheckInStatus
{
    Normal = 0,
    ShortTime = 1,
    CheckedOut = 2,
    NotHeard = 3,
    NoResponse = 4,
}

/// <summary>A job a station holds on this net. <see cref="None"/> is an ordinary check-in.</summary>
public enum NetRole
{
    None = 0,
    NetControl = 1,
    AlternateNco = 2,
    Logger = 3,
    Relay = 4,
    Liaison = 5,
}

/// <summary>How the roster is listed on screen. The saved roster always keeps check-in order.</summary>
public enum NetSortOrder
{
    CheckInOrder = 0,
    CallingOrder = 1,
    Callsign = 2,
}

/// <summary>
/// One station checking in to a directed net: who they are, when they checked in, and what
/// they bring (traffic / priority). <see cref="Acknowledged"/> is the NCO's "I've called this
/// station" flag. Immutable; the view-model replaces a row with an edited copy (records give
/// value equality, so the collection update is a straight swap).
/// Fields after <see cref="Acknowledged"/> were added later (net logging part 2). They all have
/// defaults, so a net saved before they existed still loads, with every new field at its default.
/// <see cref="FrequencyHz"/> and <see cref="Mode"/> are what the radio was on when the station
/// checked in (0 / "" when not known); <see cref="Logged"/> is set once the check-in has been
/// written to the QSO log, so "Log all" never writes a station twice.
/// </summary>
public record NetCheckIn(
    string Callsign,
    DateTime TimeUtc,
    string Name = "",
    string Location = "",
    CheckInPriority Priority = CheckInPriority.Routine,
    bool HasTraffic = false,
    string Comment = "",
    bool Acknowledged = false,
    string State = "",
    string County = "",
    CheckInStatus Status = CheckInStatus.Normal,
    NetRole Role = NetRole.None,
    bool Mobile = false,
    bool Qrp = false,
    long FrequencyHz = 0,
    string Mode = "",
    bool Logged = false);

/// <summary>
/// What the program remembers about a station from earlier nets or from a member list the NCO
/// loaded, used to fill in the check-in form when the call is typed. <see cref="NetsAttended"/> is
/// how many past nets the station checked in to (0 for a member-list entry never seen on a net).
/// </summary>
public record NetRegular(
    string Callsign,
    string Name = "",
    string Location = "",
    string State = "",
    string County = "",
    int NetsAttended = 0,
    DateTime? LastSeenUtc = null,
    string Notes = "",
    bool OnMemberList = false,
    bool Edited = false);

/// <summary>
/// A station the NCO corrected or added by hand in the station address book. It is the NCO's
/// own word, so it wins over past nets and the member list: all four details are taken from it
/// as they stand (a blank box stays blank). Kept in <c>stations.json</c> in the Nets folder.
/// </summary>
public record NetStationEdit(
    string Callsign,
    string Name = "",
    string Location = "",
    string State = "",
    string County = "",
    string Notes = "",
    DateTime? EditedUtc = null);

/// <summary>The net's identifying details, filled in by the NCO (never guessed).</summary>
public record NetSessionInfo(string NetName, string NetControlCall, long FrequencyHz, DateTime StartedUtc);

/// <summary>A tally of a net's check-ins by category, for the live summary line.</summary>
public record NetSummary(
    int Total,
    int Routine,
    int Welfare,
    int Priority,
    int Emergency,
    int WithTraffic,
    int Acknowledged,
    int Unacknowledged,
    int ShortTime = 0,
    int CheckedOut = 0,
    int NotWorked = 0);

/// <summary>
/// Pure, deterministic helpers for a Net Control roster — normalization, de-duplication,
/// a category tally, the printable/CSV net report, and a bridge that turns the roster into
/// ICS 309 communications-log rows (so a net can be filed on the same federal-style form the
/// QSO log uses). No clock, no disk, no radio here, so every line is unit-testable and the
/// text output diffs cleanly. Lines use "\r\n" to match the ICS 309 exporter.
/// </summary>
public static class NetLog
{
    /// <summary>Upper-cases and trims a callsign; null/blank becomes "".</summary>
    public static string NormalizeCall(string? call) => (call ?? "").Trim().ToUpperInvariant();

    /// <summary>The plain-language label for a priority (used in the report and the UI badge).</summary>
    public static string PriorityLabel(CheckInPriority p) => p switch
    {
        CheckInPriority.Emergency => "EMERGENCY",
        CheckInPriority.Priority => "Priority",
        CheckInPriority.Welfare => "Welfare",
        _ => "Routine",
    };

    /// <summary>True if <paramref name="call"/> (normalized) is already in the roster.</summary>
    public static bool IsDuplicate(IEnumerable<NetCheckIn> existing, string? call)
    {
        string c = NormalizeCall(call);
        if (c.Length == 0) return false;
        return existing.Any(x => x.Callsign == c);
    }

    /// <summary>Counts the roster by category for the live summary.</summary>
    public static NetSummary Summarize(IEnumerable<NetCheckIn> checkins)
    {
        var list = checkins as IReadOnlyList<NetCheckIn> ?? checkins.ToList();
        return new NetSummary(
            Total: list.Count,
            Routine: list.Count(c => c.Priority == CheckInPriority.Routine),
            Welfare: list.Count(c => c.Priority == CheckInPriority.Welfare),
            Priority: list.Count(c => c.Priority == CheckInPriority.Priority),
            Emergency: list.Count(c => c.Priority == CheckInPriority.Emergency),
            WithTraffic: list.Count(c => c.HasTraffic),
            Acknowledged: list.Count(c => c.Acknowledged),
            Unacknowledged: list.Count(c => !c.Acknowledged && IsInNet(c)),
            ShortTime: list.Count(c => c.Status == CheckInStatus.ShortTime),
            CheckedOut: list.Count(c => c.Status == CheckInStatus.CheckedOut),
            NotWorked: list.Count(c => c.Status is CheckInStatus.NotHeard or CheckInStatus.NoResponse));
    }

    /// <summary>A one-line summary of a tally, e.g. "12 checked in · 2 Priority · 1 EMERGENCY · 3 with traffic · 4 not yet called".</summary>
    public static string SummaryLine(NetSummary s)
    {
        var parts = new List<string> { $"{s.Total} checked in" };
        if (s.Emergency > 0) parts.Add($"{s.Emergency} EMERGENCY");
        if (s.Priority > 0) parts.Add($"{s.Priority} Priority");
        if (s.Welfare > 0) parts.Add($"{s.Welfare} Welfare");
        if (s.WithTraffic > 0) parts.Add($"{s.WithTraffic} with traffic");
        if (s.ShortTime > 0) parts.Add($"{s.ShortTime} short time");
        if (s.Unacknowledged > 0) parts.Add($"{s.Unacknowledged} not yet called");
        if (s.CheckedOut > 0) parts.Add($"{s.CheckedOut} checked out");
        if (s.NotWorked > 0) parts.Add($"{s.NotWorked} not heard / no response");
        return string.Join(" · ", parts);
    }

    /// <summary>
    /// Turns each check-in into an ICS 309 message row: the checking-in station in the
    /// <c>From</c> column, the net control station in <c>To</c>, and a plain-language
    /// <c>Subject</c> ("Check-in", then name/location, a PRIORITY/EMERGENCY flag, a
    /// "traffic" flag, and any comment). Rows are returned oldest-first.
    /// </summary>
    public static IReadOnlyList<Ics309Entry> ToIcs309Entries(IEnumerable<NetCheckIn> checkins, string? netControlCall)
    {
        string nco = NormalizeCall(netControlCall);
        if (nco.Length == 0) nco = "NET CONTROL";
        var rows = new List<Ics309Entry>();
        foreach (NetCheckIn c in checkins)
            rows.Add(new Ics309Entry(c.TimeUtc, NormalizeCall(c.Callsign), nco, CheckInSubject(c)));
        rows.Sort((a, b) => a.TimeUtc.CompareTo(b.TimeUtc));
        return rows;
    }

    /// <summary>The plain-language subject line for one check-in (shared by the report and the ICS 309 bridge).</summary>
    public static string CheckInSubject(NetCheckIn c)
    {
        var parts = new List<string> { "Check-in" };
        if (c.Priority != CheckInPriority.Routine) parts.Add(PriorityLabel(c.Priority).ToUpperInvariant());
        if (c.HasTraffic) parts.Add("traffic");
        if (c.Status != CheckInStatus.Normal) parts.Add(StatusLabel(c.Status).ToLowerInvariant());
        if (c.Role != NetRole.None) parts.Add(RoleLabel(c.Role));
        if (c.Mobile) parts.Add("mobile");
        if (c.Qrp) parts.Add("QRP");

        var who = new List<string>();
        if (!string.IsNullOrWhiteSpace(c.Name)) who.Add(c.Name!.Trim());
        if (!string.IsNullOrWhiteSpace(c.Location)) who.Add(c.Location!.Trim());
        string place = Join(c.County, c.State);
        if (place.Length > 0) who.Add(place);
        if (who.Count > 0) parts.Add(string.Join(", ", who));

        if (!string.IsNullOrWhiteSpace(c.Comment)) parts.Add(c.Comment!.Trim());
        return string.Join(" · ", parts);
    }

    /// <summary>
    /// A fixed-width, printable net report: the net header, the live tally, then a
    /// Time | Call | Priority | ✓ | Name/Location | Comment table in check-in order.
    /// </summary>
    public static string ToText(NetSessionInfo info, IEnumerable<NetCheckIn> checkins)
    {
        var list = checkins as IReadOnlyList<NetCheckIn> ?? checkins.ToList();
        var sb = new StringBuilder();
        void Line(string s = "") => sb.Append(s).Append("\r\n");

        Line("NET CONTROL LOG");
        Line();
        Line($"Net Name:          {info.NetName}");
        Line($"Net Control (NCO): {NormalizeCall(info.NetControlCall)}");
        Line($"Frequency:         {FormatFrequency(info.FrequencyHz)}");
        Line($"Started (UTC):     {info.StartedUtc:yyyy-MM-dd HHmm}");
        Line();
        Line(SummaryLine(Summarize(list)));
        Line();

        const int wTime = 6, wCall = 10, wPri = 9, wStat = 12, wRole = 13, wWho = 24;
        string h = $"{"Time".PadRight(wTime)}  {"Call".PadRight(wCall)}  {"Priority".PadRight(wPri)}  {"Cld",-3}  {"Traf",-4}  " +
                   $"{"Status".PadRight(wStat)}  {"Role".PadRight(wRole)}  {"Name / Location".PadRight(wWho)}  Comment";
        Line(h);
        Line(new string('-', Math.Max(h.Length, 72)));
        foreach (NetCheckIn c in list)
        {
            string time = c.TimeUtc.ToString("HHmm", CultureInfo.InvariantCulture);
            string who = Join(Join(c.Name, c.Location), Join(c.County, c.State));
            Line($"{time.PadRight(wTime)}  {Trunc(NormalizeCall(c.Callsign), wCall).PadRight(wCall)}  " +
                 $"{PriorityLabel(c.Priority).PadRight(wPri)}  {(c.Acknowledged ? " ✓ " : "   ")}  " +
                 $"{(c.HasTraffic ? "YES " : "    ")}  {Trunc(StatusLabel(c.Status), wStat).PadRight(wStat)}  " +
                 $"{Trunc(RoleLabel(c.Role), wRole).PadRight(wRole)}  {Trunc(who, wWho).PadRight(wWho)}  {(c.Comment ?? "").Trim()}");
        }
        Line();
        Line($"Total stations: {list.Count}");
        Line($"Prepared by: {NormalizeCall(info.NetControlCall)}");
        return sb.ToString();
    }

    /// <summary>
    /// A comma-separated net report: a small "Field,Value" header block, a blank line, then
    /// the column header row and one line per check-in. RFC-4180-style quoting throughout.
    /// </summary>
    public static string ToCsv(NetSessionInfo info, IEnumerable<NetCheckIn> checkins)
    {
        var sb = new StringBuilder();
        void Line(string s) => sb.Append(s).Append("\r\n");
        void Field(string name, string value) => Line($"{Csv(name)},{Csv(value)}");

        Line(Csv("NET CONTROL LOG"));
        Field("Net Name", info.NetName);
        Field("Net Control (NCO)", NormalizeCall(info.NetControlCall));
        Field("Frequency", FormatFrequency(info.FrequencyHz));
        Field("Started (UTC)", info.StartedUtc.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture));
        Line("");
        // New columns go after Comment, so a spreadsheet built on the older layout still lines up.
        Line(string.Join(",", new[] { "Time (UTC)", "Call", "Priority", "Called", "Traffic", "Name", "Location", "Comment",
            "State", "County", "Status", "Role", "Mobile", "QRP", "Logged" }.Select(Csv)));
        foreach (NetCheckIn c in checkins)
            Line(string.Join(",", new[]
            {
                c.TimeUtc.ToString("yyyy-MM-dd HHmm", CultureInfo.InvariantCulture),
                NormalizeCall(c.Callsign),
                PriorityLabel(c.Priority),
                c.Acknowledged ? "Y" : "",
                c.HasTraffic ? "Y" : "",
                (c.Name ?? "").Trim(),
                (c.Location ?? "").Trim(),
                (c.Comment ?? "").Trim(),
                (c.State ?? "").Trim(),
                (c.County ?? "").Trim(),
                StatusLabel(c.Status),
                RoleLabel(c.Role),
                c.Mobile ? "Y" : "",
                c.Qrp ? "Y" : "",
                c.Logged ? "Y" : "",
            }.Select(Csv)));

        return sb.ToString();
    }

    /// <summary>The plain-language label for a status ("In net", "Short time", "Checked out", …).</summary>
    public static string StatusLabel(CheckInStatus s) => s switch
    {
        CheckInStatus.ShortTime => "Short time",
        CheckInStatus.CheckedOut => "Checked out",
        CheckInStatus.NotHeard => "Not heard",
        CheckInStatus.NoResponse => "No response",
        _ => "In net",
    };

    /// <summary>The plain-language label for a role; "" for an ordinary check-in.</summary>
    public static string RoleLabel(NetRole r) => r switch
    {
        NetRole.NetControl => "Net control",
        NetRole.AlternateNco => "Alternate NCO",
        NetRole.Logger => "Logger",
        NetRole.Relay => "Relay",
        NetRole.Liaison => "Liaison",
        _ => "",
    };

    /// <summary>The label for a sort choice in the roster's "List by" picker.</summary>
    public static string SortLabel(NetSortOrder o) => o switch
    {
        NetSortOrder.CallingOrder => "Calling order",
        NetSortOrder.Callsign => "Callsign",
        _ => "Check-in order",
    };

    /// <summary>True while the station is still in the net (in net or short time).</summary>
    public static bool IsInNet(NetCheckIn c) => c.Status is CheckInStatus.Normal or CheckInStatus.ShortTime;

    /// <summary>
    /// True when a station that is already on the roster may check in again: they had checked
    /// out, or were marked not heard / no response. Their row is set back to "in net".
    /// </summary>
    public static bool CanCheckInAgain(NetCheckIn c) => !IsInNet(c);

    /// <summary>
    /// The roster in the order chosen on screen. <see cref="NetSortOrder.CallingOrder"/> is the
    /// order an NCO usually works a directed net: stations still waiting first — Emergency, then
    /// Priority, then Welfare, then traffic, then short time, then everyone else by check-in time —
    /// then stations already called, then stations no longer in the net. Ties keep check-in order.
    /// </summary>
    public static IReadOnlyList<NetCheckIn> Order(IEnumerable<NetCheckIn> checkins, NetSortOrder order)
    {
        var list = checkins.Select((c, i) => (c, i)).ToList();
        IEnumerable<(NetCheckIn c, int i)> sorted = order switch
        {
            NetSortOrder.Callsign => list.OrderBy(x => NormalizeCall(x.c.Callsign), StringComparer.Ordinal).ThenBy(x => x.i),
            NetSortOrder.CallingOrder => list
                .OrderBy(x => !IsInNet(x.c) ? 2 : x.c.Acknowledged ? 1 : 0)
                .ThenByDescending(x => (int)x.c.Priority)
                .ThenByDescending(x => x.c.HasTraffic)
                .ThenByDescending(x => x.c.Status == CheckInStatus.ShortTime)
                .ThenBy(x => x.i),
            _ => list.OrderBy(x => x.i),
        };
        return sorted.Select(x => x.c).ToList();
    }

    /// <summary>
    /// True when the check-in matches the roster's find box: the text appears (any case) in the
    /// call, name, location, state, county or comment. A blank filter matches everything.
    /// </summary>
    public static bool Matches(NetCheckIn c, string? filter)
    {
        string f = (filter ?? "").Trim();
        if (f.Length == 0) return true;
        foreach (string? field in new[] { c.Callsign, c.Name, c.Location, c.State, c.County, c.Comment })
            if (!string.IsNullOrEmpty(field) && field.Contains(f, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    /// <summary>
    /// What the program knows about each station, keyed by callsign: from every past net (the
    /// newest non-blank name, location, state and county win; <see cref="NetRegular.NetsAttended"/>
    /// counts the nets), then the NCO's member list on top (a non-blank member-list field wins,
    /// because the NCO typed it on purpose). A station marked not heard / no response is not
    /// counted as attending.
    /// </summary>
    public static IReadOnlyDictionary<string, NetRegular> BuildRegulars(
        IEnumerable<NetSessionRecord> pastNets, IEnumerable<NetRegular>? memberList = null,
        IEnumerable<NetStationEdit>? edits = null)
    {
        var map = new Dictionary<string, NetRegular>(StringComparer.Ordinal);
        foreach (NetSessionRecord net in pastNets.OrderBy(n => n.StartedUtc))
        {
            var seenThisNet = new HashSet<string>(StringComparer.Ordinal);
            foreach (NetCheckIn c in net.CheckIns ?? Array.Empty<NetCheckIn>())
            {
                string call = NormalizeCall(c.Callsign);
                if (call.Length == 0) continue;
                if (c.Status is CheckInStatus.NotHeard or CheckInStatus.NoResponse) continue;
                map.TryGetValue(call, out NetRegular? r);
                r ??= new NetRegular(call);
                bool first = seenThisNet.Add(call);
                map[call] = r with
                {
                    Name = Pick(c.Name, r.Name),
                    Location = Pick(c.Location, r.Location),
                    State = Pick(c.State, r.State),
                    County = Pick(c.County, r.County),
                    NetsAttended = r.NetsAttended + (first ? 1 : 0),
                    LastSeenUtc = c.TimeUtc,
                };
            }
        }
        foreach (NetRegular m in memberList ?? Array.Empty<NetRegular>())
        {
            string call = NormalizeCall(m.Callsign);
            if (call.Length == 0) continue;
            map.TryGetValue(call, out NetRegular? r);
            r ??= new NetRegular(call);
            map[call] = r with
            {
                Name = Pick(m.Name, r.Name),
                Location = Pick(m.Location, r.Location),
                State = Pick(m.State, r.State),
                County = Pick(m.County, r.County),
                OnMemberList = true,
            };
        }
        // The address book's corrections come last: they are the NCO's own word.
        foreach (NetStationEdit e in edits ?? Array.Empty<NetStationEdit>())
        {
            string call = NormalizeCall(e.Callsign);
            if (call.Length == 0) continue;
            map.TryGetValue(call, out NetRegular? r);
            r ??= new NetRegular(call);
            map[call] = r with
            {
                Name = (e.Name ?? "").Trim(),
                Location = (e.Location ?? "").Trim(),
                State = (e.State ?? "").Trim().ToUpperInvariant(),
                County = (e.County ?? "").Trim(),
                Notes = (e.Notes ?? "").Trim(),
                Edited = true,
            };
        }
        return map;
    }

    /// <summary>
    /// The line shown under the check-in form when a known call fills in: where the details came
    /// from, and the station's note from the address book if it has one.
    /// </summary>
    public static string FillInHint(NetRegular r)
    {
        string where = r.NetsAttended > 0
            ? $"Known station: checked in to {r.NetsAttended} past net{(r.NetsAttended == 1 ? "" : "s")}" +
              (r.LastSeenUtc is DateTime seen ? $", last on {seen:yyyy-MM-dd}" : "") + "."
            : r.OnMemberList ? "On your member list." : "In your station address book.";
        string from = r.Edited ? " Details from your address book" : " Details filled in";
        string note = string.IsNullOrWhiteSpace(r.Notes) ? "" : $" Note: {r.Notes.Trim()}";
        return $"{where}{from}; change any that are wrong.{note}";
    }

    /// <summary>
    /// The station address book: every station known from past nets, the member list and the
    /// NCO's own corrections, by callsign, narrowed by <paramref name="find"/> (call, name,
    /// location, county, state or notes, any case).
    /// </summary>
    public static IReadOnlyList<NetRegular> AddressBook(IReadOnlyDictionary<string, NetRegular> regulars, string? find = null)
    {
        string f = (find ?? "").Trim();
        return regulars.Values
            .Where(r => f.Length == 0 || new[] { r.Callsign, r.Name, r.Location, r.County, r.State, r.Notes }
                .Any(v => (v ?? "").Contains(f, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(r => r.Callsign, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// Puts <paramref name="edit"/> into the list of corrections, replacing any earlier one for
    /// the same call. Returns the new list; the input is not changed.
    /// </summary>
    public static IReadOnlyList<NetStationEdit> UpsertEdit(IEnumerable<NetStationEdit> edits, NetStationEdit edit)
    {
        string call = NormalizeCall(edit.Callsign);
        var list = edits.Where(e => NormalizeCall(e.Callsign) != call).ToList();
        list.Add(edit with { Callsign = call });
        return list.OrderBy(e => e.Callsign, StringComparer.Ordinal).ToList();
    }

    /// <summary>Removes the correction for <paramref name="callsign"/>, so its details come from past nets and the member list again.</summary>
    public static IReadOnlyList<NetStationEdit> RemoveEdit(IEnumerable<NetStationEdit> edits, string callsign)
    {
        string call = NormalizeCall(callsign);
        return edits.Where(e => NormalizeCall(e.Callsign) != call).ToList();
    }

    /// <summary>
    /// Reads a member list the NCO typed or exported from a spreadsheet: one station per line,
    /// <c>call, name, location, state, county</c> (only the call is needed; commas or tabs both
    /// work). Blank lines and lines starting with # are skipped, and so is a first line whose first
    /// field is "call" or "callsign" (a spreadsheet header). A line whose first field does not look
    /// like a callsign is skipped and named in the problems list, so nothing is dropped silently.
    /// A call listed twice keeps its first line.
    /// </summary>
    public static (IReadOnlyList<NetRegular> Members, IReadOnlyList<string> Problems) ParseMemberList(string? text)
    {
        var members = new List<NetRegular>();
        var problems = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        string[] lines = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        bool firstContent = true;
        for (int n = 0; n < lines.Length; n++)
        {
            string line = lines[n].Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;
            List<string> f = SplitListLine(line);
            string call = NormalizeCall(f.Count > 0 ? f[0] : "");
            bool header = firstContent && (call == "CALL" || call == "CALLSIGN");
            firstContent = false;
            if (header) continue;
            if (!LooksLikeCallsign(call))
            {
                problems.Add($"Line {n + 1}: \"{(f.Count > 0 ? f[0] : line)}\" is not a callsign, so the line was skipped.");
                continue;
            }
            if (!seen.Add(call))
            {
                problems.Add($"Line {n + 1}: {call} is listed twice; the first line was kept.");
                continue;
            }
            string At(int i) => i < f.Count ? f[i].Trim() : "";
            members.Add(new NetRegular(call, At(1), At(2), At(3).ToUpperInvariant(), At(4)));
        }
        return (members, problems);
    }

    /// <summary>
    /// True for something shaped like an amateur callsign: 3 to 12 characters of letters, digits
    /// and "/" (portable and mobile suffixes), with at least one letter and one digit.
    /// </summary>
    public static bool LooksLikeCallsign(string? call)
    {
        string c = NormalizeCall(call);
        if (c.Length < 3 || c.Length > 12) return false;
        if (!c.All(ch => (ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9') || ch == '/')) return false;
        return c.Any(char.IsLetter) && c.Any(char.IsDigit);
    }

    /// <summary>
    /// The net as an ADIF file, one record per station worked: every check-in except those marked
    /// not heard / no response. Frequency and mode are the check-in's own (what the radio was on
    /// when the station checked in), else the net's frequency; a mode that was never recorded is
    /// left blank rather than guessed. The signal report is 59 (599 for CW and RTTY), the same as
    /// the window's Log QSO button, and NOTES carries the net name and the check-in details.
    /// </summary>
    public static string ToAdif(NetSessionInfo info, IEnumerable<NetCheckIn> checkins)
    {
        var sb = new StringBuilder();
        sb.Append(AdifWriter.GenerateHeader());
        foreach (QsoRecord q in ToQsoRecords(info, checkins))
        {
            sb.AppendLine();
            sb.AppendLine(AdifWriter.FormatQso(q));
        }
        return sb.ToString();
    }

    /// <summary>The QSO records <see cref="ToAdif"/> writes (stations worked only).</summary>
    public static IReadOnlyList<QsoRecord> ToQsoRecords(NetSessionInfo info, IEnumerable<NetCheckIn> checkins)
    {
        var rows = new List<QsoRecord>();
        foreach (NetCheckIn c in checkins)
        {
            if (c.Status is CheckInStatus.NotHeard or CheckInStatus.NoResponse) continue;
            long hz = c.FrequencyHz > 0 ? c.FrequencyHz : info.FrequencyHz;
            string mode = (c.Mode ?? "").Trim().ToUpperInvariant();
            string rst = ReportFor(mode);
            rows.Add(new QsoRecord(
                Callsign: NormalizeCall(c.Callsign),
                FrequencyMHz: hz / 1_000_000.0,
                Band: Bands.FromHz(hz),
                Mode: mode,
                DateTimeUtc: c.TimeUtc,
                RstSent: rst,
                RstReceived: rst,
                Name: string.IsNullOrWhiteSpace(c.Name) ? null : c.Name.Trim(),
                Notes: QsoNotes(info.NetName, c),
                State: string.IsNullOrWhiteSpace(c.State) ? null : c.State.Trim().ToUpperInvariant()));
        }
        return rows;
    }

    /// <summary>The signal report for a mode: "599" for CW and RTTY, otherwise "59".</summary>
    public static string ReportFor(string? mode)
    {
        string m = (mode ?? "").Trim().ToUpperInvariant();
        return m.StartsWith("CW", StringComparison.Ordinal) || m.StartsWith("RTTY", StringComparison.Ordinal) ? "599" : "59";
    }

    /// <summary>The NOTES text for a logged check-in: the net name, then the check-in details.</summary>
    public static string QsoNotes(string? netName, NetCheckIn c)
    {
        string notes = CheckInSubject(c);
        return string.IsNullOrWhiteSpace(netName) ? notes : $"{netName.Trim()} · {notes}";
    }

    private static string Pick(string? newer, string older)
        => string.IsNullOrWhiteSpace(newer) ? older : newer.Trim();

    private static List<string> SplitListLine(string line)
    {
        // Tabs win when present (spreadsheet paste); otherwise commas, with "quoted, fields".
        if (line.Contains('\t')) return line.Split('\t').Select(x => x.Trim()).ToList();
        var fields = new List<string>();
        var cur = new StringBuilder();
        bool quoted = false;
        for (int i = 0; i < line.Length; i++)
        {
            char ch = line[i];
            if (quoted)
            {
                if (ch == '"' && i + 1 < line.Length && line[i + 1] == '"') { cur.Append('"'); i++; }
                else if (ch == '"') quoted = false;
                else cur.Append(ch);
            }
            else if (ch == '"') quoted = true;
            else if (ch == ',') { fields.Add(cur.ToString().Trim()); cur.Clear(); }
            else cur.Append(ch);
        }
        fields.Add(cur.ToString().Trim());
        return fields;
    }

    /// <summary>A frequency in MHz with three-group grouping, e.g. 14300000 → "14.300.000 MHz"; 0 → "(not set)".</summary>
    public static string FormatFrequency(long hz)
    {
        if (hz <= 0) return "(not set)";
        long mhz = hz / 1_000_000;
        long khz = (hz / 1_000) % 1_000;
        long rem = hz % 1_000;
        return $"{mhz}.{khz:000}.{rem:000} MHz";
    }

    private static string Join(string? a, string? b)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(a)) parts.Add(a!.Trim());
        if (!string.IsNullOrWhiteSpace(b)) parts.Add(b!.Trim());
        return string.Join(", ", parts);
    }

    private static string Trunc(string s, int max) => s.Length <= max ? s : s[..max];

    private static string Csv(string? value)
    {
        value ??= "";
        if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }
}
