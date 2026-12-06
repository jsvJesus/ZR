using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using LiteNetLib;
using Network.Protocol;

namespace Network.Security;

/// <summary>Directional AEAD records for an authenticated, isolated development session.</summary>
public sealed class SessionCipher : IDisposable
{
    public const int Overhead = 28;
    private const int HeaderSize = 12;
    private const int TagSize = 16;
    private const byte Marker = 0xA4;
    private const ulong MaxRecords = uint.MaxValue;
    private readonly AesGcm _send;
    private readonly AesGcm _receive;
    private readonly ulong[] _sent = new ulong[NetworkProtocol.ChannelCount];
    private readonly ulong[] _received = new ulong[NetworkProtocol.ChannelCount];
    private bool _disposed;

    public SessionCipher(byte[] secret, byte[] transcript, bool client)
    {
        byte[] outgoing = Derive(secret, transcript, client ? "client-to-server" : "server-to-client");
        byte[] incoming = Derive(secret, transcript, client ? "server-to-client" : "client-to-server");
        try
        {
            _send = new AesGcm(outgoing, TagSize);
            try { _receive = new AesGcm(incoming, TagSize); }
            catch { _send.Dispose(); throw; }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(outgoing);
            CryptographicOperations.ZeroMemory(incoming);
        }
    }

    private static byte[] Derive(
        byte[] secret,
        byte[] transcript,
        string direction)
    {
        return HKDF.DeriveKey(
            HashAlgorithmName.SHA256,
            secret,
            32,
            transcript,
            Encoding.UTF8.GetBytes(
                "v4/session/" + direction));
    }

    public byte[] Protect(byte[] plaintext, byte channel, DeliveryMethod delivery)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ValidateChannel(channel, delivery);
        if (plaintext.Length is < 2 or > NetworkProtocol.MaxPacketSize)
            throw new InvalidDataException("Invalid protected payload size.");
        if (_sent[channel] >= MaxRecords)
            throw new InvalidDataException("Session key record limit reached; reconnect required.");

        ulong sequence = ++_sent[channel];
        byte[] record = new byte[plaintext.Length + Overhead];
        record[0] = Marker;
        record[1] = NetworkProtocol.Version;
        record[2] = channel;
        record[3] = (byte)delivery;
        BinaryPrimitives.WriteUInt64BigEndian(record.AsSpan(4), sequence);
        Span<byte> nonce = stackalloc byte[12];
        nonce.Clear();
        nonce[3] = channel;
        BinaryPrimitives.WriteUInt64BigEndian(nonce[4..], sequence);
        _send.Encrypt(nonce, plaintext, record.AsSpan(HeaderSize, plaintext.Length),
            record.AsSpan(record.Length - TagSize), record.AsSpan(0, HeaderSize));
        return record;
    }

    /// <summary>Returns null for an old record without processing its payload.</summary>
    public byte[]? Unprotect(byte[] record, byte channel, DeliveryMethod delivery)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ValidateChannel(channel, delivery);
        if (record.Length < Overhead + 2 || record.Length > NetworkProtocol.MaxPacketSize + Overhead ||
            record[0] != Marker || record[1] != NetworkProtocol.Version || record[2] != channel || record[3] != (byte)delivery)
            throw new InvalidDataException("Invalid protected record.");
        ulong sequence = BinaryPrimitives.ReadUInt64BigEndian(record.AsSpan(4));
        if (sequence == 0 || sequence > MaxRecords)
            throw new InvalidDataException("Invalid protected record sequence.");
        if (sequence <= _received[channel]) return null;

        Span<byte> nonce = stackalloc byte[12];
        nonce.Clear();
        nonce[3] = channel;
        BinaryPrimitives.WriteUInt64BigEndian(nonce[4..], sequence);
        byte[] plaintext = new byte[record.Length - Overhead];
        _receive.Decrypt(nonce, record.AsSpan(HeaderSize, plaintext.Length),
            record.AsSpan(record.Length - TagSize), plaintext, record.AsSpan(0, HeaderSize));
        // Never advance the replay counter before authentication succeeds.
        _received[channel] = sequence;
        return plaintext;
    }

    private static void ValidateChannel(byte channel, DeliveryMethod delivery)
    {
        if (!((channel == NetworkProtocol.ReliableChannel && delivery == DeliveryMethod.ReliableOrdered) ||
              (channel == NetworkProtocol.SnapshotChannel && delivery == DeliveryMethod.Sequenced)))
            throw new InvalidDataException("Invalid protected record channel.");
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _send.Dispose();
        _receive.Dispose();
        Array.Clear(_sent);
        Array.Clear(_received);
    }
}
