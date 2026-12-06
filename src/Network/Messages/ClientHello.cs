using MessagePack;

namespace Network.Messages;

[MessagePackObject]
public sealed class ClientHello
{
    [Key(0)]
    public int ProtocolVersion { get; set; }
}
