using Network.Accounts;
using Network.Messages;

namespace Server.Accounts
{
    internal sealed record AccountEntitlements(
        AccountRole Role,
        bool IsBetaTester,
        DateTimeOffset? VipExpiresAt)
    {
        public bool IsVipActive(DateTimeOffset utcNow)
        {
            return VipExpiresAt is { } expiresAt &&
                   expiresAt > utcNow;
        }

        public AccountAccess ToNetwork()
        {
            return new AccountAccess
            {
                Role = Role,

                IsBetaTester = IsBetaTester,

                VipExpiresAtUnixSeconds =
                    VipExpiresAt?.ToUnixTimeSeconds() ?? 0,

                ServerUnixSeconds =
                    DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };
        }
    }
}
