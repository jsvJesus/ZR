using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using LiteNetLib;
using MessagePack;
using Network.Characters;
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

    private readonly bool _isolatedDevelopment;
    private readonly string _ticketId = string.Empty;
    private byte[]? _ticketKey;
    private ECDiffieHellman? _ephemeralKey;

    private NetManager? _manager;
    private NetPeer? _peer;

    private byte[]? _handshakeKey;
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

    public CharacterProfile? Character { get; private set; }
    public AccountAccess? AccountAccess { get; private set; }
    public bool CharacterLoaded { get; private set; }
    public bool CharacterRequestPending => _pendingCharacterRequest is not null;
    public string? CharacterError { get; private set; }
    public long CharacterRevision { get; private set; }

    private int _characterRequestSequence;
    private int? _pendingCharacterRequest;
    private long _characterRequestTimestamp;
    private bool _pendingCharacterCreation;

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
        bool isolatedDevelopment = false,
        string? gameTicket = null)
    {
        if (port is < 1 or > 65535)
        {
            throw new ArgumentOutOfRangeException(
                nameof(port));
        }

        ArgumentNullException.ThrowIfNull(catalog);

        _port = port;
        _catalog = catalog;
        _isolatedDevelopment = isolatedDevelopment;

        if (isolatedDevelopment)
        {
            if (!string.IsNullOrEmpty(gameTicket))
            {
                throw new InvalidOperationException(
                    "Development mode cannot use game tickets.");
            }

            return;
        }

        if (!GameKeyExchange.TryParseTicket(
                gameTicket,
                out string ticketId,
                out byte[] secret))
        {
            throw new InvalidOperationException(
                "A valid game ticket is required.");
        }

        _ticketId = ticketId;
        _ticketKey = secret;
    }

    private void ApplyAccountAccess(AccountAccess? access)
    {
        if (_isolatedDevelopment)
        {
            if (access is not null)
            {
                throw new InvalidDataException(
                    "Unexpected development account access.");
            }

            AccountAccess = null;

            return;
        }

        if (access is null || !access.IsValid())
        {
            throw new InvalidDataException(
                "Invalid account access.");
        }

        AccountAccess = access;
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

        try
        {
            if (_isolatedDevelopment)
            {
                _handshakeKey = DevelopmentKey.Read();
            }
            else
            {
                _handshakeKey = _ticketKey
                                ?? throw new InvalidOperationException(
                                    "A new game ticket is required.");

                _ticketKey = null;

                _ephemeralKey =
                    GameKeyExchange.Create();
            }
        }
        catch (InvalidOperationException exception)
        {
            Fail(
                exception.Message,
                retryable: false);

            return;
        }
        catch (CryptographicException)
        {
            Fail(
                "Unable to initialize game key exchange.",
                retryable: false);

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
            IsolatedDevelopment = _isolatedDevelopment,
            TicketId = _ticketId,
            EphemeralPublicKey =
                _ephemeralKey?.ExportSubjectPublicKeyInfo()
                ?? []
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

                case PacketType.CharacterProfileResult when State == ConnectionState.Connected:
                    HandleCharacterProfileResult(PacketCodec.DecodeCharacterProfileResult(packet));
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

        if (response.IsolatedDevelopment !=
                _isolatedDevelopment ||
            response.ProtocolVersion !=
                NetworkProtocol.Version)
        {
            throw new InvalidDataException(
                "Server protocol or authentication mode mismatch.");
        }

        byte[] transcript =
            SessionAuthentication.Transcript(
                _helloPacket!,
                response);

        if (!_isolatedDevelopment)
        {
            byte[] sessionKey =
                GameKeyExchange.Derive(
                    _ephemeralKey!,
                    response.EphemeralPublicKey,
                    _handshakeKey!,
                    transcript);

            CryptographicOperations.ZeroMemory(
                _handshakeKey!);

            _handshakeKey = sessionKey;

            _ephemeralKey!.Dispose();

            _ephemeralKey = null;
        }
        else if (response.EphemeralPublicKey?.Length != 0)
        {
            throw new InvalidDataException(
                "Invalid development handshake.");
        }

        if (!SessionAuthentication.VerifyProof(
                _handshakeKey!,
                transcript,
                response.Proof,
                server: true))
        {
            throw new InvalidDataException(
                "Server authentication failed.");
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

        _cipher = new SessionCipher(
            _handshakeKey!,
            transcript,
            client: true);

        byte[] authenticationPacket =
            PacketCodec.Encode(new ClientAuthenticate
            {
                Proof = SessionAuthentication.Proof(
                    _handshakeKey!,
                    transcript,
                    server: false)
            });

        CryptographicOperations.ZeroMemory(
            _handshakeKey!);

        _handshakeKey = null;

        _helloPacket = null;

        SetState(ConnectionState.Authenticating);

        if (_isolatedDevelopment)
        {
            SendReliable(authenticationPacket);
        }
        else
        {
            SendProtected(authenticationPacket);
        }
    }

    private void HandleSessionAccepted(
        SessionAccepted response)
    {
        string expectedPrefix =
            _isolatedDevelopment
                ? "Dev-"
                : "Player-";

        if (response.IsolatedDevelopment !=
            _isolatedDevelopment ||
            _proposedSessionId is null ||
            response.SessionId !=
            _proposedSessionId.Value.ToString("N") ||
            response.DisplayName !=
            expectedPrefix + response.SessionId[..8])
        {
            throw new InvalidDataException(
                "Invalid session acceptance.");
        }

        ApplyAccountAccess(response.Access);

        SessionId = _proposedSessionId;
        DisplayName = response.DisplayName;
        ConnectedSessions = 1;
        ConnectionGeneration++;
        LastError = null;

        SetState(ConnectionState.Connected);
        RequestCharacterProfile();
    }

    public bool RequestCharacterProfile()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!BeginCharacterRequest(creation: false)) return false;
        CharacterLoaded = false;
        SendProtected(PacketCodec.Encode(new CharacterProfileRequest { RequestId = _pendingCharacterRequest!.Value }));
        return true;
    }

    public bool CreateCharacter(
        CharacterCreateRequest request)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(request);

        if (!IsConnected ||
            CharacterRequestPending ||
            !CharacterLoaded ||
            Character is not null)
        {
            return false;
        }

        if (!CharacterCreationRules.TryValidateCreation(
                request,
                out string errorCode))
        {
            CharacterError = errorCode;
            CharacterRevision++;

            return false;
        }

        if (!BeginCharacterRequest(creation: true))
        {
            return false;
        }

        SendProtected(
            PacketCodec.Encode(
                new CharacterCreateRequest
                {
                    RequestId = _pendingCharacterRequest!.Value,

                    Name = CharacterCreationRules.NormalizeName(
                        request.Name),

                    FactionId = request.FactionId,

                    TorsoType = request.TorsoType,
                    LegsType = request.LegsType,
                    BootsType = request.BootsType,

                    TorsoColor = request.TorsoColor,
                    LegsColor = request.LegsColor,
                    BootsColor = request.BootsColor,

                    HairType = request.HairType,
                    BeardType = request.BeardType,
                    MustacheType = request.MustacheType,
                    HairColor = request.HairColor,

                    FaceShape = request.FaceShape,
                    SkinColor = request.SkinColor,
                    EyeColor = request.EyeColor
                }));

        return true;
    }

    public bool UpdateCharacterAppearance(
        CharacterCreateRequest request)
    {
        ObjectDisposedException.ThrowIf(
            _disposed,
            this);

        ArgumentNullException.ThrowIfNull(request);

        if (!IsConnected ||
            CharacterRequestPending ||
            !CharacterLoaded ||
            Character is not { } character)
        {
            return false;
        }

        if (request.Name != character.Name ||
            request.FactionId != character.FactionId)
        {
            CharacterError = "invalid_appearance";
            CharacterRevision++;

            return false;
        }

        if (!CharacterCreationRules.TryValidate(
                request,
                out string errorCode))
        {
            CharacterError = errorCode;
            CharacterRevision++;

            return false;
        }

        if (!BeginCharacterRequest(creation: true))
        {
            return false;
        }

        var appearance = new CharacterCreateRequest
        {
            RequestId = _pendingCharacterRequest!.Value,
            ExpectedRevision = character.Revision,

            Name = character.Name,
            FactionId = character.FactionId,

            TorsoType = request.TorsoType,
            LegsType = request.LegsType,
            BootsType = request.BootsType,

            TorsoColor = request.TorsoColor,
            LegsColor = request.LegsColor,
            BootsColor = request.BootsColor,

            HairType = request.HairType,
            BeardType = request.BeardType,
            MustacheType = request.MustacheType,
            HairColor = request.HairColor,

            FaceShape = request.FaceShape,
            SkinColor = request.SkinColor,
            EyeColor = request.EyeColor
        };

        SendProtected(
            PacketCodec.EncodeAppearanceUpdate(
                appearance));

        return true;
    }

    private bool BeginCharacterRequest(bool creation)
    {
        if (!IsConnected || CharacterRequestPending) return false;
        if (_isolatedDevelopment)
        {
            CharacterError = "development_unavailable";
            CharacterRevision++;
            return false;
        }
        if (_characterRequestSequence == int.MaxValue)
        {
            CharacterError = "unavailable";
            CharacterRevision++;
            return false;
        }
        _pendingCharacterRequest = ++_characterRequestSequence;
        _pendingCharacterCreation = creation;
        _characterRequestTimestamp = Stopwatch.GetTimestamp();
        CharacterError = null;
        CharacterRevision++;
        return true;
    }

    private void HandleCharacterProfileResult(
        CharacterProfileResult result)
    {
        if (_pendingCharacterRequest is null ||
            result.RequestId != _pendingCharacterRequest.Value)
        {
            return;
        }

        if (result.Success)
        {
            if (!string.IsNullOrEmpty(result.ErrorCode) ||
                (_pendingCharacterCreation &&
                 result.Character is null))
            {
                throw new InvalidDataException(
                    "Invalid character response.");
            }

            if (result.Character is { } character)
            {
                if (!IsValidCharacterProfile(character))
                {
                    throw new InvalidDataException(
                        "Invalid character profile.");
                }
            }

            Character = result.Character;
            CharacterLoaded = true;
            CharacterError = null;
        }
        else
        {
            if (result.Character is not null ||
                result.ErrorCode is not
                    (
                    "invalid_name" or
                    "invalid_appearance" or
                    "name_taken" or
                    "character_exists" or
                    "unavailable" or
                    "development_unavailable" or
                    "timeout"
                    ))
            {
                throw new InvalidDataException(
                    "Invalid character error response.");
            }

            CharacterError = result.ErrorCode;

            if (_pendingCharacterCreation &&
                result.ErrorCode is
                    (
                    "unavailable" or
                    "timeout" or
                    "character_exists"
                    ))
            {
                CharacterLoaded = false;
            }
        }

        _pendingCharacterRequest = null;
        _pendingCharacterCreation = false;

        CharacterRevision++;
    }

    private static bool IsValidCharacterProfile(
        CharacterProfile character)
    {
        if (character.Id <= 0 ||
            character.Revision < 0 ||
            character.Level < 1 ||
            character.Experience < 0 ||
            character.Credits < 0 ||
            character.Gold < 0 ||
            character.Reputation is null ||
            character.Reputation.Length > 256 ||
            character.OwnedSkinIds is null ||
            character.SelectedSkinIds is null)
        {
            return false;
        }

        CharacterCreateRequest appearance = new()
        {
            Name = character.Name,
            FactionId = character.FactionId,

            TorsoType = character.TorsoType,
            LegsType = character.LegsType,
            BootsType = character.BootsType,

            TorsoColor = character.TorsoColor,
            LegsColor = character.LegsColor,
            BootsColor = character.BootsColor,

            HairType = character.HairType,
            BeardType = character.BeardType,
            MustacheType = character.MustacheType,
            HairColor = character.HairColor,

            FaceShape = character.FaceShape,
            SkinColor = character.SkinColor,
            EyeColor = character.EyeColor
        };

        if (!FactionProgressRules.IsValid(
                character.FactionPrestige,
                character.FactionReputation))
        {
            return false;
        }

        if (!CharacterCreationRules.TryValidate(
                appearance,
                out _))
        {
            return false;
        }

        HashSet<int> ownedSkins =
            character.OwnedSkinIds.ToHashSet();

        if (ownedSkins.Contains(0) ||
            ownedSkins.Count != character.OwnedSkinIds.Length)
        {
            return false;
        }

        HashSet<int> selectedSkins =
            character.SelectedSkinIds.ToHashSet();

        if (selectedSkins.Count != character.SelectedSkinIds.Length)
        {
            return false;
        }

        return selectedSkins.IsSubsetOf(
            ownedSkins);
    }

    private void HandleChatMessage(ChatMessage message)
    {
        string expectedPrefix =
            _isolatedDevelopment
                ? "Dev-"
                : "Player-";

        if (!Guid.TryParseExact(
                message.SessionId,
                "N",
                out Guid id) ||
            id == Guid.Empty ||
            message.DisplayName !=
            expectedPrefix + message.SessionId[..8] ||
            !PacketCodec.IsValidChatText(message.Text))
        {
            throw new InvalidDataException(
                "Invalid lobby message.");
        }

        while (_messages.Count >=
               NetworkProtocol.MaxHistoryMessages)
        {
            _messages.Dequeue();
        }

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

        ApplyAccountAccess(response.Access);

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
                if (IsConnected && _pendingCharacterRequest is not null &&
                    Stopwatch.GetElapsedTime(_characterRequestTimestamp).TotalMilliseconds >=
                    NetworkProtocol.CharacterRequestTimeoutMilliseconds)
                {
                    if (_pendingCharacterCreation) CharacterLoaded = false;
                    _pendingCharacterRequest = null;
                    _pendingCharacterCreation = false;
                    CharacterError = "timeout";
                    CharacterRevision++;
                }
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

        if (!_isolatedDevelopment)
        {
            retryable = false;

            reason += " Obtain a new game ticket to reconnect.";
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
        _ephemeralKey?.Dispose();
        _ephemeralKey = null;
        _cipher?.Dispose();
        _cipher = null;
        if (_handshakeKey != null) CryptographicOperations.ZeroMemory(_handshakeKey);
        _handshakeKey = null;
        _helloPacket = null;
        _proposedSessionId = null;
        DisplayName = null;
        AccountAccess = null;
        Character = null;
        CharacterLoaded = false;
        CharacterError = null;
        _pendingCharacterRequest = null;
        _pendingCharacterCreation = false;
        _characterRequestTimestamp = 0;
        CharacterRevision++;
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

        if (_ticketKey is not null)
        {
            CryptographicOperations.ZeroMemory(
                _ticketKey);

            _ticketKey = null;
        }

        SetState(ConnectionState.Stopped);

        try { CloseTransport(); }
        finally { ResetSession(); }
    }
}
