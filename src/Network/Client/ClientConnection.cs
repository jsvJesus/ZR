using System.Diagnostics;
using System.Net;
using System.Text;
using LiteNetLib;
using MessagePack;
using Network.Data;
using Network.Messages;
using Network.Protocol;

namespace Network.Client;

public sealed class ClientConnection : IDisposable
{
    private const int MaxReconnectAttempts = 10;
    private const int InitialReconnectDelayMilliseconds = 1000;
    private const int MaxReconnectDelayMilliseconds = 8000;

    private readonly int _port;
    private readonly PublicCatalogIdentity _catalog;

    private NetManager? _manager;
    private NetPeer? _peer;

    private long _stateTimestamp;
    private long _heartbeatSentTimestamp;

    private uint _heartbeatSequence;
    private uint? _pendingHeartbeat;

    private bool _disposed;

    public ConnectionState State { get; private set; } =
        ConnectionState.Idle;

    public Guid? SessionId { get; private set; }

    public int ServerTickRate { get; private set; }

    public int ReconnectAttempt { get; private set; }

    public int ReconnectDelayMilliseconds { get; private set; }

    public int ConnectionGeneration { get; private set; }

    public uint LastConfirmedHeartbeatSequence { get; private set; }

    public double? RoundTripTimeMilliseconds { get; private set; }

    public int Ping => State == ConnectionState.Connected
        ? _peer?.Ping ?? 0
        : 0;

    public string? LastError { get; private set; }

    public bool IsConnected =>
        State == ConnectionState.Connected;

    private bool IsAttemptActive =>
        State is ConnectionState.Connecting
            or ConnectionState.Handshaking
            or ConnectionState.Connected;

    public ClientConnection(
        int port,
        PublicCatalogIdentity catalog)
    {
        if (port is < 1 or > 65535)
        {
            throw new ArgumentOutOfRangeException(nameof(port));
        }

        ArgumentNullException.ThrowIfNull(catalog);

        _port = port;
        _catalog = catalog;
    }

    public void Start()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (State != ConnectionState.Idle)
        {
            throw new InvalidOperationException(
                "Client connection has already been started.");
        }

        BeginConnectionAttempt();
    }

    public void Poll()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (State == ConnectionState.WaitingToReconnect &&
            GetStateAgeMilliseconds() >= ReconnectDelayMilliseconds)
        {
            CloseTransport();
            BeginConnectionAttempt();
        }

        if (_manager == null)
        {
            return;
        }

        if (IsAttemptActive)
        {
            _manager.PollEvents();

            if (IsAttemptActive)
            {
                UpdateConnection();
            }
        }

        if (!IsAttemptActive)
        {
            CloseTransport();
        }
    }

    private void BeginConnectionAttempt()
    {
        CloseTransport();
        ResetSession();

        EventBasedNetListener listener = new();

        NetManager manager = new(listener)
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

        _manager = manager;

        SetState(ConnectionState.Connecting);

        listener.PeerConnectedEvent += peer =>
        {
            if (ReferenceEquals(_manager, manager))
            {
                HandlePeerConnected(peer);
            }
        };

        listener.PeerDisconnectedEvent += (peer, info) =>
        {
            if (ReferenceEquals(_manager, manager))
            {
                HandlePeerDisconnected(peer, info);
            }
        };

        listener.NetworkReceiveEvent +=
            (peer, reader, channel, deliveryMethod) =>
            {
                if (ReferenceEquals(_manager, manager))
                {
                    HandleNetworkReceive(
                        peer,
                        reader,
                        channel,
                        deliveryMethod);
                }
            };

        listener.NetworkErrorEvent += (endpoint, error) =>
        {
            if (ReferenceEquals(_manager, manager))
            {
                Fail(
                    $"Network error: {endpoint}, {error}",
                    retryable: true);
            }
        };

        if (!manager.Start(
                IPAddress.Loopback,
                IPAddress.IPv6Any,
                0))
        {
            Fail(
                "Unable to start client network transport.",
                retryable: true);

            return;
        }

        _peer = manager.Connect(
            new IPEndPoint(IPAddress.Loopback, _port),
            NetworkProtocol.ConnectionKey);

        if (_peer == null)
        {
            Fail(
                "Unable to initiate connection.",
                retryable: true);
        }
    }

    private void HandlePeerConnected(NetPeer peer)
    {
        if (State != ConnectionState.Connecting ||
            !ReferenceEquals(peer, _peer))
        {
            return;
        }

        SetState(ConnectionState.Handshaking);

        ClientHello message = new()
        {
            ProtocolVersion = NetworkProtocol.Version,
            CatalogVersion = _catalog.CatalogVersion,
            PublicManifestSha256 = _catalog.ManifestSha256
        };

        SendReliable(PacketCodec.Encode(message));
    }

    private void HandlePeerDisconnected(
        NetPeer peer,
        DisconnectInfo info)
    {
        if (!IsAttemptActive ||
            !ReferenceEquals(peer, _peer))
        {
            return;
        }

        string reason = info.Reason.ToString();
        bool retryable = false;

        switch (info.Reason)
        {
            case DisconnectReason.ConnectionFailed:
            case DisconnectReason.Timeout:
            case DisconnectReason.HostUnreachable:
            case DisconnectReason.NetworkUnreachable:
            case DisconnectReason.PeerNotFound:
            case DisconnectReason.Reconnect:
                retryable = true;
                break;

            case DisconnectReason.RemoteConnectionClose:
            {
                int payloadSize =
                    info.AdditionalData?.AvailableBytes ?? 0;

                if (payloadSize == 0)
                {
                    reason = "Server closed the connection.";
                    retryable = true;
                }
                else if (payloadSize <= NetworkProtocol.MaxPacketSize)
                {
                    reason = Encoding.UTF8.GetString(
                        info.AdditionalData!.GetRemainingBytes());

                    retryable =
                        reason == "Heartbeat timeout." ||
                        reason == "Handshake timeout.";
                }
                else
                {
                    reason = "Invalid disconnect payload.";
                }

                break;
            }
        }

        Fail(reason, retryable);
    }

    private void HandleNetworkReceive(
        NetPeer peer,
        NetPacketReader reader,
        byte channel,
        DeliveryMethod deliveryMethod)
    {
        if (!IsAttemptActive ||
            !ReferenceEquals(peer, _peer))
        {
            return;
        }

        try
        {
            if (channel != NetworkProtocol.ReliableChannel ||
                deliveryMethod != DeliveryMethod.ReliableOrdered)
            {
                throw new InvalidDataException(
                    "Unexpected server network channel.");
            }

            if (reader.AvailableBytes < 2 ||
                reader.AvailableBytes > NetworkProtocol.MaxPacketSize)
            {
                throw new InvalidDataException(
                    "Invalid server packet size.");
            }

            byte[] packet = reader.GetRemainingBytes();

            switch (PacketCodec.GetPacketType(packet))
            {
                case PacketType.ServerHello:
                    HandleServerHello(
                        PacketCodec.DecodeServerHello(packet));
                    break;

                case PacketType.HeartbeatResponse:
                    HandleHeartbeatResponse(
                        PacketCodec.DecodeHeartbeatResponse(packet));
                    break;

                default:
                    throw new InvalidDataException(
                        "Unexpected server packet type.");
            }
        }
        catch (MessagePackSerializationException exception)
        {
            Fail(exception.Message, retryable: false);
        }
        catch (InvalidDataException exception)
        {
            Fail(exception.Message, retryable: false);
        }
    }

    private void HandleServerHello(ServerHello response)
    {
        if (State != ConnectionState.Handshaking)
        {
            throw new InvalidDataException(
                "Unexpected or duplicate ServerHello.");
        }

        if (response.ProtocolVersion != NetworkProtocol.Version)
        {
            throw new InvalidDataException(
                "Server protocol version mismatch.");
        }

        if (!Guid.TryParseExact(
                response.SessionId,
                "N",
                out Guid sessionId) ||
            sessionId == Guid.Empty)
        {
            throw new InvalidDataException(
                "Invalid server session ID.");
        }

        if (response.TickRate is < 1 or > 128)
        {
            throw new InvalidDataException(
                "Invalid server tick rate.");
        }

        if (!string.Equals(
                response.CatalogVersion,
                _catalog.CatalogVersion,
                StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                "Server catalog version mismatch.");
        }

        if (!string.Equals(
                response.PublicManifestSha256,
                _catalog.ManifestSha256,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                "Server catalog checksum mismatch.");
        }

        SessionId = sessionId;
        ServerTickRate = response.TickRate;
        ConnectionGeneration++;
        LastError = null;

        SetState(ConnectionState.Connected);
    }

    private void HandleHeartbeatResponse(
        HeartbeatResponse response)
    {
        if (State != ConnectionState.Connected ||
            _pendingHeartbeat == null ||
            response.Sequence != _pendingHeartbeat.Value)
        {
            throw new InvalidDataException(
                "Invalid heartbeat response.");
        }

        RoundTripTimeMilliseconds = Stopwatch
            .GetElapsedTime(_heartbeatSentTimestamp)
            .TotalMilliseconds;

        LastConfirmedHeartbeatSequence = response.Sequence;

        _pendingHeartbeat = null;

        ReconnectAttempt = 0;
        ReconnectDelayMilliseconds = 0;
    }

    private void UpdateConnection()
    {
        switch (State)
        {
            case ConnectionState.Connecting:
                if (GetStateAgeMilliseconds() >=
                    NetworkProtocol.ConnectionTimeoutMilliseconds)
                {
                    Fail(
                        "Connection timeout.",
                        retryable: true);
                }

                break;

            case ConnectionState.Handshaking:
                if (GetStateAgeMilliseconds() >=
                    NetworkProtocol.HandshakeTimeoutMilliseconds)
                {
                    Fail(
                        "Handshake timeout.",
                        retryable: true);
                }

                break;

            case ConnectionState.Connected:
                UpdateHeartbeat();
                break;
        }
    }

    private void UpdateHeartbeat()
    {
        if (_pendingHeartbeat != null)
        {
            double elapsed = Stopwatch
                .GetElapsedTime(_heartbeatSentTimestamp)
                .TotalMilliseconds;

            if (elapsed >= NetworkProtocol.HeartbeatTimeoutMilliseconds)
            {
                Fail(
                    "Server heartbeat timeout.",
                    retryable: true);
            }

            return;
        }

        if (_heartbeatSequence != 0 &&
            Stopwatch.GetElapsedTime(_heartbeatSentTimestamp)
                .TotalMilliseconds <
            NetworkProtocol.HeartbeatIntervalMilliseconds)
        {
            return;
        }

        if (_heartbeatSequence == uint.MaxValue)
        {
            Fail(
                "Heartbeat sequence exhausted.",
                retryable: true);

            return;
        }

        _heartbeatSequence++;

        HeartbeatRequest request = new()
        {
            Sequence = _heartbeatSequence
        };

        _pendingHeartbeat = request.Sequence;
        _heartbeatSentTimestamp = Stopwatch.GetTimestamp();

        SendReliable(PacketCodec.Encode(request));
    }

    private void SendReliable(byte[] packet)
    {
        if (_peer == null)
        {
            Fail(
                "Network peer is unavailable.",
                retryable: true);

            return;
        }

        _peer.Send(
            packet,
            NetworkProtocol.ReliableChannel,
            DeliveryMethod.ReliableOrdered);
    }

    private void Fail(
        string reason,
        bool retryable)
    {
        if (!IsAttemptActive)
        {
            return;
        }

        LastError = reason;

        ResetSession();

        if (!retryable)
        {
            SetState(ConnectionState.Failed);

            return;
        }

        if (ReconnectAttempt >= MaxReconnectAttempts)
        {
            LastError =
                $"Reconnect limit reached. Last error: {reason}";

            SetState(ConnectionState.Failed);

            return;
        }

        ReconnectAttempt++;

        int exponent = Math.Min(ReconnectAttempt - 1, 3);

        ReconnectDelayMilliseconds = Math.Min(
            InitialReconnectDelayMilliseconds * (1 << exponent),
            MaxReconnectDelayMilliseconds);

        SetState(ConnectionState.WaitingToReconnect);
    }

    private void ResetSession()
    {
        SessionId = null;
        ServerTickRate = 0;

        _heartbeatSequence = 0;
        _pendingHeartbeat = null;
        _heartbeatSentTimestamp = 0;

        LastConfirmedHeartbeatSequence = 0;
        RoundTripTimeMilliseconds = null;
    }

    private void SetState(ConnectionState state)
    {
        State = state;
        _stateTimestamp = Stopwatch.GetTimestamp();
    }

    private double GetStateAgeMilliseconds()
    {
        return Stopwatch
            .GetElapsedTime(_stateTimestamp)
            .TotalMilliseconds;
    }

    private void CloseTransport()
    {
        NetManager? manager = _manager;

        _manager = null;
        _peer = null;

        if (manager?.IsRunning == true)
        {
            manager.Stop();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        SetState(ConnectionState.Stopped);

        CloseTransport();
        ResetSession();
    }
}
