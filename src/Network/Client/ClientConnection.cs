using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using LiteNetLib;
using MessagePack;
using Network.Data;
using Network.Messages;
using Network.Protocol;
using Network.Security;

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

    private byte[]? _developmentKey;
    private byte[]? _helloPacket;
    private SessionCipher? _cipher;
    private Guid? _proposedSessionId;
    private readonly PacketRateLimiter _incoming = new(64, 128);
    private readonly PacketRateLimiter _outgoingChat = new(2, 2);
    private readonly Queue<ChatMessage> _messages = new();

    public IReadOnlyCollection<ChatMessage> Messages => _messages.ToArray();
    public string? DisplayName { get; private set; }
    public int ConnectedSessions { get; private set; }
    public long MessageRevision { get; private set; }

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
            or ConnectionState.Authenticating
            or ConnectionState.Connected;

    public ClientConnection(
        int port,
        PublicCatalogIdentity catalog,
        bool isolatedDevelopment = false)
    {
        if (port is < 1 or > 65535)
        {
            throw new ArgumentOutOfRangeException(nameof(port));
        }

        ArgumentNullException.ThrowIfNull(catalog);

        if (!isolatedDevelopment)
            throw new InvalidOperationException("Only explicitly isolated development sessions are available before account authentication is implemented.");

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
            CheckTimeouts();
            if (IsAttemptActive) _manager.PollEvents();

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
            MaxFragmentsCount = 2,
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

        try { _developmentKey = DevelopmentKey.Read(); }
        catch (InvalidOperationException exception)
        {
            Fail(exception.Message, retryable: false);
            return;
        }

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
            PublicManifestSha256 = _catalog.ManifestSha256,
            Nonce = SessionAuthentication.CreateNonce(),
            IsolatedDevelopment = true
        };

        _helloPacket = PacketCodec.Encode(message);
        SendReliable(_helloPacket);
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

        // LiteNetLib's disconnect payload is not authenticated by SessionCipher.
        // Never let its arbitrary text decide permanent authentication failure.
        Fail($"Transport disconnected: {info.Reason}. Check server/key/catalog settings if this persists.", retryable: true);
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
            CheckTimeouts();
            if (!IsAttemptActive) return;
            if (!_incoming.TryAccept())
                throw new InvalidDataException("Server packet rate limit exceeded.");
            if (channel != NetworkProtocol.ReliableChannel ||
                deliveryMethod != DeliveryMethod.ReliableOrdered)
            {
                throw new InvalidDataException(
                    "Unexpected server network channel.");
            }

            if (reader.AvailableBytes < 2 ||
                reader.AvailableBytes > NetworkProtocol.MaxPacketSize + SessionCipher.Overhead)
            {
                throw new InvalidDataException(
                    "Invalid server packet size.");
            }

            byte[] packet = reader.GetRemainingBytes();

            if (_cipher != null)
            {
                byte[]? plaintext = _cipher.Unprotect(packet, channel, deliveryMethod);
                if (plaintext == null) return;
                packet = plaintext;
            }
            else if (packet.Length > NetworkProtocol.MaxPacketSize)
            {
                throw new InvalidDataException("Invalid server handshake size.");
            }

            switch (PacketCodec.GetPacketType(packet))
            {
                case PacketType.ServerHello when State == ConnectionState.Handshaking:
                    HandleServerHello(
                        PacketCodec.DecodeServerHello(packet));
                    break;

                case PacketType.SessionAccepted when State == ConnectionState.Authenticating:
                    HandleSessionAccepted(PacketCodec.DecodeSessionAccepted(packet));
                    break;

                case PacketType.HeartbeatResponse when State == ConnectionState.Connected:
                    HandleHeartbeatResponse(
                        PacketCodec.DecodeHeartbeatResponse(packet));
                    break;

                case PacketType.ChatMessage when State == ConnectionState.Connected:
                    HandleChatMessage(PacketCodec.DecodeChatMessage(packet));
                    break;

                case PacketType.LobbyStatus when State == ConnectionState.Connected:
                    int count = PacketCodec.DecodeLobbyStatus(packet).ConnectedSessions;
                    if (count is < 1 or > 10000) throw new InvalidDataException("Invalid lobby session count.");
                    ConnectedSessions = count;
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
        catch (CryptographicException)
        {
            Fail("Server packet authentication failed.", retryable: false);
        }
    }

    private void HandleServerHello(ServerHello response)
    {
        if (State != ConnectionState.Handshaking)
        {
            throw new InvalidDataException(
                "Unexpected or duplicate ServerHello.");
        }

        byte[] transcript = SessionAuthentication.Transcript(_helloPacket!, response);
        if (!SessionAuthentication.VerifyProof(_developmentKey!, transcript, response.Proof, server: true))
            throw new InvalidDataException($"Не удалось подтвердить ключ сервера. Запускайте сервер и редактор под одним пользователем Windows. Если задана {DevelopmentKey.EnvironmentVariable}, её значение должно совпадать у обоих процессов; для автоматического ключа уберите переменную у обоих и перезапустите их.");

        if (!response.IsolatedDevelopment || response.ProtocolVersion != NetworkProtocol.Version)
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

        _proposedSessionId = sessionId;
        ServerTickRate = response.TickRate;

        _cipher = new SessionCipher(_developmentKey!, transcript, client: true);
        SendReliable(PacketCodec.Encode(new ClientAuthenticate
        {
            Proof = SessionAuthentication.Proof(_developmentKey!, transcript, server: false)
        }));
        CryptographicOperations.ZeroMemory(_developmentKey!);
        _developmentKey = null;
        _helloPacket = null;
        SetState(ConnectionState.Authenticating);
    }

    private void HandleSessionAccepted(SessionAccepted response)
    {
        if (!response.IsolatedDevelopment || _proposedSessionId == null ||
            response.SessionId != _proposedSessionId.Value.ToString("N") ||
            response.DisplayName != "Dev-" + response.SessionId[..8])
            throw new InvalidDataException("Invalid isolated session acceptance.");
        SessionId = _proposedSessionId;
        DisplayName = response.DisplayName;
        ConnectedSessions = 1;
        ConnectionGeneration++;
        LastError = null;

        SetState(ConnectionState.Connected);
    }

    private void HandleChatMessage(ChatMessage message)
    {
        if (!Guid.TryParseExact(message.SessionId, "N", out Guid id) || id == Guid.Empty ||
            message.DisplayName != "Dev-" + message.SessionId[..8] || !PacketCodec.IsValidChatText(message.Text))
            throw new InvalidDataException("Invalid lobby message.");
        while (_messages.Count >= NetworkProtocol.MaxHistoryMessages) _messages.Dequeue();
        _messages.Enqueue(message);
        MessageRevision++;
    }

    public bool TrySendChat(string text)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!IsConnected || !PacketCodec.IsValidChatText(text) || !_outgoingChat.TryAccept()) return false;
        SendProtected(PacketCodec.Encode(new ChatRequest { Text = text }));
        return true;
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
        CheckTimeouts();
        if (State == ConnectionState.Connected) UpdateHeartbeat();
    }

    private void CheckTimeouts()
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
            case ConnectionState.Authenticating:
                if (GetStateAgeMilliseconds() >=
                    NetworkProtocol.HandshakeTimeoutMilliseconds)
                {
                    Fail(
                        "Handshake timeout.",
                        retryable: true);
                }

                break;

            case ConnectionState.Connected:
                if (_pendingHeartbeat != null && Stopwatch.GetElapsedTime(_heartbeatSentTimestamp).TotalMilliseconds >=
                    NetworkProtocol.HeartbeatTimeoutMilliseconds)
                    Fail("Server heartbeat timeout.", retryable: true);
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

        SendProtected(PacketCodec.Encode(request));
    }

    private void SendProtected(byte[] packet) =>
        SendReliable(_cipher!.Protect(packet, NetworkProtocol.ReliableChannel, DeliveryMethod.ReliableOrdered));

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

        ReconnectDelayMilliseconds += Random.Shared.Next(0, 251);

        SetState(ConnectionState.WaitingToReconnect);
    }

    private void ResetSession()
    {
        _cipher?.Dispose();
        _cipher = null;
        if (_developmentKey != null) CryptographicOperations.ZeroMemory(_developmentKey);
        _developmentKey = null;
        _helloPacket = null;
        _proposedSessionId = null;
        DisplayName = null;
        ConnectedSessions = 0;
        if (_messages.Count != 0)
        {
            _messages.Clear();
            MessageRevision++;
        }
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

        try { CloseTransport(); }
        finally { ResetSession(); }
    }
}
