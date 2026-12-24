using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IcomRigControl.Services;

namespace IcomRigControl.UI.ViewModels;

/// <summary>
/// One roster row as the Net Control window shows it: the saved check-in (<see cref="Record"/>)
/// plus what only the screen needs (is this the station talking now). Rows are rebuilt from the
/// roster whenever it changes, the sort order changes or the find box changes, so a row never
/// holds state of its own; its status and role menus hand the change back to the window's
/// view-model, which replaces the check-in and saves the net.
/// </summary>
public partial class NetCheckInRow : ObservableObject
{
    private readonly NetControlViewModel _owner;

    public NetCheckInRow(NetControlViewModel owner, NetCheckIn record, bool isTalking)
    {
        _owner = owner;
        Record = record;
        IsTalking = isTalking;
    }

    public NetCheckIn Record { get; }

    /// <summary>True for the station the NCO marked as talking now (the row is outlined).</summary>
    public bool IsTalking { get; }

    /// <summary>True once the station is no longer in the net (checked out, not heard, no response).</summary>
    public bool IsGone => !NetLog.IsInNet(Record);

    /// <summary>Rows no longer in the net are dimmed so the stations still waiting stand out.</summary>
    public double RowOpacity => IsGone ? 0.55 : 1.0;

    public bool HasStatus => Record.Status != CheckInStatus.Normal;
    public string StatusText => NetLog.StatusLabel(Record.Status);
    public bool HasRole => Record.Role != NetRole.None;
    public string RoleText => NetLog.RoleLabel(Record.Role);

    /// <summary>Small marks after the call: MOBILE, QRP, and LOGGED once it is in the QSO log.</summary>
    public string Marks
    {
        get
        {
            var parts = new List<string>();
            if (Record.Mobile) parts.Add("MOBILE");
            if (Record.Qrp) parts.Add("QRP");
            if (Record.Logged) parts.Add("LOGGED");
            return string.Join("  ", parts);
        }
    }

    public string TalkingButtonText => IsTalking ? "◉ Talking" : "Talking";

    [RelayCommand]
    private void SetStatus(CheckInStatus status) => _owner.SetStatus(Record, status);

    [RelayCommand]
    private void SetRole(NetRole role) => _owner.SetRole(Record, role);
}
