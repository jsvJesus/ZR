using System.Security.Cryptography;
using System.Text;
using MySqlConnector;
using Serilog;

namespace Server.Persistence.Migrations;

internal static class MigrationRunner
{
    private static readonly string[] MigrationNames =
    [
        "001_accounts.sql",
        "002_characters.sql",
        "003_inventory.sql",
        "004_starter_appearance.sql",
        "005_account_game_leases.sql",
        "006_account_access.sql",
        "007_character_face.sql",
        "008_character_face_details.sql",
        "009_faction_progress.sql"
    ];

    private const string CreateHistorySql = """
        CREATE TABLE IF NOT EXISTS schema_migrations
        (
            version INT NOT NULL,
            name VARCHAR(128) NOT NULL,
            checksum CHAR(64)
                CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
            started_at DATETIME(6) NOT NULL,
            completed_at DATETIME(6) NULL,

            PRIMARY KEY (version),

            CONSTRAINT chk_migration_version
                CHECK (version > 0)
        )
        ENGINE = InnoDB
        DEFAULT CHARSET = utf8mb4
        COLLATE = utf8mb4_unicode_ci;
        """;

    public static Task ApplyAsync(
        DatabaseConnectionFactory database,
        CancellationToken cancellationToken)
    {
        return RunAsync(
            database,
            true,
            cancellationToken);
    }

    public static Task VerifyAsync(
        DatabaseConnectionFactory database,
        CancellationToken cancellationToken)
    {
        return RunAsync(
            database,
            false,
            cancellationToken);
    }

    private static async Task RunAsync(
        DatabaseConnectionFactory database,
        bool apply,
        CancellationToken cancellationToken)
    {
        Migration[] migrations = LoadMigrations();

        try
        {
            await using MySqlConnection connection =
                await database.OpenSchemaConnectionAsync(
                    cancellationToken);

            await AcquireLockAsync(
                connection,
                cancellationToken);

            if (apply)
            {
                await ExecuteAsync(
                    connection,
                    "SET SESSION autocommit = 1;",
                    cancellationToken);

                await ExecuteAsync(
                    connection,
                    "SET SESSION foreign_key_checks = 1;",
                    cancellationToken);

                await ExecuteAsync(
                    connection,
                    "SET SESSION check_constraint_checks = 1;",
                    cancellationToken);

                await ExecuteAsync(
                    connection,
                    CreateHistorySql,
                    cancellationToken);
            }

            int appliedCount = await ReadHistoryAsync(
                connection,
                migrations,
                cancellationToken);

            if (!apply)
            {
                if (appliedCount != migrations.Length)
                {
                    throw new InvalidOperationException(
                        $"Database schema version {appliedCount} is incompatible. " +
                        $"Required version: {migrations.Length}. " +
                        "Run Server --migrate before starting the server.");
                }

                Log.Information(
                    "Database schema verified. Version: {Version}",
                    appliedCount);

                return;
            }

            for (int i = appliedCount; i < migrations.Length; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                await ApplyMigrationAsync(
                    connection,
                    migrations[i],
                    cancellationToken);
            }

            int verifiedCount = await ReadHistoryAsync(
                connection,
                migrations,
                cancellationToken);

            if (verifiedCount != migrations.Length)
            {
                throw new InvalidOperationException(
                    "Database schema migration verification failed.");
            }

            Log.Information(
                "Database migrations completed. Schema version: {Version}",
                verifiedCount);
        }
        catch (MySqlException exception)
        {
            string message = exception.Number == 1146
                ? "Database schema is missing. Check migrations before starting the server."
                : $"Database schema operation failed. MariaDB error: {exception.Number}.";

            throw new InvalidOperationException(
                message,
                exception);
        }
    }

    private static async Task AcquireLockAsync(
        MySqlConnection connection,
        CancellationToken cancellationToken)
    {
        string databaseHash = Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(
                    connection.Database.ToUpperInvariant())));

        string lockName = $"game-schema:{databaseHash[..40]}";

        await using MySqlCommand command =
            connection.CreateCommand();

        command.CommandText = "SELECT GET_LOCK(@name, 10);";
        command.CommandTimeout = 20;

        command.Parameters.AddWithValue(
            "@name",
            lockName);

        object? result = await command.ExecuteScalarAsync(
            cancellationToken);

        if (result is null ||
            result is DBNull ||
            Convert.ToInt32(result) != 1)
        {
            throw new InvalidOperationException(
                "Could not acquire database schema lock.");
        }
    }

    private static Migration[] LoadMigrations()
    {
        var assembly = typeof(MigrationRunner).Assembly;

        Migration[] migrations =
            new Migration[MigrationNames.Length];

        for (int i = 0; i < MigrationNames.Length; i++)
        {
            string name = MigrationNames[i];
            string resourceName = $"Server.Migrations.{name}";

            using Stream stream =
                assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException(
                    $"Migration resource '{resourceName}' was not found.");

            using StreamReader reader = new(
                stream,
                Encoding.UTF8);

            string sql = reader.ReadToEnd()
                .Replace("\r\n", "\n")
                .Replace('\r', '\n');

            if (string.IsNullOrWhiteSpace(sql))
            {
                throw new InvalidOperationException(
                    $"Migration '{name}' is empty.");
            }

            string checksum = Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(sql)));

            migrations[i] = new Migration(
                i + 1,
                name,
                sql,
                checksum);
        }

        return migrations;
    }

    private static async Task<int> ReadHistoryAsync(
        MySqlConnection connection,
        Migration[] migrations,
        CancellationToken cancellationToken)
    {
        await using MySqlCommand command =
            connection.CreateCommand();

        command.CommandText = """
            SELECT
                version,
                name,
                checksum,
                completed_at
            FROM schema_migrations
            ORDER BY version;
            """;

        await using MySqlDataReader reader =
            await command.ExecuteReaderAsync(
                cancellationToken);

        int count = 0;

        while (await reader.ReadAsync(cancellationToken))
        {
            int version = reader.GetInt32(0);
            string name = reader.GetString(1);
            string checksum = reader.GetString(2);

            if (count >= migrations.Length ||
                version != count + 1)
            {
                throw new InvalidOperationException(
                    $"Unknown or incompatible migration version: {version}.");
            }

            Migration expected = migrations[count];

            if (!string.Equals(
                    name,
                    expected.Name,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    checksum,
                    expected.Checksum,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Migration {version} checksum or name mismatch.");
            }

            if (reader.IsDBNull(3))
            {
                throw new InvalidOperationException(
                    $"Migration {version} is incomplete. " +
                    "Inspect the database or restore a verified backup.");
            }

            count++;
        }

        return count;
    }

    private static async Task ApplyMigrationAsync(
        MySqlConnection connection,
        Migration migration,
        CancellationToken cancellationToken)
    {
        Log.Information(
            "Applying migration {Version}: {Name}",
            migration.Version,
            migration.Name);

        await MarkStartedAsync(
            connection,
            migration,
            cancellationToken);

        string[] statements = migration.Sql.Split(
            "\n-- next\n",
            StringSplitOptions.TrimEntries |
            StringSplitOptions.RemoveEmptyEntries);

        foreach (string statement in statements)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await ExecuteAsync(
                connection,
                statement,
                cancellationToken);
        }

        await MarkCompletedAsync(
            connection,
            migration.Version,
            cancellationToken);

        Log.Information(
            "Migration {Version} applied successfully",
            migration.Version);
    }

    private static async Task MarkStartedAsync(
        MySqlConnection connection,
        Migration migration,
        CancellationToken cancellationToken)
    {
        await using MySqlCommand command =
            connection.CreateCommand();

        command.CommandText = """
            INSERT INTO schema_migrations
            (
                version,
                name,
                checksum,
                started_at,
                completed_at
            )
            VALUES
            (
                @version,
                @name,
                @checksum,
                UTC_TIMESTAMP(6),
                NULL
            );
            """;

        command.Parameters.AddWithValue(
            "@version",
            migration.Version);

        command.Parameters.AddWithValue(
            "@name",
            migration.Name);

        command.Parameters.AddWithValue(
            "@checksum",
            migration.Checksum);

        await command.ExecuteNonQueryAsync(
            cancellationToken);
    }

    private static async Task MarkCompletedAsync(
        MySqlConnection connection,
        int version,
        CancellationToken cancellationToken)
    {
        await using MySqlCommand command =
            connection.CreateCommand();

        command.CommandText = """
            UPDATE schema_migrations
            SET completed_at = UTC_TIMESTAMP(6)
            WHERE version = @version
                AND completed_at IS NULL;
            """;

        command.Parameters.AddWithValue(
            "@version",
            version);

        int affectedRows =
            await command.ExecuteNonQueryAsync(
                cancellationToken);

        if (affectedRows != 1)
        {
            throw new InvalidOperationException(
                $"Could not complete migration {version}.");
        }
    }

    private static async Task ExecuteAsync(
        MySqlConnection connection,
        string sql,
        CancellationToken cancellationToken)
    {
        await using MySqlCommand command =
            connection.CreateCommand();

        command.CommandText = sql;
        command.CommandTimeout = 120;

        await command.ExecuteNonQueryAsync(
            cancellationToken);
    }

    private sealed record Migration(
        int Version,
        string Name,
        string Sql,
        string Checksum);
}
