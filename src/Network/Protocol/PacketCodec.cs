using MessagePack;
using Network.Messages;

namespace Network.Protocol;

public static class PacketCodec
{
    private static readonly MessagePackSerializerOptions Options =
        MessagePackSerializerOptions.Standard
            .WithSecurity(MessagePackSecurity.UntrustedData);

    public static byte[] Encode(ClientHello message)
    {
        return EncodePacket(
            PacketType.ClientHello,
            message);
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
