using MySqlConnector;
using Server.Configuration;

namespace Server.Persistence;

internal sealed class DatabaseConnectionFactory : IAsyncDisposable
{
    private readonly MySqlDataSource _dataSource;
    private readonly string _schemaConnectionString;

    public DatabaseConnectionFactory(
        DatabaseSettings settings,
        bool migrationMode = false)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (!settings.Enabled)
        {
            throw new InvalidOperationException(
                "Database connection is disabled.");
        }

        string variableName = migrationMode
            ? settings.MigrationConnectionStringEnvironmentVariable
            : settings.ConnectionStringEnvironmentVariable;

        string? connectionString =
            Environment.GetEnvironmentVariable(variableName);

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Environment variable '{variableName}' is not configured.");
        }

        MySqlConnectionStringBuilder builder;

        try
        {
            builder = new MySqlConnectionStringBuilder(
                connectionString);
        }
        catch (ArgumentException)
        {
            throw new InvalidOperationException(
                "Database connection string is invalid.");
        }
        catch (FormatException)
        {
            throw new InvalidOperationException(
                "Database connection string has an invalid format.");
        }

        if (!string.Equals(
                builder.Server,
                settings.Host,
                StringComparison.OrdinalIgnoreCase) ||
            builder.Port != (uint)settings.Port ||
            !string.Equals(
                builder.Database,
                settings.DatabaseName,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Database connection string does not match server configuration.");
        }

        if (string.IsNullOrWhiteSpace(builder.UserID) ||
            string.IsNullOrWhiteSpace(builder.Password))
        {
            throw new InvalidOperationException(
                "Database credentials are not configured.");
        }

        if (string.Equals(
                builder.UserID,
                "root",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "The server cannot use the database root account.");
        }

        bool isMigrationUser = string.Equals(
            builder.UserID,
            "game_migrator",
            StringComparison.OrdinalIgnoreCase);

        if (migrationMode != isMigrationUser)
        {
            throw new InvalidOperationException(
                "Invalid database account for the selected execution mode.");
        }

        builder.GuidFormat = MySqlGuidFormat.None;
        builder.Pooling = !migrationMode;
        builder.ConnectionReset = true;

        builder.MinimumPoolSize = settings.MinimumPoolSize;
        builder.MaximumPoolSize = settings.MaximumPoolSize;

        builder.ConnectionTimeout =
            settings.ConnectionTimeoutSeconds;

        builder.DefaultCommandTimeout =
            settings.CommandTimeoutSeconds;

        builder.ConnectionIdleTimeout =
            settings.ConnectionIdleTimeoutSeconds;

        builder.PersistSecurityInfo = false;
        builder.AllowLoadLocalInfile = false;
        builder.AllowPublicKeyRetrieval = false;

        _dataSource = new MySqlDataSourceBuilder(
            builder.ConnectionString).Build();

        builder.Pooling = false;

        _schemaConnectionString = builder.ConnectionString;
    }

    public ValueTask<MySqlConnection> OpenConnectionAsync(
        CancellationToken cancellationToken = default)
    {
        return _dataSource.OpenConnectionAsync(
            cancellationToken);
    }

    public async Task<MySqlConnection> OpenSchemaConnectionAsync(
        CancellationToken cancellationToken)
    {
        MySqlConnection connection = new(
            _schemaConnectionString);

        try
        {
            await connection.OpenAsync(cancellationToken);

            return connection;
        }
        catch
        {
            await connection.DisposeAsync();

            throw;
        }
    }

    public async Task VerifyConnectionAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await using MySqlConnection connection =
                await OpenConnectionAsync(cancellationToken);

            await using MySqlCommand command =
                connection.CreateCommand();

            command.CommandText = "SELECT 1;";

            object? result = await command.ExecuteScalarAsync(
                cancellationToken);

            if (result is null ||
                Convert.ToInt32(result) != 1)
            {
                throw new InvalidOperationException(
                    "Database verification returned an unexpected result.");
            }
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (MySqlException exception)
        {
            throw new InvalidOperationException(
                $"MariaDB connection verification failed. Error code: {exception.Number}.");
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                $"Database verification failed: {exception.GetType().Name}.");
        }
    }

    public ValueTask DisposeAsync()
    {
        return _dataSource.DisposeAsync();
    }
}
