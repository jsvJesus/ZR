using MessagePack;

namespace Network.Messages;

[MessagePackObject]
public sealed class ClientHello
{
    [Key(0)]
    public int ProtocolVersion { get; set; }

    [Key(1)]
    public string CatalogVersion { get; set; } = string.Empty;

    [Key(2)]
    public string PublicManifestSha256 { get; set; } = string.Empty;

    [Key(3)]
    public byte[] Nonce { get; set; } = [];

    [Key(4)]
    public bool IsolatedDevelopment { get; set; }

    [Key(5)]
    public string TicketId { get; set; } = string.Empty;

    [Key(6)]
    public byte[] EphemeralPublicKey { get; set; } = [];
}
