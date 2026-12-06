namespace Server.Configuration;

internal sealed class DatabaseSettings
{
    public required bool Enabled { get; init; }
    public required string Host { get; init; }
    public required int Port { get; init; }
    public required string DatabaseName { get; init; }
    public required string ConnectionStringEnvironmentVariable { get; init; }

    public string MigrationConnectionStringEnvironmentVariable { get; init; } =
        "SERVER_DB_MIGRATION_CONNECTION_STRING";

    public uint MinimumPoolSize { get; init; } = 0;
    public uint MaximumPoolSize { get; init; } = 32;

    public uint ConnectionTimeoutSeconds { get; init; } = 10;
    public uint CommandTimeoutSeconds { get; init; } = 15;
    public uint ConnectionIdleTimeoutSeconds { get; init; } = 180;
}
