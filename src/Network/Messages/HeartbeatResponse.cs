using MessagePack;

namespace Network.Messages
{
    [MessagePackObject]
    public sealed class HeartbeatResponse
    {
        [Key(0)]
        public uint Sequence { get; set; }

        [Key(1)]
        public AccountAccess? Access { get; set; }
    }
}
