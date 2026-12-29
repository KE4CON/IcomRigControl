using System.Buffers.Binary;
using System.Text;

namespace IcomRigControl.Services;

/// <summary>
/// The message format of Ham Radio Deluxe's "IP Server" (TCP 7809), which HRD's own programs and
/// others use to reach the radio through HRD Rig Control. Two forms are in use, and a client picks one:
///
///   • plain text, one request per line. Source: HRD Software's own forum post "HRD Radio Control
///     API" (forums.hamradiodeluxe.com/node/34951): requests and replies end with a newline.
///   • a binary envelope around UTF-16 text, used by HRD 5 and later. Source (community, ONE
///     source): the open-source JS8Call / WSJT-X client, HRDTransceiver.cpp. Little-endian: size of
///     the whole message (4 bytes), 0x1234ABCD, 0xABCD1234, checksum (always sent as 0, never
///     checked by that client), then the text in UTF-16 with a closing zero.
///
/// Nothing here comes from looking inside HRD's own programs; its license forbids that.
/// </summary>
public static class HrdProtocol
{
    public const int DefaultPort = 7809;

    internal const uint Magic1 = 0x1234ABCD;
    internal const uint Magic2 = 0xABCD1234;
    internal const int HeaderSize = 16;
    /// Longer than any real request; a larger size means the stream is not this protocol.
    internal const int MaxMessageSize = 65_536;

    public enum Framing { Text, Binary }

    /// <summary>One request taken from the stream, with the form it came in (the reply uses the same).</summary>
    public readonly record struct Request(string Text, Framing Framing);

    /// <summary>
    /// Takes one whole request off the front of <paramref name="buffer"/>. Returns null when more
    /// bytes are needed. Throws <see cref="InvalidDataException"/> when the bytes cannot be a request.
    /// </summary>
    public static Request? TakeRequest(List<byte> buffer)
    {
        while (buffer.Count > 0 && buffer[0] is (byte)'\r' or (byte)'\n')
        {
            // A size may start with these bytes too: only skip them when this is plainly text.
            if (LooksBinary(buffer) != false) break;
            buffer.RemoveAt(0);
        }
        if (buffer.Count == 0) return null;

        switch (LooksBinary(buffer))
        {
            case null:
                return null; // cannot tell yet
            case true:
            {
                byte[] head = buffer.GetRange(0, HeaderSize).ToArray();
                uint size = BinaryPrimitives.ReadUInt32LittleEndian(head);
                if (size < HeaderSize || size > MaxMessageSize)
                    throw new InvalidDataException($"Message size {size} is not possible.");
                if (buffer.Count < size) return null;
                byte[] payload = buffer.GetRange(HeaderSize, (int)size - HeaderSize).ToArray();
                buffer.RemoveRange(0, (int)size);
                string text = Encoding.Unicode.GetString(payload);
                int end = text.IndexOf('\0');
                return new Request((end >= 0 ? text[..end] : text).Trim(), Framing.Binary);
            }
            default:
            {
                int eol = buffer.FindIndex(b => b is (byte)'\r' or (byte)'\n');
                if (eol < 0)
                {
                    if (buffer.Count > MaxMessageSize) throw new InvalidDataException("Line too long.");
                    return null;
                }
                string text = Encoding.UTF8.GetString(buffer.GetRange(0, eol).ToArray());
                buffer.RemoveRange(0, eol + 1);
                return new Request(text.Trim(), Framing.Text);
            }
        }
    }

    /// True = binary envelope, false = plain text, null = too few bytes to say. Text never holds a
    /// zero byte; a real envelope always has one in its size, because sizes stay under 65,536.
    private static bool? LooksBinary(List<byte> b)
    {
        int look = Math.Min(4, b.Count);
        for (int i = 0; i < look; i++)
        {
            if (b[i] != 0) continue;
            if (b.Count < HeaderSize) return null;
            byte[] head = b.GetRange(0, HeaderSize).ToArray();
            if (BinaryPrimitives.ReadUInt32LittleEndian(head.AsSpan(4)) != Magic1 ||
                BinaryPrimitives.ReadUInt32LittleEndian(head.AsSpan(8)) != Magic2)
                throw new InvalidDataException("Not a Ham Radio Deluxe message.");
            return true;
        }
        return look < 4 && !b.Contains((byte)'\n') && !b.Contains((byte)'\r') ? null : false;
    }

    /// <summary>Wraps a request or a reply for sending.</summary>
    public static byte[] Encode(string text, Framing framing)
    {
        if (framing == Framing.Text) return Encoding.UTF8.GetBytes(text + "\n");
        byte[] payload = Encoding.Unicode.GetBytes(text + "\0");
        var message = new byte[HeaderSize + payload.Length];
        BinaryPrimitives.WriteUInt32LittleEndian(message, (uint)message.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(message.AsSpan(4), Magic1);
        BinaryPrimitives.WriteUInt32LittleEndian(message.AsSpan(8), Magic2);
        payload.CopyTo(message, HeaderSize); // bytes 12-15, the checksum, stay 0
        return message;
    }
}
