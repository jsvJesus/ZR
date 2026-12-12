using System.Net;
using System.Text;
using System.Security.Cryptography;
using LiteNetLib;
using MessagePack;
using Network.Data;
using Network.Messages;
using Network.Protocol;
using Network.Security;
using Serilog;
using Server.Configuration;
using Server.Sessions;
using Server.Persistence.Repositories;

namespace Server.Networking;

internal sealed partial class ServerTransport : IDisposable, IAsyncDisposable
{
    private readonly NetworkSettings _settings;

    private readonly int _tickRate;

    private readonly string _catalogVersion;

    private readonly string _publicManifestSha256;

    private readonly EventBasedNetListener _listener;

    private readonly NetManager _manager;

    private byte[]? _developmentKey;
    private readonly PacketRateLimiter _connectionRate = new(16, 32);
    private readonly PacketRateLimiter _broadcastRate = new(8, 8);
    private readonly PacketRateLimiter _statusRate = new(2, 2);
    private bool _statusDirty;

    private readonly Dictionary<NetPeer, NetworkSession>
        _sessions = new(ReferenceEqualityComparer.Instance);

    private bool _disposed;

    public int ConnectedCount => _sessions.Count;

    public int ActiveSessionCount =>
        _sessions.Values.Count(
            session => session.HandshakeCompleted);

    public ServerTransport(
        NetworkSettings settings,
        int tickRate,
        string catalogVersion,
        string publicManifestSha256,
        GameTicketRepository? ticketRepository = null,
        CharacterRepository? characterRepository = null)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (!settings.IsolatedDevelopment &&
            (ticketRepository is null || characterRepository is null))
        {
            throw new InvalidOperationException(
                "Account authentication requires game ticket and character repositories.");
        }

        _ticketRepository = ticketRepository;
        _characterRepository = characterRepository;

        if (!PublicCatalogIdentity.IsSha256(publicManifestSha256))
        {
            throw new ArgumentException(
                "Invalid public manifest SHA-256.",
                nameof(publicManifestSha256));
        }

        _settings = settings;
        _tickRate = tickRate;
        _catalogVersion = catalogVersion;
        _publicManifestSha256 = publicManifestSha256;

        _listener = new EventBasedNetListener();

        _manager = new NetManager(_listener)
        {
            AutoRecycle = true,
            MaxFragmentsCount = 2,
            UnsyncedEvents = false,
            IPv6Enabled = false,
            ChannelsCount = NetworkProtocol.ChannelCount,

            DisconnectTimeout =
                NetworkProtocol.ConnectionTimeoutMilliseconds,

            PingInterval =
                NetworkProtocol.PingIntervalMilliseconds
        };

        RegisterEvents();
    }

    public void Start()
    {
        ObjectDisposedException.ThrowIf(
            _disposed,
            this);

        if (_manager.IsRunning)
        {
            throw new InvalidOperationException(
                "Network transport is already running.");
        }

        IPAddress address =
            IPAddress.Parse(_settings.Address);

        if (!address.Equals(IPAddress.Loopback))
        {
            throw new InvalidOperationException(
                "Only localhost networking is currently supported.");
        }

        if (_settings.IsolatedDevelopment)
        {
            _developmentKey = DevelopmentKey.Read();
        }

        if (!_manager.Start(
                address,
                IPAddress.IPv6Any,
                _settings.Port))
        {
            throw new InvalidOperationException(
                $"Failed to start UDP on {address}:{_settings.Port}.");
        }

        Log.Information(
            "UDP transport started on {Address}:{Port}",
            address,
            _settings.Port);

        Log.Information(
            "Network protocol version: {Version}",
            NetworkProtocol.Version);

        Log.Information(
            "Network authentication mode: {Mode}",
            _settings.IsolatedDevelopment
                ? "Isolated Development"
                : "Account Authentication");
    }

    public void Poll()
    {
        ObjectDisposedException.ThrowIf(
            _disposed,
            this);

        if (!_manager.IsRunning)
        {
            return;
        }

        CheckSessionTimeouts();

        PollAuthentication();

        PollCharacters();

        PollPersistence();

        _manager.PollEvents();

        CheckSessionTimeouts();

        if (_statusDirty && _statusRate.TryAccept())
        {
            _statusDirty = false;

            Broadcast(PacketCodec.Encode(new LobbyStatus
            {
                ConnectedSessions = ActiveSessionCount
            }));
        }
    }

    private void RegisterEvents()
    {
        _listener.ConnectionRequestEvent +=
            HandleConnectionRequest;

        _listener.PeerConnectedEvent +=
            HandlePeerConnected;

        _listener.PeerDisconnectedEvent +=
            HandlePeerDisconnected;

        _listener.NetworkReceiveEvent +=
            HandleNetworkReceive;

        _listener.NetworkErrorEvent +=
            (endpoint, socketError) =>
            {
                Log.Warning(
                    "Network error at {Endpoint}: {Error}",
                    endpoint,
                    socketError);
            };
    }

    private void HandleConnectionRequest(
        ConnectionRequest request)
    {
        if (!_connectionRate.TryAccept() || !IPAddress.IsLoopback(request.RemoteEndPoint.Address) ||
            _manager.ConnectedPeersCount >=
            _settings.MaxConnections)
        {
            request.Reject();

            return;
        }

        request.AcceptIfKey(
            NetworkProtocol.ConnectionKey);
    }

    private void HandlePeerConnected(NetPeer peer)
    {
        if (_sessions.Count >=
            _settings.MaxConnections)
        {
            peer.Disconnect();

            return;
        }

        NetworkSession session = new(
            peer.Id,
            _settings.IsolatedDevelopment);

        _sessions.Add(peer, session);

        Log.Information(
            "Peer connected: {PeerId}, Session: {SessionId}, " +
            "Connections: {Count}",
            peer.Id,
            session.Id,
            ConnectedCount);
    }

    private void HandlePeerDisconnected(
        NetPeer peer,
        DisconnectInfo disconnectInfo)
    {
        if (!_sessions.Remove(
                peer,
                out NetworkSession? session))
        {
            return;
        }

        _statusDirty |= session.HandshakeCompleted;

        ReleaseSession(session);

        Log.Information(
            "Peer disconnected: {PeerId}, Session: {SessionId}, " +
            "Reason: {Reason}, Connections: {Count}",
            peer.Id,
            session.Id,
            disconnectInfo.Reason,
            ConnectedCount);
    }

    private void HandleNetworkReceive(
        NetPeer peer,
        NetPacketReader reader,
        byte channel,
        DeliveryMethod deliveryMethod)
    {
        if (!_sessions.TryGetValue(
                peer,
                out NetworkSession? session))
        {
            peer.Disconnect();

            return;
        }

        if (IsSessionExpired(session))
        {
            RejectPeer(peer, session.HandshakeCompleted ? "Heartbeat timeout." : "Handshake timeout.");
            return;
        }

        if (!session.TryAcceptPacket())
        {
            RejectPeer(
                peer,
                "Packet rate limit exceeded.");

            return;
        }

        if (channel != NetworkProtocol.ReliableChannel ||
            deliveryMethod != DeliveryMethod.ReliableOrdered)
        {
            RejectPeer(
                peer,
                "Unexpected network channel.");

            return;
        }

        if (reader.AvailableBytes < 2 ||
            reader.AvailableBytes > NetworkProtocol.MaxPacketSize + SessionCipher.Overhead)
        {
            RejectPeer(
                peer,
                "Invalid packet size.");

            return;
        }

        try
        {
            byte[] packet =
                reader.GetRemainingBytes();

            if (session.Cipher is not null)
            {
                byte[]? plaintext = session.Cipher.Unprotect(
                    packet,
                    channel,
                    deliveryMethod);

                if (plaintext is null)
                {
                    return;
                }

                packet = plaintext;
            }
            else if (packet.Length > NetworkProtocol.MaxPacketSize)
            {
                throw new InvalidDataException("Invalid handshake packet size.");
            }

            PacketType packetType =
                PacketCodec.GetPacketType(packet);

            switch (packetType)
            {
                case PacketType.ClientHello when !session.HandshakeCompleted && session.AuthenticationTranscript == null:
                    HandleClientHello(
                        peer,
                        session,
                        packet);

                    break;

                case PacketType.ClientAuthenticate
                    when !session.HandshakeCompleted &&
                         session.AuthenticationTranscript is not null &&
                         session.AuthenticationTask is null:

                    HandleAuthentication(
                        peer,
                        session,
                        PacketCodec.DecodeClientAuthenticate(packet));

                    break;

                case PacketType.HeartbeatRequest when session.HandshakeCompleted:
                    HandleHeartbeat(
                        peer,
                        session,
                        packet);

                    break;

                case PacketType.ChatRequest when session.HandshakeCompleted:
                    HandleChat(peer, session, PacketCodec.DecodeChatRequest(packet));
                    break;

                case PacketType.CharacterProfileRequest when session.HandshakeCompleted:
                    HandleCharacterRequest(peer, session, PacketCodec.DecodeCharacterProfileRequest(packet).RequestId, null);
                    break;

                case PacketType.CharacterCreateRequest when session.HandshakeCompleted:
                    CharacterCreateRequest creation = PacketCodec.DecodeCharacterCreateRequest(packet);
                    HandleCharacterRequest(peer, session, creation.RequestId, creation);
                    break;

                case PacketType.CharacterAppearanceUpdate
                    when session.HandshakeCompleted:
                {
                    CharacterCreateRequest appearance =
                        PacketCodec.DecodeAppearanceUpdate(packet);

                    HandleCharacterRequest(
                        peer,
                        session,
                        appearance.RequestId,
                        appearance,
                        updateAppearance: true);

                    break;
                }

                default:
                    RejectPeer(
                        peer,
                        "Unexpected packet type.");

                    break;
            }
        }
        catch (MessagePackSerializationException)
        {
            RejectPeer(
                peer,
                "Invalid MessagePack payload.");
        }
        catch (InvalidDataException)
        {
            RejectPeer(
                peer,
                "Invalid packet payload.");
        }
        catch (CryptographicException)
        {
            RejectPeer(peer, "Packet authentication failed.");
        }
    }

    private void HandleClientHello(
        NetPeer peer,
        NetworkSession session,
        byte[] packet)
    {
        if (session.HandshakeCompleted)
        {
            RejectPeer(
                peer,
                "Duplicate handshake.");

            return;
        }

        ClientHello message =
            PacketCodec.DecodeClientHello(packet);

        if (message.IsolatedDevelopment !=
                _settings.IsolatedDevelopment ||
            message.Nonce?.Length !=
                SessionAuthentication.NonceSize ||
            message.CatalogVersion?.Length
                is not (> 0 and <= 128))
        {
            RejectPeer(
                peer,
                "Invalid authentication mode or handshake.");

            return;
        }

        if (message.ProtocolVersion != NetworkProtocol.Version)
        {
            RejectPeer(
                peer,
                "Protocol version mismatch.");

            return;
        }

        if (!string.Equals(
                message.CatalogVersion,
                _catalogVersion,
                StringComparison.Ordinal))
        {
            RejectPeer(
                peer,
                "Catalog version mismatch.");

            return;
        }

        if (!PublicCatalogIdentity.IsSha256(
                message.PublicManifestSha256) ||
            !string.Equals(
                message.PublicManifestSha256,
                _publicManifestSha256,
                StringComparison.OrdinalIgnoreCase))
        {
            RejectPeer(
                peer,
                "Public catalog checksum mismatch.");

            return;
        }

        ServerHello response = new()
        {
            ProtocolVersion = NetworkProtocol.Version,
            SessionId = session.Id.ToString("N"),
            TickRate = _tickRate,
            CatalogVersion = _catalogVersion,
            PublicManifestSha256 = _publicManifestSha256,
            Nonce = SessionAuthentication.CreateNonce(),
            IsolatedDevelopment =
                _settings.IsolatedDevelopment
        };

        PrepareAuthentication(
            session,
            message,
            packet,
            response);

        SendReliable(
            peer,
            PacketCodec.Encode(response));
    }

    private void HandleHeartbeat(
        NetPeer peer,
        NetworkSession session,
        byte[] packet)
    {
        HeartbeatRequest request =
            PacketCodec.DecodeHeartbeatRequest(packet);

        if (!session.TryAcceptHeartbeat(
                request.Sequence))
        {
            RejectPeer(
                peer,
                "Invalid heartbeat sequence.");

            return;
        }

        HeartbeatResponse response = new()
        {
            Sequence = request.Sequence,
            Access = session.Entitlements?.ToNetwork()
        };

        SendProtected(
            peer, session,
            PacketCodec.Encode(response));

        Log.Debug(
            "Heartbeat: Peer {PeerId}, Sequence {Sequence}, " +
            "Transport ping {Ping} ms",
            peer.Id,
            request.Sequence,
            peer.Ping);
    }

    private void HandleChat(NetPeer peer, NetworkSession session, ChatRequest request)
    {
        if (!PacketCodec.IsValidChatText(request.Text) || !session.ChatRate.TryAccept())
        {
            RejectPeer(peer, "Invalid or excessive lobby messages.");
            return;
        }
        // Bound aggregate fan-out as well as each sender. Excess aggregate traffic is dropped.
        if (!_broadcastRate.TryAccept()) return;
        Broadcast(PacketCodec.Encode(new ChatMessage
        {
            SessionId = session.Id.ToString("N"),
            DisplayName = session.DisplayName,
            Text = request.Text
        }));
    }

    private static void SendProtected(NetPeer peer, NetworkSession session, byte[] packet) =>
        SendReliable(peer, session.Cipher!.Protect(packet, NetworkProtocol.ReliableChannel, DeliveryMethod.ReliableOrdered));

    private void Broadcast(byte[] packet)
    {
        foreach ((NetPeer peer, NetworkSession session) in _sessions)
            if (session.HandshakeCompleted) SendProtected(peer, session, packet);
    }

    private void CheckSessionTimeouts()
    {
        NetPeer[] expiredPeers = _sessions
            .Where(pair =>
                IsSessionExpired(pair.Value))
            .Select(pair => pair.Key)
            .ToArray();

        foreach (NetPeer peer in expiredPeers)
        {
            if (!_sessions.TryGetValue(
                    peer,
                    out NetworkSession? session))
            {
                continue;
            }

            string reason = session.HandshakeCompleted
                ? "Heartbeat timeout."
                : "Handshake timeout.";

            RejectPeer(
                peer,
                reason);
        }
    }

    private static bool IsSessionExpired(
        NetworkSession session)
    {
        if (!session.HandshakeCompleted)
        {
            return session.GetConnectionAgeMilliseconds() >=
                   NetworkProtocol.HandshakeTimeoutMilliseconds;
        }

        if (session.GetIdleMilliseconds() >=
            NetworkProtocol.HeartbeatTimeoutMilliseconds)
        {
            return true;
        }

        if (session.IsolatedDevelopment)
        {
            return false;
        }

        double verificationAge = System.Diagnostics.Stopwatch
            .GetElapsedTime(
                session.LastVerifiedTimestamp)
            .TotalSeconds;

        return verificationAge >=
               SessionCheckDeadline;
    }

    private static void SendReliable(
        NetPeer peer,
        byte[] packet)
    {
        peer.Send(
            packet,
            NetworkProtocol.ReliableChannel,
            DeliveryMethod.ReliableOrdered);
    }

    private void RejectPeer(
        NetPeer peer,
        string reason)
    {
        if (_sessions.Remove(
                peer,
                out NetworkSession? session))
        {
            _statusDirty |= session.HandshakeCompleted;

            ReleaseSession(session);
        }

        Log.Warning(
            "Peer {PeerId} rejected: {Reason}. " +
            "Remaining connections: {Count}",
            peer.Id,
            reason,
            ConnectedCount);

        peer.Disconnect(
            Encoding.UTF8.GetBytes(reason));
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _authenticationShutdown.Cancel();

        try
        {
            if (_manager.IsRunning)
            {
                Log.Information(
                    "Stopping UDP transport. Active sessions: {Count}",
                    ActiveSessionCount);
                _manager.Stop();
            }
        }
        finally
        {
            foreach (NetworkSession session in _sessions.Values.ToArray())
            {
                ReleaseSession(session);
            }

            _sessions.Clear();

            if (_developmentKey != null)
            {
                CryptographicOperations.ZeroMemory(_developmentKey);
                _developmentKey = null;
            }
        }

        Log.Information(
            "UDP transport stopped");
    }
}
