using System.Diagnostics;
using Network.Protocol;

namespace Server.Sessions;

internal sealed class NetworkSession
{
    private long _packetWindowTimestamp;

    private int _packetsInWindow;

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

        _packetWindowTimestamp =
            ConnectedTimestamp;
    }

    public void CompleteHandshake()
    {
        if (HandshakeCompleted)
        {
            throw new InvalidOperationException(
                "Handshake has already completed.");
        }

        HandshakeCompleted = true;

        Touch();
    }

    public bool TryAcceptPacket()
    {
        double elapsed = Stopwatch.GetElapsedTime(
            _packetWindowTimestamp).TotalMilliseconds;

        if (elapsed >= 1000)
        {
            _packetWindowTimestamp =
                Stopwatch.GetTimestamp();

            _packetsInWindow = 0;
        }

        if (_packetsInWindow >=
            NetworkProtocol.MaxPacketsPerSecond)
        {
            return false;
        }

        _packetsInWindow++;

        return true;
    }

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
}
