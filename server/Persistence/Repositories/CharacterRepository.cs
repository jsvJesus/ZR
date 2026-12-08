using System.Text;
using MySqlConnector;
using Network.Characters;
using Network.Messages;
using Server.Accounts;

namespace Server.Persistence.Repositories;

internal sealed class CharacterRepository
{
    private readonly DatabaseConnectionFactory _database;

    public CharacterRepository(DatabaseConnectionFactory database)
    {
        ArgumentNullException.ThrowIfNull(database);
        _database = database;
    }

    public async Task<CharacterProfile?> FindAsync(long accountId, CancellationToken cancellationToken)
    {
        await using MySqlConnection connection = await _database.OpenConnectionAsync(cancellationToken);
        await using MySqlCommand command = connection.CreateCommand();
        // Keep legacy accounts with several characters readable; creation only permits the first.
        command.CommandText = """
            SELECT c.id, c.name, p.faction,
                a.torso_type, a.legs_type, a.boots_type,
                a.torso_color, a.legs_color, a.boots_color,
                p.level_number, p.experience, w.credits, w.gold
            FROM characters AS c
            LEFT JOIN character_progress AS p ON p.character_id = c.id
            LEFT JOIN character_wallets AS w ON w.character_id = c.id
            LEFT JOIN character_starter_appearance AS a ON a.character_id = c.id
            WHERE c.account_id = @accountId
            ORDER BY c.id
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("@accountId", accountId);
        await using MySqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        // Incomplete legacy data must not look like an empty roster or silently get invented attire.
        for (int index = 0; index < 13; index++)
            if (reader.IsDBNull(index)) throw new InvalidOperationException("Character profile data is incomplete.");

        return new CharacterProfile
        {
            Id = reader.GetInt64(0), Name = reader.GetString(1), FactionId = reader.GetString(2),
            TorsoType = reader.GetInt32(3), LegsType = reader.GetInt32(4), BootsType = reader.GetInt32(5),
            TorsoColor = reader.GetString(6), LegsColor = reader.GetString(7), BootsColor = reader.GetString(8),
            Level = reader.GetInt32(9), Experience = reader.GetInt64(10),
            Credits = reader.GetInt64(11), Gold = reader.GetInt64(12)
        };
    }

    public async Task<CharacterProfileResult> CreateAsync(long accountId, CharacterCreateRequest request,
        CancellationToken cancellationToken)
    {
        if (!CharacterCreationRules.TryValidate(request, out string errorCode)) return Failure(request.RequestId, errorCode);
        string name = CharacterCreationRules.NormalizeName(request.Name);
        byte[] nameKey = Encoding.UTF8.GetBytes(name.ToUpperInvariant());

        await using MySqlConnection connection = await _database.OpenConnectionAsync(cancellationToken);
        await using MySqlTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using MySqlCommand command = connection.CreateCommand();
        command.Transaction = transaction;

        // Serialize character creation for this account across peers and server processes.
        command.CommandText = "SELECT status FROM accounts WHERE id = @accountId FOR UPDATE;";
        command.Parameters.AddWithValue("@accountId", accountId);
        object? status = await command.ExecuteScalarAsync(cancellationToken);
        if (status is null || status is DBNull || Convert.ToByte(status) != (byte)AccountStatus.Active)
            return Failure(request.RequestId, "unavailable");

        command.CommandText = "SELECT id FROM characters WHERE account_id = @accountId LIMIT 1 FOR UPDATE;";
        if (await command.ExecuteScalarAsync(cancellationToken) is not null)
            return Failure(request.RequestId, "character_exists");

        command.CommandText = """
            INSERT INTO characters (account_id, name, name_key, created_at, updated_at, last_login_at)
            VALUES (@accountId, @name, @nameKey, UTC_TIMESTAMP(6), UTC_TIMESTAMP(6), UTC_TIMESTAMP(6));
            """;
        command.Parameters.AddWithValue("@name", name);
        command.Parameters.AddWithValue("@nameKey", nameKey);
        try { await command.ExecuteNonQueryAsync(cancellationToken); }
        catch (MySqlException exception) when (exception.Number == 1062)
        {
            return Failure(request.RequestId, "name_taken");
        }

        long characterId = command.LastInsertedId;
        command.Parameters.Clear();
        command.Parameters.AddWithValue("@characterId", characterId);
        command.Parameters.AddWithValue("@faction", request.FactionId);
        command.CommandText = "INSERT INTO character_progress (character_id, faction) VALUES (@characterId, @faction);";
        await command.ExecuteNonQueryAsync(cancellationToken);

        command.Parameters.Clear();
        command.Parameters.AddWithValue("@characterId", characterId);
        command.CommandText = "INSERT INTO character_wallets (character_id) VALUES (@characterId);";
        await command.ExecuteNonQueryAsync(cancellationToken);

        command.CommandText = """
            INSERT INTO character_states (character_id, stats_data, saved_at)
            VALUES (@characterId, '{}', UTC_TIMESTAMP(6));
            """;
        await command.ExecuteNonQueryAsync(cancellationToken);

        command.CommandText = """
            INSERT INTO character_starter_appearance
                (character_id, torso_type, legs_type, boots_type, torso_color, legs_color, boots_color)
            VALUES (@characterId, @torsoType, @legsType, @bootsType, @torsoColor, @legsColor, @bootsColor);
            """;
        command.Parameters.AddWithValue("@torsoType", request.TorsoType);
        command.Parameters.AddWithValue("@legsType", request.LegsType);
        command.Parameters.AddWithValue("@bootsType", request.BootsType);
        command.Parameters.AddWithValue("@torsoColor", request.TorsoColor);
        command.Parameters.AddWithValue("@legsColor", request.LegsColor);
        command.Parameters.AddWithValue("@bootsColor", request.BootsColor);
        await command.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new CharacterProfileResult
        {
            RequestId = request.RequestId, Success = true,
            Character = new CharacterProfile
            {
                Id = characterId, Name = name, FactionId = request.FactionId,
                TorsoType = request.TorsoType, LegsType = request.LegsType, BootsType = request.BootsType,
                TorsoColor = request.TorsoColor, LegsColor = request.LegsColor, BootsColor = request.BootsColor,
                Level = 1, Experience = 0, Credits = 0, Gold = 0
            }
        };
    }

    internal static CharacterProfileResult Failure(int requestId, string errorCode) =>
        new() { RequestId = requestId, ErrorCode = errorCode };
}
