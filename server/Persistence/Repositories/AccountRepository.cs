using MySqlConnector;
using Server.Accounts;

namespace Server.Persistence.Repositories;

internal sealed class AccountRepository
{
    private readonly DatabaseConnectionFactory _database;

    public AccountRepository(
        DatabaseConnectionFactory database)
    {
        ArgumentNullException.ThrowIfNull(database);

        _database = database;
    }

    public async Task<bool> CreateAsync(
        string login,
        byte[] loginKey,
        string email,
        byte[] emailKey,
        string passwordHash,
        AccountStatus status,
        CancellationToken cancellationToken)
    {
        await using MySqlConnection connection =
            await _database.OpenConnectionAsync(
                cancellationToken);

        await using MySqlCommand command =
            connection.CreateCommand();

        command.CommandText = """
            INSERT INTO accounts
            (
                login,
                login_key,
                email,
                email_key,
                password_hash,
                status,
                created_at,
                updated_at
            )
            VALUES
            (
                @login,
                @loginKey,
                @email,
                @emailKey,
                @passwordHash,
                @status,
                UTC_TIMESTAMP(6),
                UTC_TIMESTAMP(6)
            );
            """;

        command.Parameters.AddWithValue(
            "@login",
            login);

        command.Parameters.AddWithValue(
            "@loginKey",
            loginKey);

        command.Parameters.AddWithValue(
            "@email",
            email);

        command.Parameters.AddWithValue(
            "@emailKey",
            emailKey);

        command.Parameters.AddWithValue(
            "@passwordHash",
            passwordHash);

        command.Parameters.AddWithValue(
            "@status",
            (byte)status);

        try
        {
            int affectedRows =
                await command.ExecuteNonQueryAsync(
                    cancellationToken);

            return affectedRows == 1;
        }
        catch (MySqlException exception)
            when (exception.Number == 1062)
        {
            return false;
        }
    }

    public async Task<AccountCredentials?> FindByLoginAsync(
        byte[] loginKey,
        CancellationToken cancellationToken)
    {
        await using MySqlConnection connection =
            await _database.OpenConnectionAsync(
                cancellationToken);

        await using MySqlCommand command =
            connection.CreateCommand();

        command.CommandText = """
            SELECT
                id,
                password_hash,
                status
            FROM accounts
            WHERE login_key = @loginKey
            LIMIT 1;
            """;

        command.Parameters.AddWithValue(
            "@loginKey",
            loginKey);

        await using MySqlDataReader reader =
            await command.ExecuteReaderAsync(
                cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return new AccountCredentials(
            reader.GetInt64(0),
            reader.GetString(1),
            (AccountStatus)reader.GetByte(2));
    }
}
