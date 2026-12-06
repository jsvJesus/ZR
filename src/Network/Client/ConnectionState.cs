namespace Network.Client;

public enum ConnectionState
{
    Idle,
    Connecting,
    Handshaking,
    Connected,
    WaitingToReconnect,
    Failed,
    Stopped
}
