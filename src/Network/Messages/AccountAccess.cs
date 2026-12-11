using MessagePack;
using Network.Accounts;

namespace Network.Messages
{
    [MessagePackObject]
    public sealed class AccountAccess
    {
        [Key(0)]
        public AccountRole Role { get; set; }

        [Key(1)]
        public bool IsBetaTester { get; set; }

        [Key(2)]
        public long VipExpiresAtUnixSeconds { get; set; }

        [Key(3)]
        public long ServerUnixSeconds { get; set; }

        public bool IsValid()
        {
            return Enum.IsDefined(Role) &&
                   ServerUnixSeconds > 0 &&
                   ServerUnixSeconds <= 253402300799L &&
                   VipExpiresAtUnixSeconds >= 0 &&
                   VipExpiresAtUnixSeconds <= 253402300799L;
        }
    }
}
