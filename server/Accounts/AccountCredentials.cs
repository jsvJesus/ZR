namespace Server.Accounts;

internal sealed class AccountCredentials
{
    public long Id { get; }

    public string PasswordHash { get; }

    public AccountStatus Status { get; }

    public AccountCredentials(
        long id,
        string passwordHash,
        AccountStatus status)
    {
        Id = id;
        PasswordHash = passwordHash;
        Status = status;
    }
}
