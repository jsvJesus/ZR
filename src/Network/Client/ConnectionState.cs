namespace Network.Client;

public enum ConnectionState
{
    Idle,
    Connecting,
    Handshaking,
    Authenticating,
    Connected,
    WaitingToReconnect,
    Failed,
    Stopped
}
