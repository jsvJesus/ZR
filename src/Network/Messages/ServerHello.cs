using MessagePack;

namespace Network.Messages;

[MessagePackObject]
public sealed class ServerHello
{
    [Key(0)]
    public int ProtocolVersion { get; set; }

    [Key(1)]
    public string SessionId { get; set; } = string.Empty;

    [Key(2)]
    public int TickRate { get; set; }

    [Key(3)]
    public string CatalogVersion { get; set; } = string.Empty;

    [Key(4)]
    public string PublicManifestSha256 { get; set; } = string.Empty;

    [Key(5)]
    public byte[] Nonce { get; set; } = [];

    [Key(6)]
    public bool IsolatedDevelopment { get; set; }

    [Key(7)]
    public byte[] Proof { get; set; } = [];

    [Key(8)]
    public byte[] EphemeralPublicKey { get; set; } = [];
}
