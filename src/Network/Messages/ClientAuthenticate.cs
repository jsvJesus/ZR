using MessagePack;

namespace Network.Messages;

[MessagePackObject]
public sealed class ClientAuthenticate
{
    [Key(0)] public byte[] Proof { get; set; } = [];
}
