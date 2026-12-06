using System;
using System.Buffers.Binary;
using System.Text;

namespace IcomRigControl.Services;

/// <summary>
/// Parser for the WSJT-X UDP "NetworkMessage" protocol — the native binary feed
/// WSJT-X broadcasts over UDP (default 127.0.0.1:2237). This is NOT the N1MM-style
/// "contactinfo" XML that <see cref="ContactPacketParser"/> handles (that is the
/// logged-QSO ADIF broadcast); this is the live stream carrying every decode,
/// so it is what an FT8 *traffic* monitor reads.
///
/// GROUNDED byte-for-byte against WSJT-X's own Network/NetworkMessage.hpp
/// (schema 3 / Qt_5_4), NOT assumed:
///   - Everything is BIG ENDIAN.
///   - Header: quint32 magic = 0xADBCCBDA, quint32 schema, then each message is
///     quint32 type + utf8 id, then message-specific fields appended in order.
///   - "utf8" on the wire = quint32 byte-count then that many UTF-8 bytes;
///     byte-count 0xFFFFFFFF means a null string (we surface it as "").
///   - QTime = quint32 milliseconds since midnight (0xFFFFFFFF = invalid).
///   - bool = one byte (Qt QDataStream), 0/1.
///   - "Delta time (S)" is a float serialized as a 64-bit double.
///   - New fields are appended to the end of a message across schema versions,
///     and any extra trailing bytes must be ignored — so we read guardedly and
///     keep whatever leading fields are present (older WSJT-X sends fewer).
/// </summary>
public static class WsjtxProtocol
{
    public const uint Magic = 0xADBCCBDA;

    public enum MessageType : uint
    {
        Heartbeat = 0,
        Status = 1,
        Decode = 2,
        Clear = 3,
        Reply = 4,
        QsoLogged = 5,
        Close = 6,
        WsprDecode = 10,
    }

    /// Parses one UDP datagram. Returns null if it is not a WSJT-X message, is a
    /// type we don't model, or is too short to read its leading fields.
    public static WsjtxMessage? Parse(byte[] datagram) =>
        datagram is null ? null : Parse(new ReadOnlySpan<byte>(datagram));

    public static WsjtxMessage? Parse(ReadOnlySpan<byte> data)
    {
        var r = new QReader(data);
        try
        {
            if (r.ReadUInt32() != Magic)
                return null;
            r.ReadUInt32(); // schema — tolerated, not required to be a specific value
            var type = (MessageType)r.ReadUInt32();
            string id = r.ReadUtf8();

            switch (type)
            {
                case MessageType.Heartbeat:
                    return new WsjtxHeartbeat(
                        id,
                        MaxSchema: r.TryReadUInt32(out var ms) ? ms : 2u,
                        Version: r.TryReadUtf8(out var ver) ? ver : "",
                        Revision: r.TryReadUtf8(out var rev) ? rev : "");

                case MessageType.Status:
                    return ParseStatus(id, ref r);

                case MessageType.Decode:
                    return ParseDecode(id, ref r);

                case MessageType.Close:
                    return new WsjtxClose(id);

                default:
                    return null; // Clear/Reply/QsoLogged/WsprDecode/unknown — ignored by the monitor
            }
        }
        catch (QReader.EndOfBufferException)
        {
            return null; // truncated before we could read the required leading fields
        }
    }

    private static WsjtxDecode ParseDecode(string id, ref QReader r)
    {
        // All Decode fields exist from schema 2, so they are always present.
        bool isNew = r.ReadBool();
        TimeSpan time = r.ReadQTime();
        int snr = r.ReadInt32();
        double dt = r.ReadDouble();
        uint df = r.ReadUInt32();
        string mode = r.ReadUtf8();
        string message = r.ReadUtf8();
        // low-confidence + off-air were appended later; tolerate their absence.
        bool lowConf = r.TryReadBool(out var lc) && lc;
        bool offAir = r.TryReadBool(out var oa) && oa;
        return new WsjtxDecode(id, isNew, time, snr, dt, df, mode, message, lowConf, offAir);
    }

    private static WsjtxStatus ParseStatus(string id, ref QReader r)
    {
        // Leading fields (schema 2); later ones are appended and read guardedly.
        ulong dial = r.ReadUInt64();
        string mode = r.ReadUtf8();
        string dxCall = r.ReadUtf8();
        string report = r.ReadUtf8();
        string txMode = r.ReadUtf8();
        bool txEnabled = r.ReadBool();
        bool transmitting = r.ReadBool();
        bool decoding = r.ReadBool();
        uint rxDf = r.ReadUInt32();
        uint txDf = r.ReadUInt32();
        string deCall = r.ReadUtf8();
        string deGrid = r.ReadUtf8();
        string dxGrid = r.ReadUtf8();
        bool txWatchdog = r.TryReadBool(out var tw) && tw;
        string subMode = r.TryReadUtf8(out var sm) ? sm : "";
        bool fastMode = r.TryReadBool(out var fm) && fm;
        byte specialOp = r.TryReadByte(out var so) ? so : (byte)0;
        uint freqTol = r.TryReadUInt32(out var ft) ? ft : uint.MaxValue;
        uint trPeriod = r.TryReadUInt32(out var tr) ? tr : uint.MaxValue;
        string confName = r.TryReadUtf8(out var cn) ? cn : "";
        string txMessage = r.TryReadUtf8(out var tm) ? tm : "";
        return new WsjtxStatus(id, dial, mode, dxCall, report, txMode, txEnabled,
            transmitting, decoding, rxDf, txDf, deCall, deGrid, dxGrid, txWatchdog,
            subMode, fastMode, specialOp, freqTol, trPeriod, confName, txMessage);
    }

    /// Big-endian, QDataStream-style reader over a datagram. Throws
    /// <see cref="EndOfBufferException"/> on underrun; the Try* variants swallow
    /// it so appended (newer-schema) trailing fields are optional.
    private ref struct QReader
    {
        private readonly ReadOnlySpan<byte> _data;
        private int _pos;

        public QReader(ReadOnlySpan<byte> data)
        {
            _data = data;
            _pos = 0;
        }

        public sealed class EndOfBufferException : Exception { }

        private ReadOnlySpan<byte> Take(int n)
        {
            if (_pos + n > _data.Length) throw new EndOfBufferException();
            var slice = _data.Slice(_pos, n);
            _pos += n;
            return slice;
        }

        public uint ReadUInt32() => BinaryPrimitives.ReadUInt32BigEndian(Take(4));
        public ulong ReadUInt64() => BinaryPrimitives.ReadUInt64BigEndian(Take(8));
        public int ReadInt32() => BinaryPrimitives.ReadInt32BigEndian(Take(4));
        public double ReadDouble() => BinaryPrimitives.ReadDoubleBigEndian(Take(8));
        public byte ReadByte() => Take(1)[0];
        public bool ReadBool() => ReadByte() != 0;

        public TimeSpan ReadQTime()
        {
            uint ms = ReadUInt32();
            return ms == 0xFFFFFFFF ? TimeSpan.Zero : TimeSpan.FromMilliseconds(ms);
        }

        public string ReadUtf8()
        {
            uint len = ReadUInt32();
            if (len == 0xFFFFFFFF) return ""; // null QByteArray
            if (len == 0) return "";
            return Encoding.UTF8.GetString(Take((int)len));
        }

        public bool TryReadUInt32(out uint value)
        {
            try { value = ReadUInt32(); return true; }
            catch (EndOfBufferException) { value = 0; return false; }
        }

        public bool TryReadByte(out byte value)
        {
            try { value = ReadByte(); return true; }
            catch (EndOfBufferException) { value = 0; return false; }
        }

        public bool TryReadBool(out bool value)
        {
            try { value = ReadBool(); return true; }
            catch (EndOfBufferException) { value = false; return false; }
        }

        public bool TryReadUtf8(out string value)
        {
            int save = _pos;
            try { value = ReadUtf8(); return true; }
            catch (EndOfBufferException) { _pos = save; value = ""; return false; }
        }
    }
}

/// Base for the WSJT-X messages the traffic monitor models. Every message carries
/// the sending instance's <paramref name="Id"/> (its "unique key").
public abstract record WsjtxMessage(string Id);

public sealed record WsjtxHeartbeat(string Id, uint MaxSchema, string Version, string Revision)
    : WsjtxMessage(Id);

public sealed record WsjtxClose(string Id) : WsjtxMessage(Id);

/// A single decoded signal (WSJT-X "Decode", type 2) — one row of Band Activity.
/// <paramref name="DeltaFrequencyHz"/> is the audio offset; add it to the Status
/// dial frequency to get the signal's real RF frequency.
public sealed record WsjtxDecode(
    string Id,
    bool New,
    TimeSpan Time,
    int Snr,
    double DeltaTime,
    uint DeltaFrequencyHz,
    string Mode,
    string Message,
    bool LowConfidence,
    bool OffAir) : WsjtxMessage(Id);

/// WSJT-X "Status" (type 1): the operating context — chiefly the dial frequency
/// and mode the decodes are relative to.
public sealed record WsjtxStatus(
    string Id,
    ulong DialFrequencyHz,
    string Mode,
    string DxCall,
    string Report,
    string TxMode,
    bool TxEnabled,
    bool Transmitting,
    bool Decoding,
    uint RxDf,
    uint TxDf,
    string DeCall,
    string DeGrid,
    string DxGrid,
    bool TxWatchdog,
    string SubMode,
    bool FastMode,
    byte SpecialOperationMode,
    uint FrequencyTolerance,
    uint TrPeriod,
    string ConfigurationName,
    string TxMessage) : WsjtxMessage(Id);
