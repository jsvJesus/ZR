using System.Diagnostics;
using System.Security.Cryptography;
using Network.Protocol;
using Network.Messages;
using Network.Security;
using Server.Accounts;
using Server.Characters;
using Server.Persistence.Repositories;

namespace Server.Sessions;

internal sealed record CharacterLoadResult(
    CharacterProfileResult Response,
    CharacterPersistenceSnapshot? Snapshot);

internal sealed class NetworkSession : IDisposable
{
    private readonly PacketRateLimiter _packets = new(
        NetworkProtocol.MaxPacketsPerSecond,
        NetworkProtocol.MaxPacketsPerSecond);

    public PacketRateLimiter ChatRate { get; } = new(2, 4);

    public byte[]? AuthenticationTranscript { get; set; }

    public byte[]? HandshakeKey { get; set; }

    public byte[]? TicketHash { get; set; }

    public string? TicketId { get; set; }

    public SessionCipher? Cipher { get; set; }

    public GameIdentity? Identity { get; set; }

    public AccountEntitlements? Entitlements { get; set; }

    public Task<GameAuthenticationResult?>? AuthenticationTask
    {
        get;
        set;
    }

    public Task<AccountEntitlements?>? ValidationTask { get; set; }

    public Task<CharacterLoadResult>? CharacterTask { get; set; }

    public int CharacterTaskRequestId { get; set; }

    public bool CharacterAppearanceUpdatePending { get; set; }

    public CharacterSaveBuffer? SaveBuffer { get; set; }

    public int LastCharacterRequestId { get; set; }

    public PacketRateLimiter CharacterRate { get; } = new(1, 3);

    public long LastVerifiedTimestamp { get; set; }

    public long ValidationStartedTimestamp { get; set; }

    public string? LeaseOwnerId => Identity?.TicketId;

    public bool IsolatedDevelopment { get; }

    public long? AccountId => Identity?.AccountId;

    public string DisplayName =>
        (IsolatedDevelopment ? "Dev-" : "Player-") +
        Id.ToString("N")[..8];

    public Guid Id { get; } = Guid.NewGuid();

    public int PeerId { get; }

    public long ConnectedTimestamp { get; }

    public long LastActivityTimestamp { get; private set; }

    public bool HandshakeCompleted { get; private set; }

    public uint LastHeartbeatSequence { get; private set; }

    public NetworkSession(
        int peerId,
        bool isolatedDevelopment)
    {
        PeerId = peerId;

        IsolatedDevelopment = isolatedDevelopment;

        ConnectedTimestamp =
            Stopwatch.GetTimestamp();

        LastActivityTimestamp =
            ConnectedTimestamp;
    }

    public void CompleteHandshake()
    {
        if (HandshakeCompleted ||
            Cipher is null ||
            AuthenticationTranscript is null ||
            (!IsolatedDevelopment && Identity is null))
        {
            throw new InvalidOperationException(
                "Cannot complete network handshake.");
        }

        HandshakeCompleted = true;

        AuthenticationTranscript = null;

        ClearHandshakeSecrets();

        LastVerifiedTimestamp =
            Stopwatch.GetTimestamp();

        Touch();
    }

    public bool TryAcceptPacket()
    {
        return _packets.TryAccept();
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

    public void ClearHandshakeSecrets()
    {
        if (HandshakeKey is not null)
        {
            CryptographicOperations.ZeroMemory(
                HandshakeKey);

            HandshakeKey = null;
        }

        if (TicketHash is not null)
        {
            CryptographicOperations.ZeroMemory(
                TicketHash);

            TicketHash = null;
        }
    }

    public void Dispose()
    {
        Cipher?.Dispose();

        Cipher = null;

        ClearHandshakeSecrets();

        AuthenticationTranscript = null;
        AuthenticationTask = null;
        ValidationTask = null;
        CharacterTask = null;
        CharacterAppearanceUpdatePending = false;
        SaveBuffer = null;
        Identity = null;
        Entitlements = null;

        HandshakeCompleted = false;
    }
}
