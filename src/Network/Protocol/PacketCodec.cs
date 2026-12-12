using MessagePack;
using Network.Messages;

namespace Network.Protocol;

public static class PacketCodec
{
    private static readonly MessagePackSerializerOptions Options =
        MessagePackSerializerOptions.Standard
            .WithSecurity(MessagePackSecurity.UntrustedData);

    public static byte[] Encode(ClientAuthenticate message) => EncodePacket(PacketType.ClientAuthenticate, message);
    public static byte[] Encode(SessionAccepted message) => EncodePacket(PacketType.SessionAccepted, message);
    public static byte[] Encode(ChatRequest message) => EncodePacket(PacketType.ChatRequest, message);
    public static byte[] Encode(ChatMessage message) => EncodePacket(PacketType.ChatMessage, message);
    public static byte[] Encode(LobbyStatus message) => EncodePacket(PacketType.LobbyStatus, message);
    public static byte[] Encode(CharacterProfileRequest message) => EncodePacket(PacketType.CharacterProfileRequest, message);
    public static byte[] Encode(CharacterCreateRequest message) => EncodePacket(PacketType.CharacterCreateRequest, message);
    public static byte[] Encode(CharacterProfileResult message) => EncodePacket(PacketType.CharacterProfileResult, message);

    public static ClientAuthenticate DecodeClientAuthenticate(ReadOnlyMemory<byte> packet) => DecodePacket<ClientAuthenticate>(packet, PacketType.ClientAuthenticate);
    public static SessionAccepted DecodeSessionAccepted(ReadOnlyMemory<byte> packet) => DecodePacket<SessionAccepted>(packet, PacketType.SessionAccepted);
    public static ChatRequest DecodeChatRequest(ReadOnlyMemory<byte> packet) => DecodePacket<ChatRequest>(packet, PacketType.ChatRequest);
    public static ChatMessage DecodeChatMessage(ReadOnlyMemory<byte> packet) => DecodePacket<ChatMessage>(packet, PacketType.ChatMessage);
    public static LobbyStatus DecodeLobbyStatus(ReadOnlyMemory<byte> packet) => DecodePacket<LobbyStatus>(packet, PacketType.LobbyStatus);
    public static CharacterProfileRequest DecodeCharacterProfileRequest(ReadOnlyMemory<byte> packet) => DecodePacket<CharacterProfileRequest>(packet, PacketType.CharacterProfileRequest);
    public static CharacterCreateRequest DecodeCharacterCreateRequest(ReadOnlyMemory<byte> packet) => DecodePacket<CharacterCreateRequest>(packet, PacketType.CharacterCreateRequest);
    public static CharacterProfileResult DecodeCharacterProfileResult(ReadOnlyMemory<byte> packet) => DecodePacket<CharacterProfileResult>(packet, PacketType.CharacterProfileResult);

    public static bool IsValidChatText(string? text) =>
        !string.IsNullOrWhiteSpace(text) && text.Length <= NetworkProtocol.MaxChatLength && !text.Any(char.IsControl);

    public static byte[] Encode(ClientHello message)
    {
        return EncodePacket(
            PacketType.ClientHello,
            message);
    }

    public static byte[] EncodeAppearanceUpdate(
        CharacterCreateRequest message)
    {
        return EncodePacket(
            PacketType.CharacterAppearanceUpdate,
            message);
    }

    public static CharacterCreateRequest DecodeAppearanceUpdate(
        ReadOnlyMemory<byte> packet)
    {
        return DecodePacket<CharacterCreateRequest>(
            packet,
            PacketType.CharacterAppearanceUpdate);
    }

    public static byte[] Encode(ServerHello message)
    {
        return EncodePacket(
            PacketType.ServerHello,
            message);
    }

    public static byte[] Encode(HeartbeatRequest message)
    {
        return EncodePacket(
            PacketType.HeartbeatRequest,
            message);
    }

    public static byte[] Encode(HeartbeatResponse message)
    {
        return EncodePacket(
            PacketType.HeartbeatResponse,
            message);
    }

    public static PacketType GetPacketType(
        ReadOnlySpan<byte> packet)
    {
        ValidatePacketSize(packet.Length);

        PacketType packetType = (PacketType)packet[0];

        if (!Enum.IsDefined(packetType) ||
            packetType == PacketType.None)
        {
            throw new InvalidDataException(
                $"Unknown packet type: {packet[0]}");
        }

        return packetType;
    }

    public static ClientHello DecodeClientHello(
        ReadOnlyMemory<byte> packet)
    {
        return DecodePacket<ClientHello>(
            packet,
            PacketType.ClientHello);
    }

    public static ServerHello DecodeServerHello(
        ReadOnlyMemory<byte> packet)
    {
        return DecodePacket<ServerHello>(
            packet,
            PacketType.ServerHello);
    }

    public static HeartbeatRequest DecodeHeartbeatRequest(
        ReadOnlyMemory<byte> packet)
    {
        return DecodePacket<HeartbeatRequest>(
            packet,
            PacketType.HeartbeatRequest);
    }

    public static HeartbeatResponse DecodeHeartbeatResponse(
        ReadOnlyMemory<byte> packet)
    {
        return DecodePacket<HeartbeatResponse>(
            packet,
            PacketType.HeartbeatResponse);
    }

    private static byte[] EncodePacket<T>(
        PacketType packetType,
        T message)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(message);

        byte[] payload = MessagePackSerializer.Serialize(
            message,
            Options);

        int packetLength = checked(
            payload.Length + 1);

        ValidatePacketSize(packetLength);

        byte[] packet = new byte[packetLength];

        packet[0] = (byte)packetType;

        payload.AsSpan().CopyTo(
            packet.AsSpan(1));

        return packet;
    }

    private static T DecodePacket<T>(
        ReadOnlyMemory<byte> packet,
        PacketType expectedType)
        where T : class
    {
        PacketType actualType =
            GetPacketType(packet.Span);

        if (actualType != expectedType)
        {
            throw new InvalidDataException(
                $"Expected {expectedType}, received {actualType}.");
        }

        MessagePackReader reader = new(
            packet[1..]);

        T? message = MessagePackSerializer.Deserialize<T>(
            ref reader,
            Options);

        if (message == null)
        {
            throw new InvalidDataException(
                "Packet payload is empty.");
        }

        if (!reader.End)
        {
            throw new InvalidDataException(
                "Packet contains trailing data.");
        }

        return message;
    }

    private static void ValidatePacketSize(int length)
    {
        if (length < 2 ||
            length > NetworkProtocol.MaxPacketSize)
        {
            throw new InvalidDataException(
                $"Invalid packet size: {length}");
        }
    }
}
