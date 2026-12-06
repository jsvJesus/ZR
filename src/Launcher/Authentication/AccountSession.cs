namespace Launcher.Authentication
{
    internal sealed record AccountSession(
        long AccountId,
        string Login,
        string Email,
        string AccessToken,
        DateTimeOffset ExpiresAtUtc)
    {
        public bool IsExpired =>
            DateTimeOffset.UtcNow >= ExpiresAtUtc;
    }
}
