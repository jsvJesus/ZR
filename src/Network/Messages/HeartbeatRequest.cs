using MessagePack;

namespace Network.Messages;

[MessagePackObject]
public sealed class HeartbeatRequest
{
    [Key(0)]
    public uint Sequence { get; set; }
}
