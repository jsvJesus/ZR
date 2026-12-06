using MySqlConnector;
using Server.Accounts;

namespace Server.Persistence.Repositories;

internal sealed record AuthorizedAccount(
    long Id,
    string Login,
    string Email,
    DateTime ExpiresAtUtc);

internal sealed class SessionRepository
{
    public const int SessionLifetimeSeconds = 1800;
    public const int TicketLifetimeSeconds = 60;

    public const string GameServerId = "game-01";

    private readonly DatabaseConnectionFactory _database;

    public SessionRepository(
        DatabaseConnectionFactory database)
    {
        ArgumentNullException.ThrowIfNull(database);

        _database = database;
    }

    public async Task<DateTime?> CreateSessionAsync(
        AccountCredentials credentials,
        byte[] tokenHash,
        CancellationToken cancellationToken)
    {
        await using MySqlConnection connection =
            await _database.OpenConnectionAsync(
                cancellationToken);

        await using MySqlTransaction transaction =
            await connection.BeginTransactionAsync(
                cancellationToken);

        await using MySqlCommand command =
            connection.CreateCommand();

        command.Transaction = transaction;

        command.CommandText = """
            UPDATE accounts
            SET last_login_at = UTC_TIMESTAMP(6)
            WHERE id = @accountId
                AND status = @activeStatus
                AND password_hash = @passwordHash;
            """;

        command.Parameters.AddWithValue(
            "@accountId",
            credentials.Id);

        command.Parameters.AddWithValue(
            "@activeStatus",
            (byte)AccountStatus.Active);

        command.Parameters.AddWithValue(
            "@passwordHash",
            credentials.PasswordHash);

        if (await command.ExecuteNonQueryAsync(
                cancellationToken) != 1)
        {
            return null;
        }

        string sessionId = Guid.NewGuid().ToString("D");

        command.Parameters.Clear();

        command.CommandText = """
            INSERT INTO account_sessions
            (
                id,
                account_id,
                token_hash,
                created_at,
                expires_at,
                last_activity_at
            )
            VALUES
            (
                @sessionId,
                @accountId,
                @tokenHash,
                UTC_TIMESTAMP(6),
                TIMESTAMPADD(
                    SECOND,
                    @lifetime,
                    UTC_TIMESTAMP(6)),
                UTC_TIMESTAMP(6)
            );
            """;

        command.Parameters.AddWithValue(
            "@sessionId",
            sessionId);

        command.Parameters.AddWithValue(
            "@accountId",
            credentials.Id);

        command.Parameters.AddWithValue(
            "@tokenHash",
            tokenHash);

        command.Parameters.AddWithValue(
            "@lifetime",
            SessionLifetimeSeconds);

        if (await command.ExecuteNonQueryAsync(
                cancellationToken) != 1)
        {
            throw new InvalidOperationException(
                "Account session could not be created.");
        }

        command.Parameters.Clear();

        command.CommandText = """
            SELECT expires_at
            FROM account_sessions
            WHERE id = @sessionId;
            """;

        command.Parameters.AddWithValue(
            "@sessionId",
            sessionId);

        DateTime expiresAt = ReadUtcDateTime(
            await command.ExecuteScalarAsync(
                cancellationToken));

        await transaction.CommitAsync(cancellationToken);

        return expiresAt;
    }

    public async Task<AuthorizedAccount?> FindAccountAsync(
        byte[] tokenHash,
        CancellationToken cancellationToken)
    {
        await using MySqlConnection connection =
            await _database.OpenConnectionAsync(
                cancellationToken);

        await using MySqlCommand command =
            connection.CreateCommand();

        command.CommandText = """
            SELECT
                a.id,
                a.login,
                a.email,
                s.expires_at
            FROM account_sessions AS s
            INNER JOIN accounts AS a
                ON a.id = s.account_id
            WHERE s.token_hash = @tokenHash
                AND s.revoked_at IS NULL
                AND s.expires_at > UTC_TIMESTAMP(6)
                AND a.status = @activeStatus
            LIMIT 1;
            """;

        command.Parameters.AddWithValue(
            "@tokenHash",
            tokenHash);

        command.Parameters.AddWithValue(
            "@activeStatus",
            (byte)AccountStatus.Active);

        await using MySqlDataReader reader =
            await command.ExecuteReaderAsync(
                cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return new AuthorizedAccount(
            reader.GetInt64(0),
            reader.GetString(1),
            reader.GetString(2),
            DateTime.SpecifyKind(
                reader.GetDateTime(3),
                DateTimeKind.Utc));
    }

    public async Task RevokeSessionAsync(
        byte[] tokenHash,
        CancellationToken cancellationToken)
    {
        await using MySqlConnection connection =
            await _database.OpenConnectionAsync(
                cancellationToken);

        await using MySqlCommand command =
            connection.CreateCommand();

        command.CommandText = """
            UPDATE account_sessions
            SET revoked_at = UTC_TIMESTAMP(6)
            WHERE token_hash = @tokenHash
                AND revoked_at IS NULL;
            """;

        command.Parameters.AddWithValue(
            "@tokenHash",
            tokenHash);

        await command.ExecuteNonQueryAsync(
            cancellationToken);
    }

    public async Task<DateTime?> CreateGameTicketAsync(
        byte[] sessionTokenHash,
        byte[] ticketTokenHash,
        CancellationToken cancellationToken)
    {
        await using MySqlConnection connection =
            await _database.OpenConnectionAsync(
                cancellationToken);

        await using MySqlCommand command =
            connection.CreateCommand();

        string ticketId = Guid.NewGuid().ToString("D");

        command.CommandText = """
            INSERT INTO game_tickets
            (
                id,
                account_id,
                session_id,
                token_hash,
                target_server,
                created_at,
                expires_at
            )
            SELECT
                @ticketId,
                s.account_id,
                s.id,
                @ticketTokenHash,
                @targetServer,
                UTC_TIMESTAMP(6),
                LEAST(
                    s.expires_at,
                    TIMESTAMPADD(
                        SECOND,
                        @lifetime,
                        UTC_TIMESTAMP(6)))
            FROM account_sessions AS s
            INNER JOIN accounts AS a
                ON a.id = s.account_id
            WHERE s.token_hash = @sessionTokenHash
                AND s.revoked_at IS NULL
                AND s.expires_at > UTC_TIMESTAMP(6)
                AND a.status = @activeStatus;
            """;

        command.Parameters.AddWithValue(
            "@ticketId",
            ticketId);

        command.Parameters.AddWithValue(
            "@ticketTokenHash",
            ticketTokenHash);

        command.Parameters.AddWithValue(
            "@sessionTokenHash",
            sessionTokenHash);

        command.Parameters.AddWithValue(
            "@targetServer",
            GameServerId);

        command.Parameters.AddWithValue(
            "@lifetime",
            TicketLifetimeSeconds);

        command.Parameters.AddWithValue(
            "@activeStatus",
            (byte)AccountStatus.Active);

        if (await command.ExecuteNonQueryAsync(
                cancellationToken) != 1)
        {
            return null;
        }

        command.Parameters.Clear();

        command.CommandText = """
            SELECT expires_at
            FROM game_tickets
            WHERE id = @ticketId;
            """;

        command.Parameters.AddWithValue(
            "@ticketId",
            ticketId);

        return ReadUtcDateTime(
            await command.ExecuteScalarAsync(
                cancellationToken));
    }

    private static DateTime ReadUtcDateTime(
        object? value)
    {
        if (value is not DateTime dateTime)
        {
            throw new InvalidOperationException(
                "Database returned an invalid expiration time.");
        }

        return DateTime.SpecifyKind(
            dateTime,
            DateTimeKind.Utc);
    }
}
