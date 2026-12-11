using System.Globalization;
using MySqlConnector;
using Network.Accounts;
using Serilog;
using Server.Configuration;
using Server.Persistence;
using Server.Persistence.Migrations;

namespace Server.Diagnostics
{
    internal static class AccountAccessCommand
    {
        public static async Task<int> RunAsync(
            ServerSettings settings,
            string[] args,
            CancellationToken cancellationToken)
        {
            if (args.Length != 4 ||
                !long.TryParse(
                    args[0],
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out long accountId) ||
                accountId <= 0 ||
                !bool.TryParse(args[2], out bool betaTester))
            {
                throw new ArgumentException(
                    "Usage: Server --account-access <accountId> " +
                    "<player|moderator|admin> <true|false> " +
                    "<none|yyyy-MM-ddTHH:mm:ssZ>");
            }

            AccountRole role = args[1].ToLowerInvariant() switch
            {
                "player" => AccountRole.Player,
                "moderator" => AccountRole.Moderator,
                "admin" => AccountRole.Admin,

                _ => throw new ArgumentException(
                    "Invalid account role.")
            };

            DateTimeOffset? vipExpiresAt =
                ParseVipExpiration(args[3]);

            await using DatabaseConnectionFactory database =
                new(settings.Database, migrationMode: true);

            await MigrationRunner.VerifyAsync(
                database,
                cancellationToken);

            await using MySqlConnection connection =
                await database.OpenConnectionAsync(
                    cancellationToken);

            await using MySqlTransaction transaction =
                await connection.BeginTransactionAsync(
                    cancellationToken);

            await using MySqlCommand command =
                connection.CreateCommand();

            command.Transaction = transaction;

            command.CommandText = """
                SELECT id
                FROM accounts
                WHERE id = @accountId
                FOR UPDATE;
                """;

            command.Parameters.AddWithValue(
                "@accountId",
                accountId);

            object? account =
                await command.ExecuteScalarAsync(
                    cancellationToken);

            if (account is null || account is DBNull)
            {
                throw new InvalidOperationException(
                    "Account was not found.");
            }

            command.Parameters.AddWithValue(
                "@role",
                (byte)role);

            command.Parameters.AddWithValue(
                "@betaTester",
                betaTester ? 1 : 0);

            command.Parameters.AddWithValue(
                "@vipExpiresAt",
                (object?)vipExpiresAt?.UtcDateTime
                    ?? DBNull.Value);

            command.Parameters.AddWithValue(
                "@operatorName",
                Environment.UserName);

            command.CommandText = """
                INSERT INTO account_access_audit
                (
                    account_id,
                    previous_role,
                    new_role,
                    previous_beta_tester,
                    new_beta_tester,
                    previous_vip_expires_at,
                    new_vip_expires_at,
                    operator_name,
                    changed_at
                )
                SELECT
                    a.id,
                    COALESCE(p.role, 0),
                    @role,
                    COALESCE(p.beta_tester, 0),
                    @betaTester,
                    p.vip_expires_at,
                    @vipExpiresAt,
                    LEFT(
                        CONCAT(USER(), ' / ', @operatorName),
                        256
                    ),
                    UTC_TIMESTAMP(6)
                FROM accounts AS a
                LEFT JOIN account_access AS p
                    ON p.account_id = a.id
                WHERE a.id = @accountId;
                """;

            int auditRows =
                await command.ExecuteNonQueryAsync(
                    cancellationToken);

            if (auditRows != 1)
            {
                throw new InvalidOperationException(
                    "Account access audit was not recorded.");
            }

            command.CommandText = """
                INSERT INTO account_access
                (
                    account_id,
                    role,
                    beta_tester,
                    vip_expires_at,
                    updated_at
                )
                VALUES
                (
                    @accountId,
                    @role,
                    @betaTester,
                    @vipExpiresAt,
                    UTC_TIMESTAMP(6)
                )
                ON DUPLICATE KEY UPDATE
                    role = VALUES(role),
                    beta_tester = VALUES(beta_tester),
                    vip_expires_at = VALUES(vip_expires_at),
                    updated_at = VALUES(updated_at);
                """;

            await command.ExecuteNonQueryAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            Log.Information(
                "Account access updated. " +
                "Account: {AccountId}, " +
                "Role: {Role}, " +
                "BetaTester: {BetaTester}, " +
                "VIP expiration UTC: {VipExpiresAt}",
                accountId,
                role,
                betaTester,
                vipExpiresAt);

            return 0;
        }

        private static DateTimeOffset? ParseVipExpiration(
            string value)
        {
            if (string.Equals(
                    value,
                    "none",
                    StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (!DateTimeOffset.TryParseExact(
                    value,
                    "yyyy-MM-dd'T'HH:mm:ss'Z'",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal |
                    DateTimeStyles.AdjustToUniversal,
                    out DateTimeOffset expiration) ||
                expiration.ToUnixTimeSeconds() <= 0)
            {
                throw new ArgumentException(
                    "Invalid VIP expiration. " +
                    "Use UTC format yyyy-MM-ddTHH:mm:ssZ or none.");
            }

            return expiration;
        }
    }
}
