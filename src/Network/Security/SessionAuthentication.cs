using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Network.Messages;
using Network.Protocol;

namespace Network.Security;

public static class SessionAuthentication
{
    public const int NonceSize = 32;

    public static byte[] CreateNonce()
    {
        return RandomNumberGenerator.GetBytes(
            NonceSize);
    }

    public static byte[] Transcript(
        byte[] clientHelloPacket,
        ServerHello server)
    {
        if (server.Nonce?.Length != NonceSize)
        {
            throw new InvalidDataException(
                "Invalid authentication nonce.");
        }

        ServerHello unsigned = new()
        {
            ProtocolVersion = server.ProtocolVersion,
            SessionId = server.SessionId,
            TickRate = server.TickRate,
            CatalogVersion = server.CatalogVersion,
            PublicManifestSha256 =
                server.PublicManifestSha256,
            Nonce = server.Nonce,
            IsolatedDevelopment =
                server.IsolatedDevelopment,
            EphemeralPublicKey =
                server.EphemeralPublicKey
        };

        byte[] first = clientHelloPacket;
        byte[] second = PacketCodec.Encode(unsigned);

        byte[] transcript =
            new byte[8 + first.Length + second.Length];

        BinaryPrimitives.WriteInt32BigEndian(
            transcript,
            first.Length);

        first.CopyTo(transcript, 4);

        BinaryPrimitives.WriteInt32BigEndian(
            transcript.AsSpan(4 + first.Length),
            second.Length);

        second.CopyTo(
            transcript,
            8 + first.Length);

        return SHA256.HashData(transcript);
    }

    public static byte[] Proof(
        byte[] key,
        byte[] transcript,
        bool server)
    {
        byte[] label = Encoding.UTF8.GetBytes(
            server
                ? "v4/server-proof/"
                : "v4/client-proof/");

        byte[] data =
            new byte[label.Length + transcript.Length];

        label.CopyTo(data, 0);

        transcript.CopyTo(
            data,
            label.Length);

        return HMACSHA256.HashData(
            key,
            data);
    }

    public static bool VerifyProof(
        byte[] key,
        byte[] transcript,
        byte[]? proof,
        bool server)
    {
        if (proof?.Length != 32)
        {
            return false;
        }

        byte[] expected = Proof(
            key,
            transcript,
            server);

        try
        {
            return CryptographicOperations.FixedTimeEquals(
                expected,
                proof);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(expected);
        }
    }
}
