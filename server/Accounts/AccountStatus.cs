namespace Server.Accounts;

internal enum AccountStatus : byte
{
    Pending = 0,
    Active = 1,
    Blocked = 2,
    Disabled = 3
}
