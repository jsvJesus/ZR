namespace Network.Protocol;

public enum PacketType : byte
{
    None = 0,
    ClientHello = 1,
    ServerHello = 2,
    HeartbeatRequest = 3,
    HeartbeatResponse = 4
}
