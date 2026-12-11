using MySqlConnector;
using Network.Accounts;
using Server.Accounts;

namespace Server.Persistence.Repositories
{
    internal sealed partial class GameTicketRepository
    {
        public async Task<AccountEntitlements?> ReadAccountEntitlementsAsync(
            long accountId,
            CancellationToken cancellationToken)
        {
            if (accountId <= 0)
            {
                return null;
            }

            await using MySqlConnection connection =
                await _database.OpenConnectionAsync(
                    cancellationToken);

            await using MySqlCommand command =
                connection.CreateCommand();

            command.CommandText = """
                SELECT
                    COALESCE(p.role, 0),
                    COALESCE(p.beta_tester, 0),
                    p.vip_expires_at
                FROM accounts AS a
                LEFT JOIN account_access AS p
                    ON p.account_id = a.id
                WHERE a.id = @accountId
                    AND a.status = @activeStatus
                LIMIT 1;
                """;

            command.Parameters.AddWithValue(
                "@accountId",
                accountId);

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

            AccountRole role =
                (AccountRole)reader.GetByte(0);

            byte betaTester = reader.GetByte(1);

            if (!Enum.IsDefined(role) || betaTester > 1)
            {
                throw new InvalidDataException(
                    "Invalid account access data.");
            }

            DateTimeOffset? vipExpiresAt =
                reader.IsDBNull(2)
                    ? null
                    : new DateTimeOffset(
                        DateTime.SpecifyKind(
                            reader.GetDateTime(2),
                            DateTimeKind.Utc));

            if (vipExpiresAt is { } expiration &&
                expiration.ToUnixTimeSeconds() <= 0)
            {
                throw new InvalidDataException(
                    "Invalid VIP expiration.");
            }

            return new AccountEntitlements(
                role,
                betaTester == 1,
                vipExpiresAt);
        }
    }
}
