using MessagePack;

namespace Network.Messages;

[MessagePackObject]
public sealed class CharacterProfile
{
    [Key(0)] public long Id { get; set; }
    [Key(1)] public string Name { get; set; } = string.Empty;
    [Key(2)] public string FactionId { get; set; } = string.Empty;
    [Key(3)] public int TorsoType { get; set; }
    [Key(4)] public int LegsType { get; set; }
    [Key(5)] public int BootsType { get; set; }
    [Key(6)] public string TorsoColor { get; set; } = string.Empty;
    [Key(7)] public string LegsColor { get; set; } = string.Empty;
    [Key(8)] public string BootsColor { get; set; } = string.Empty;
    [Key(9)] public int Level { get; set; }
    [Key(10)] public long Experience { get; set; }
    [Key(11)] public long Credits { get; set; }
    [Key(12)] public long Gold { get; set; }
}

[MessagePackObject]
public sealed class CharacterCreateRequest
{
    [Key(0)] public int RequestId { get; set; }
    [Key(1)] public string Name { get; set; } = string.Empty;
    [Key(2)] public string FactionId { get; set; } = string.Empty;
    [Key(3)] public int TorsoType { get; set; }
    [Key(4)] public int LegsType { get; set; }
    [Key(5)] public int BootsType { get; set; }
    [Key(6)] public string TorsoColor { get; set; } = string.Empty;
    [Key(7)] public string LegsColor { get; set; } = string.Empty;
    [Key(8)] public string BootsColor { get; set; } = string.Empty;
}

[MessagePackObject]
public sealed class CharacterProfileRequest
{
    [Key(0)] public int RequestId { get; set; }
}

[MessagePackObject]
public sealed class CharacterProfileResult
{
    [Key(0)] public int RequestId { get; set; }
    [Key(1)] public bool Success { get; set; }
    [Key(2)] public string ErrorCode { get; set; } = string.Empty;
    [Key(3)] public CharacterProfile? Character { get; set; }
}
