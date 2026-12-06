namespace Network.Protocol;

public static class NetworkProtocol
{
    public const int Version = 1;

    public const string ConnectionKey = "development-v1";

    public const int MaxPacketSize = 512;

    public const int ConnectionTimeoutMilliseconds = 10000;

    public const int HandshakeTimeoutMilliseconds = 5000;

    public const int PingIntervalMilliseconds = 1000;

    public const byte ReliableChannel = 0;

    public const byte SnapshotChannel = 1;

    public const byte ChannelCount = 2;
}
