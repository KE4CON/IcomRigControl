using System.Net;
using System.Net.Sockets;
using System.Text;

namespace IcomRigControl.Services;

/// <summary>
/// Broadcasts a contactinfo XML packet to a configurable list of IP:port targets
/// every time a QSO is logged live in this program, so any logger listening for
/// N1MM-style contactinfo (Log4OM, N1MM+, DXKeeper, HRD, …) records the contact
/// automatically. This is the "contacts out" send half of the shared N1MM/WSJT-X
/// protocol family (the companion to RadioInfoUdpBroadcaster, which sends rig
/// STATE; this sends logged CONTACTS).
///
/// It subscribes to <see cref="QsoLogger.QsoLogged"/>, which fires only for
/// contacts logged live here — never for contacts mirrored in from another
/// program — so it cannot echo a received QSO back out. The XML is built by the
/// grounded <see cref="ContactPacketBuilder"/> (N1MM 10-Hz frequency unit, etc.).
/// Nothing in the send path may throw back into the logger's event dispatch
/// (CLAUDE.md rule): every error is caught and recorded.
/// </summary>
public class ContactUdpBroadcaster
{
    private readonly QsoLogger _qsoLogger;
    private readonly string _myCall;
    private readonly string? _gridSquare;
    private readonly string _stationName;
    private readonly List<(string Ip, int Port)> _destinations = new();
    private readonly object _destinationsLock = new();
    private UdpClient? _udpClient;

    public bool IsRunning { get; private set; }
    public string? LastError { get; private set; }

    /// A point-in-time snapshot of the destinations, copied under the lock so it
    /// can never be enumerated while another thread mutates the underlying list.
    public IReadOnlyList<(string Ip, int Port)> Destinations
    {
        get { lock (_destinationsLock) return _destinations.ToList(); }
    }

    public ContactUdpBroadcaster(QsoLogger qsoLogger, string myCall, string? gridSquare, string? stationName)
    {
        _qsoLogger = qsoLogger;
        _myCall = myCall ?? "";
        _gridSquare = gridSquare;
        _stationName = string.IsNullOrWhiteSpace(stationName) ? Environment.MachineName : stationName;
    }

    public void AddDestination(string ip, int port)
    {
        lock (_destinationsLock)
        {
            if (!_destinations.Contains((ip, port)))
            {
                _destinations.Add((ip, port));
            }
        }
    }

    public void RemoveDestination(string ip, int port)
    {
        lock (_destinationsLock)
        {
            _destinations.Remove((ip, port));
        }
    }

    public void Start()
    {
        if (IsRunning) return;

        _udpClient = new UdpClient();
        _qsoLogger.QsoLogged += OnQsoLogged;
        IsRunning = true;
    }

    public void Stop()
    {
        if (!IsRunning) return;

        _qsoLogger.QsoLogged -= OnQsoLogged;
        _udpClient?.Dispose();
        _udpClient = null;
        IsRunning = false;
    }

    private async void OnQsoLogged(object? sender, QsoRecord qso)
    {
        // Fired synchronously from LogQso. The ENTIRE body is wrapped so nothing —
        // building the XML, enumerating destinations, the socket send — can throw
        // back into the logger (CLAUDE.md rule). Errors are recorded only.
        try
        {
            var client = _udpClient;
            if (client == null) return;

            (string Ip, int Port)[] targets;
            lock (_destinationsLock)
            {
                if (_destinations.Count == 0) return;
                targets = _destinations.ToArray();
            }

            string xml = ContactPacketBuilder.Build(qso, _myCall, _gridSquare, _stationName);
            byte[] bytes = Encoding.UTF8.GetBytes(xml);

            foreach (var (ip, port) in targets)
            {
                try
                {
                    await client.SendAsync(bytes, bytes.Length, new IPEndPoint(IPAddress.Parse(ip), port));
                }
                catch (Exception ex)
                {
                    // A bad destination or network hiccup must not stop the others
                    // or future broadcasts — record and continue.
                    LastError = ex.Message;
                }
            }
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
        }
    }
}
