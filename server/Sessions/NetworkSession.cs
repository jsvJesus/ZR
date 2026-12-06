using System.Diagnostics;
using Network.Protocol;
using Network.Security;

namespace Server.Sessions;

internal sealed class NetworkSession : IDisposable
{
    private readonly PacketRateLimiter _packets = new(NetworkProtocol.MaxPacketsPerSecond, NetworkProtocol.MaxPacketsPerSecond);

    public PacketRateLimiter ChatRate { get; } = new(2, 4);

    public byte[]? AuthenticationTranscript { get; set; }

    public SessionCipher? Cipher { get; set; }

    public string DisplayName => "Dev-" + Id.ToString("N")[..8];

    public Guid Id { get; } = Guid.NewGuid();

    public int PeerId { get; }

    public long ConnectedTimestamp { get; }

    public long LastActivityTimestamp { get; private set; }

    public bool HandshakeCompleted { get; private set; }

    public uint LastHeartbeatSequence { get; private set; }

    public NetworkSession(int peerId)
    {
        PeerId = peerId;

        ConnectedTimestamp =
            Stopwatch.GetTimestamp();

        LastActivityTimestamp =
            ConnectedTimestamp;

    }

    public void CompleteHandshake()
    {
        if (HandshakeCompleted || Cipher == null || AuthenticationTranscript == null)
        {
            throw new InvalidOperationException(
                "Handshake has already completed.");
        }

        HandshakeCompleted = true;

        AuthenticationTranscript = null;

        Touch();
    }

    public bool TryAcceptPacket() => _packets.TryAccept();

    public bool TryAcceptHeartbeat(uint sequence)
    {
        if (!HandshakeCompleted ||
            sequence == 0 ||
            sequence <= LastHeartbeatSequence)
        {
            return false;
        }

        LastHeartbeatSequence = sequence;

        Touch();

        return true;
    }

    public void Touch()
    {
        LastActivityTimestamp =
            Stopwatch.GetTimestamp();
    }

    public double GetConnectionAgeMilliseconds()
    {
        return Stopwatch.GetElapsedTime(
            ConnectedTimestamp).TotalMilliseconds;
    }

    public double GetIdleMilliseconds()
    {
        return Stopwatch.GetElapsedTime(
            LastActivityTimestamp).TotalMilliseconds;
    }

    public void Dispose()
    {
        Cipher?.Dispose();
        Cipher = null;
        AuthenticationTranscript = null;
        HandshakeCompleted = false;
    }
}
