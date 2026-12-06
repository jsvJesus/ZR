namespace Network.Protocol;

public static class NetworkProtocol
{
    public const int Version = 2;

    public const string ConnectionKey = "development-v2";

    public const int MaxPacketSize = 512;

    public const int ConnectionTimeoutMilliseconds = 10000;

    public const int HandshakeTimeoutMilliseconds = 5000;

    public const int PingIntervalMilliseconds = 1000;

    public const int HeartbeatIntervalMilliseconds = 2000;

    public const int HeartbeatTimeoutMilliseconds = 8000;

    public const int MaxPacketsPerSecond = 8;

    public const byte ReliableChannel = 0;

    public const byte SnapshotChannel = 1;

    public const byte ChannelCount = 2;
}
