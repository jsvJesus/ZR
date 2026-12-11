using System.Data;
using MySqlConnector;
using Server.Accounts;

namespace Server.Persistence.Repositories
{
    internal sealed record GameAuthenticationResult(
        GameIdentity? Identity,
        bool Duplicate,
        AccountEntitlements? Entitlements = null);

    internal sealed partial class GameTicketRepository
    {
        public const int LeaseLifetimeSeconds = 30;

        public async Task<bool> AcquireLeaseAsync(
            long accountId,
            string ownerId,
            CancellationToken cancellationToken)
        {
            if (accountId <= 0 ||
                !Guid.TryParseExact(ownerId, "D", out Guid owner) ||
                owner == Guid.Empty)
            {
                throw new ArgumentException(
                    "Invalid game lease identity.");
            }

            await using MySqlConnection connection =
                await _database.OpenConnectionAsync(
                    cancellationToken);

            await using MySqlTransaction transaction =
                await connection.BeginTransactionAsync(
                    IsolationLevel.ReadCommitted,
                    cancellationToken);

            if (!await LockAccountAsync(
                    connection,
                    transaction,
                    accountId,
                    cancellationToken))
            {
                return false;
            }

            string? activeOwner = await ReadActiveOwnerAsync(
                connection,
                transaction,
                accountId,
                cancellationToken);

            if (activeOwner is not null)
            {
                return false;
            }

            await using MySqlCommand command =
                connection.CreateCommand();

            command.Transaction = transaction;

            command.CommandText = """
                INSERT INTO account_game_leases
                (
                    account_id,
                    owner_id,
                    acquired_at,
                    expires_at
                )
                VALUES
                (
                    @accountId,
                    @ownerId,
                    UTC_TIMESTAMP(6),
                    TIMESTAMPADD(
                        SECOND,
                        @lifetime,
                        UTC_TIMESTAMP(6))
                )
                ON DUPLICATE KEY UPDATE
                    owner_id = VALUES(owner_id),
                    acquired_at = VALUES(acquired_at),
                    expires_at = VALUES(expires_at);
                """;

            command.Parameters.AddWithValue(
                "@accountId",
                accountId);

            command.Parameters.AddWithValue(
                "@ownerId",
                ownerId);

            command.Parameters.AddWithValue(
                "@lifetime",
                LeaseLifetimeSeconds);

            await command.ExecuteNonQueryAsync(
                cancellationToken);

            string? confirmedOwner =
                await ReadActiveOwnerAsync(
                    connection,
                    transaction,
                    accountId,
                    cancellationToken);

            if (!string.Equals(
                    confirmedOwner,
                    ownerId,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Game lease acquisition failed.");
            }

            await transaction.CommitAsync(
                cancellationToken);

            return true;
        }

        public async Task<bool> RenewLeaseAsync(
            long accountId,
            string ownerId,
            CancellationToken cancellationToken)
        {
            await using MySqlConnection connection =
                await _database.OpenConnectionAsync(
                    cancellationToken);

            await using MySqlCommand command =
                connection.CreateCommand();

            command.CommandText = """
                UPDATE account_game_leases
                SET expires_at = TIMESTAMPADD(
                    SECOND,
                    @lifetime,
                    UTC_TIMESTAMP(6))
                WHERE account_id = @accountId
                    AND owner_id = @ownerId
                    AND expires_at > UTC_TIMESTAMP(6);
                """;

            command.Parameters.AddWithValue(
                "@accountId",
                accountId);

            command.Parameters.AddWithValue(
                "@ownerId",
                ownerId);

            command.Parameters.AddWithValue(
                "@lifetime",
                LeaseLifetimeSeconds);

            return await command.ExecuteNonQueryAsync(
                cancellationToken) == 1;
        }

        public async Task<bool> ReleaseLeaseAsync(
            long accountId,
            string ownerId,
            CancellationToken cancellationToken)
        {
            await using MySqlConnection connection =
                await _database.OpenConnectionAsync(
                    cancellationToken);

            await using MySqlCommand command =
                connection.CreateCommand();

            command.CommandText = """
                DELETE FROM account_game_leases
                WHERE account_id = @accountId
                    AND owner_id = @ownerId;
                """;

            command.Parameters.AddWithValue(
                "@accountId",
                accountId);

            command.Parameters.AddWithValue(
                "@ownerId",
                ownerId);

            return await command.ExecuteNonQueryAsync(
                cancellationToken) == 1;
        }

        internal static async Task<bool> CanWriteAsync(
            MySqlConnection connection,
            MySqlTransaction transaction,
            long accountId,
            string? ownerId,
            CancellationToken cancellationToken)
        {
            if (!await LockAccountAsync(
                    connection,
                    transaction,
                    accountId,
                    cancellationToken))
            {
                return false;
            }

            string? activeOwner =
                await ReadActiveOwnerAsync(
                    connection,
                    transaction,
                    accountId,
                    cancellationToken);

            return ownerId is null
                ? activeOwner is null
                : string.Equals(
                    activeOwner,
                    ownerId,
                    StringComparison.Ordinal);
        }

        private static async Task<bool> LockAccountAsync(
            MySqlConnection connection,
            MySqlTransaction transaction,
            long accountId,
            CancellationToken cancellationToken)
        {
            await using MySqlCommand command =
                connection.CreateCommand();

            command.Transaction = transaction;

            command.CommandText = """
                SELECT status
                FROM accounts
                WHERE id = @accountId
                FOR UPDATE;
                """;

            command.Parameters.AddWithValue(
                "@accountId",
                accountId);

            object? result =
                await command.ExecuteScalarAsync(
                    cancellationToken);

            return result is not null &&
                result is not DBNull &&
                Convert.ToByte(result) ==
                    (byte)AccountStatus.Active;
        }

        private static async Task<string?> ReadActiveOwnerAsync(
            MySqlConnection connection,
            MySqlTransaction transaction,
            long accountId,
            CancellationToken cancellationToken)
        {
            await using MySqlCommand command =
                connection.CreateCommand();

            command.Transaction = transaction;

            command.CommandText = """
                SELECT owner_id
                FROM account_game_leases
                WHERE account_id = @accountId
                    AND expires_at > UTC_TIMESTAMP(6)
                FOR UPDATE;
                """;

            command.Parameters.AddWithValue(
                "@accountId",
                accountId);

            object? result =
                await command.ExecuteScalarAsync(
                    cancellationToken);

            return result is string owner
                ? owner
                : null;
        }
    }
}
