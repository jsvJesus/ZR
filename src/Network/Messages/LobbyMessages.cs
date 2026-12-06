using MessagePack;

namespace Network.Messages;

[MessagePackObject]
public sealed class ChatRequest
{
    [Key(0)] public string Text { get; set; } = string.Empty;
}

[MessagePackObject]
public sealed class ChatMessage
{
    [Key(0)] public string SessionId { get; set; } = string.Empty;
    [Key(1)] public string DisplayName { get; set; } = string.Empty;
    [Key(2)] public string Text { get; set; } = string.Empty;
}

[MessagePackObject]
public sealed class LobbyStatus
{
    [Key(0)] public int ConnectedSessions { get; set; }
}
