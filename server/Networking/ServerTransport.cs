using System.Net;
using LiteNetLib;
using MessagePack;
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
        string catalogVersion)
    {
        ArgumentNullException.ThrowIfNull(settings);

        _settings = settings;
        _tickRate = tickRate;
        _catalogVersion = catalogVersion;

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
                "Development networking requires " +
                "the IPv4 loopback address 127.0.0.1.");
        }

        bool started = _manager.Start(
            address,
            IPAddress.IPv6Any,
            _settings.Port);

        if (!started)
        {
            throw new InvalidOperationException(
                $"Failed to start UDP transport on " +
                $"{address}:{_settings.Port}.");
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

        CheckPendingHandshakes();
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

            Log.Warning(
                "Connection rejected: server is full");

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
            peer.Id);

        _sessions.Add(
            peer,
            session);

        Log.Information(
            "Peer connected: {PeerId}, " +
            "Session: {SessionId}, Connections: {Count}",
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
                "Peer disconnected: {PeerId}, " +
                "Session: {SessionId}, Reason: {Reason}, " +
                "Connections: {Count}",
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

        if (channel != NetworkProtocol.ReliableChannel ||
            deliveryMethod != DeliveryMethod.ReliableOrdered)
        {
            RejectPeer(
                peer,
                "Unexpected network channel.");

            return;
        }

        if (reader.AvailableBytes < 2 ||
            reader.AvailableBytes >
            NetworkProtocol.MaxPacketSize)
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

            switch (packetType)
            {
                case PacketType.ClientHello:
                    HandleClientHello(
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
        catch (MessagePackSerializationException exception)
        {
            RejectPeer(
                peer,
                $"Invalid MessagePack payload: {exception.Message}");
        }
        catch (InvalidDataException exception)
        {
            RejectPeer(
                peer,
                exception.Message);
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

        if (message.ProtocolVersion !=
            NetworkProtocol.Version)
        {
            RejectPeer(
                peer,
                $"Protocol mismatch: {message.ProtocolVersion}");

            return;
        }

        ServerHello response = new()
        {
            ProtocolVersion =
                NetworkProtocol.Version,

            SessionId =
                session.Id.ToString("N"),

            TickRate =
                _tickRate,

            CatalogVersion =
                _catalogVersion
        };

        byte[] responsePacket =
            PacketCodec.Encode(response);

        session.CompleteHandshake();

        peer.Send(
            responsePacket,
            NetworkProtocol.ReliableChannel,
            DeliveryMethod.ReliableOrdered);

        Log.Information(
            "Development handshake completed: " +
            "Peer {PeerId}, Session {SessionId}, " +
            "Ping {Ping} ms, Active sessions {Count}",
            peer.Id,
            session.Id,
            peer.Ping,
            ActiveSessionCount);
    }

    private void CheckPendingHandshakes()
    {
        NetPeer[] expiredPeers = _sessions
            .Where(pair =>
                !pair.Value.HandshakeCompleted &&
                pair.Value.GetConnectionAgeMilliseconds() >=
                NetworkProtocol.HandshakeTimeoutMilliseconds)
            .Select(pair => pair.Key)
            .ToArray();

        foreach (NetPeer peer in expiredPeers)
        {
            RejectPeer(
                peer,
                "Handshake timeout.");
        }
    }

    private void RejectPeer(
        NetPeer peer,
        string reason)
    {
        Log.Warning(
            "Peer {PeerId} rejected: {Reason}",
            peer.Id,
            reason);

        _sessions.Remove(peer);

        peer.Disconnect();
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
                "Stopping UDP transport. " +
                "Active sessions: {Count}",
                ActiveSessionCount);

            _manager.Stop();
        }

        _sessions.Clear();

        Log.Information(
            "UDP transport stopped");
    }
}
