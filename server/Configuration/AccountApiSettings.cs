namespace Server.Configuration;

internal sealed class AccountApiSettings
{
    public bool Enabled { get; init; }

    public int Port { get; init; } = 27443;
}
