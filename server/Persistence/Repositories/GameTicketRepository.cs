using MySqlConnector;
using Server.Accounts;

namespace Server.Persistence.Repositories;

internal sealed record GameIdentity(
    long AccountId,
    string AccountSessionId,
    string TicketId);

internal sealed partial class GameTicketRepository
{
    private readonly DatabaseConnectionFactory _database;

    public GameTicketRepository(
        DatabaseConnectionFactory database)
    {
        ArgumentNullException.ThrowIfNull(database);

        _database = database;
    }

    public async Task<GameIdentity?> ConsumeAsync(
        string ticketId,
        byte[] ticketHash,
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
            UPDATE game_tickets AS t
            INNER JOIN account_sessions AS s
                ON s.id = t.session_id
                AND s.account_id = t.account_id
            INNER JOIN accounts AS a
                ON a.id = t.account_id
            SET t.consumed_at = UTC_TIMESTAMP(6)
            WHERE t.id = @ticketId
                AND t.token_hash = @ticketHash
                AND t.target_server = @targetServer
                AND t.consumed_at IS NULL
                AND t.revoked_at IS NULL
                AND t.expires_at > UTC_TIMESTAMP(6)
                AND s.revoked_at IS NULL
                AND s.expires_at > UTC_TIMESTAMP(6)
                AND a.status = @activeStatus;
            """;

        command.Parameters.AddWithValue(
            "@ticketId",
            ticketId);

        command.Parameters.AddWithValue(
            "@ticketHash",
            ticketHash);

        command.Parameters.AddWithValue(
            "@targetServer",
            SessionRepository.GameServerId);

        command.Parameters.AddWithValue(
            "@activeStatus",
            (byte)AccountStatus.Active);

        int affectedRows =
            await command.ExecuteNonQueryAsync(
                cancellationToken);

        if (affectedRows != 1)
        {
            return null;
        }

        command.Parameters.Clear();

        command.CommandText = """
            SELECT
                account_id,
                session_id
            FROM game_tickets
            WHERE id = @ticketId;
            """;

        command.Parameters.AddWithValue(
            "@ticketId",
            ticketId);

        GameIdentity identity;

        await using (MySqlDataReader reader =
            await command.ExecuteReaderAsync(
                cancellationToken))
        {
            if (!await reader.ReadAsync(
                    cancellationToken))
            {
                throw new InvalidOperationException(
                    "Consumed game ticket was not found.");
            }

            identity = new GameIdentity(
                reader.GetInt64(0),
                reader.GetString(1),
                ticketId);
        }

        await transaction.CommitAsync(
            cancellationToken);

        return identity;
    }

    public async Task<bool> IsSessionValidAsync(
        GameIdentity identity,
        CancellationToken cancellationToken)
    {
        await using MySqlConnection connection =
            await _database.OpenConnectionAsync(
                cancellationToken);

        await using MySqlCommand command =
            connection.CreateCommand();

        command.CommandText = """
            SELECT 1
            FROM game_tickets AS t
            INNER JOIN account_sessions AS s
                ON s.id = t.session_id
                AND s.account_id = t.account_id
            INNER JOIN accounts AS a
                ON a.id = t.account_id
            WHERE t.id = @ticketId
                AND t.session_id = @sessionId
                AND t.account_id = @accountId
                AND t.target_server = @targetServer
                AND t.consumed_at IS NOT NULL
                AND t.revoked_at IS NULL
                AND s.revoked_at IS NULL
                AND s.expires_at > UTC_TIMESTAMP(6)
                AND a.status = @activeStatus
            LIMIT 1;
            """;

        command.Parameters.AddWithValue(
            "@ticketId",
            identity.TicketId);

        command.Parameters.AddWithValue(
            "@sessionId",
            identity.AccountSessionId);

        command.Parameters.AddWithValue(
            "@accountId",
            identity.AccountId);

        command.Parameters.AddWithValue(
            "@targetServer",
            SessionRepository.GameServerId);

        command.Parameters.AddWithValue(
            "@activeStatus",
            (byte)AccountStatus.Active);

        object? result =
            await command.ExecuteScalarAsync(
                cancellationToken);

        return result is not null &&
               result is not DBNull &&
               Convert.ToInt32(result) == 1;
    }
}
