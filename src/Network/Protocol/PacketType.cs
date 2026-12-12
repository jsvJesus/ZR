namespace Network.Protocol;

public enum PacketType : byte
{
    None = 0,
    ClientHello = 1,
    ServerHello = 2,
    HeartbeatRequest = 3,
    HeartbeatResponse = 4,
    ClientAuthenticate = 5,
    SessionAccepted = 6,
    ChatRequest = 7,
    ChatMessage = 8,
    LobbyStatus = 9,
    CharacterProfileRequest = 10,
    CharacterCreateRequest = 11,
    CharacterProfileResult = 12,
    CharacterAppearanceUpdate = 13
}
