using System.Net;
using System.Text;
using LiteNetLib;
using MessagePack;
using Network.Data;
using Network.Messages;
using Network.Protocol;
using Serilog;
using Server.Configuration;
using Server.Sessions;

namespace Server.Networking;

internal sealed class ServerTransport : IDisposable
{
    private readonly NetworkSettings _settings;

    private readonly int _tickRate;

    private readonly string _catalogVersion;

    private readonly string _publicManifestSha256;

    private readonly EventBasedNetListener _listener;

    private readonly NetManager _manager;

    private readonly Dictionary<NetPeer, NetworkSession>
        _sessions = new();

    private bool _disposed;

    public int ConnectedCount => _sessions.Count;

    public int ActiveSessionCount =>
        _sessions.Values.Count(
            session => session.HandshakeCompleted);

    public ServerTransport(
        NetworkSettings settings,
        int tickRate,
        string catalogVersion,
        string publicManifestSha256)
    {
        ArgumentNullException.ThrowIfNull(settings);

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

        IPAddress address = IPAddress.Parse(
            _settings.Address);

        if (!address.Equals(IPAddress.Loopback))
        {
            throw new InvalidOperationException(
                "Development networking requires 127.0.0.1.");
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
            "Development networking: local connections only");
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

        _manager.PollEvents();

        CheckSessionTimeouts();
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
        if (_manager.ConnectedPeersCount >=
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

        NetworkSession session = new(peer.Id);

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
        if (_sessions.Remove(
                peer,
                out NetworkSession? session))
        {
            Log.Information(
                "Peer disconnected: {PeerId}, Session: {SessionId}, " +
                "Reason: {Reason}, Connections: {Count}",
                peer.Id,
                session.Id,
                disconnectInfo.Reason,
                ConnectedCount);
        }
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
            reader.AvailableBytes > NetworkProtocol.MaxPacketSize)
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

            PacketType packetType =
                PacketCodec.GetPacketType(packet);

            if (!session.HandshakeCompleted &&
                packetType != PacketType.ClientHello)
            {
                RejectPeer(
                    peer,
                    "Handshake is required.");

                return;
            }

            switch (packetType)
            {
                case PacketType.ClientHello:
                    HandleClientHello(
                        peer,
                        session,
                        packet);

                    break;

                case PacketType.HeartbeatRequest:
                    HandleHeartbeat(
                        peer,
                        session,
                        packet);

                    break;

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
            PublicManifestSha256 = _publicManifestSha256
        };

        byte[] responsePacket =
            PacketCodec.Encode(response);

        session.CompleteHandshake();

        SendReliable(
            peer,
            responsePacket);

        Log.Information(
            "Handshake accepted: Peer {PeerId}, Session {SessionId}, " +
            "Catalog {CatalogVersion}, Active sessions {Count}",
            peer.Id,
            session.Id,
            _catalogVersion,
            ActiveSessionCount);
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
            Sequence = request.Sequence
        };

        SendReliable(
            peer,
            PacketCodec.Encode(response));

        Log.Debug(
            "Heartbeat: Peer {PeerId}, Sequence {Sequence}, " +
            "Transport ping {Ping} ms",
            peer.Id,
            request.Sequence,
            peer.Ping);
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

        return session.GetIdleMilliseconds() >=
               NetworkProtocol.HeartbeatTimeoutMilliseconds;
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
        _sessions.Remove(peer);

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

        if (_manager.IsRunning)
        {
            Log.Information(
                "Stopping UDP transport. Active sessions: {Count}",
                ActiveSessionCount);

            _manager.Stop();
        }

        _sessions.Clear();

        Log.Information(
            "UDP transport stopped");
    }
}
