using MessagePack;

namespace Network.Messages
{
    [MessagePackObject]
    public sealed class SessionAccepted
    {
        [Key(0)]
        public string SessionId { get; set; } = string.Empty;

        [Key(1)]
        public string DisplayName { get; set; } = string.Empty;

        [Key(2)]
        public bool IsolatedDevelopment { get; set; }

        [Key(3)]
        public AccountAccess? Access { get; set; }
    }
}
