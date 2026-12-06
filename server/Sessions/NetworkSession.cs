using System.Diagnostics;

namespace Server.Sessions;

internal sealed class NetworkSession
{
    public Guid Id { get; } = Guid.NewGuid();

    public int PeerId { get; }

    public long ConnectedTimestamp { get; }

    public long LastActivityTimestamp { get; private set; }

    public bool HandshakeCompleted { get; private set; }

    public NetworkSession(int peerId)
    {
        PeerId = peerId;

        ConnectedTimestamp = Stopwatch.GetTimestamp();

        LastActivityTimestamp = ConnectedTimestamp;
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
