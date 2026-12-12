using System.Data;
using System.Text;
using MySqlConnector;
using Network.Characters;
using Network.Messages;
using Server.Accounts;
using Server.Characters;

namespace Server.Persistence.Repositories
{
    internal sealed partial class CharacterRepository
    {
        private readonly DatabaseConnectionFactory _database;

        public CharacterRepository(
            DatabaseConnectionFactory database)
        {
            ArgumentNullException.ThrowIfNull(database);

            _database = database;
        }

        public async Task<ServerPlayerProfile?> FindAsync(
            long accountId,
            CancellationToken cancellationToken)
        {
            CharacterPersistenceSnapshot? snapshot =
                await LoadPersistenceAsync(
                    accountId,
                    cancellationToken);

            return snapshot?.Profile;
        }

        private static async Task<ServerPlayerProfile?> ReadProfileAsync(
            MySqlConnection connection,
            MySqlTransaction transaction,
            long accountId,
            CancellationToken cancellationToken)
        {
            await using MySqlCommand command =
                connection.CreateCommand();

            command.Transaction = transaction;

            command.CommandText = """
                SELECT
                    c.id,
                    c.name,
                    c.revision,
                    p.faction,
                    p.reputation,
                    p.level_number,
                    p.experience,
                    w.credits,
                    w.gold,
                    a.torso_type,
                    a.legs_type,
                    a.boots_type,
                    a.torso_color,
                    a.legs_color,
                    a.boots_color,
                    a.hair_type,
                    a.beard_type,
                    a.mustache_type,
                    a.hair_color,
                    a.face_shape,
                    a.skin_color,
                    a.eye_color,
                    p.faction_prestige,
                    p.faction_reputation
                FROM characters AS c
                LEFT JOIN character_progress AS p
                    ON p.character_id = c.id
                LEFT JOIN character_wallets AS w
                    ON w.character_id = c.id
                LEFT JOIN character_starter_appearance AS a
                    ON a.character_id = c.id
                WHERE c.account_id = @accountId
                ORDER BY c.id
                LIMIT 1;
                """;

            command.Parameters.AddWithValue(
                "@accountId",
                accountId);

            ServerPlayerProfile profile;

            await using (MySqlDataReader reader =
                await command.ExecuteReaderAsync(cancellationToken))
            {
                if (!await reader.ReadAsync(cancellationToken))
                {
                    return null;
                }

                for (int index = 0; index < reader.FieldCount; index++)
                {
                    if (reader.IsDBNull(index))
                    {
                        throw new InvalidDataException(
                            "Character profile data is incomplete.");
                    }
                }

                profile = new ServerPlayerProfile(
                    Id: reader.GetInt64(0),
                    AccountId: accountId,
                    Name: reader.GetString(1),
                    Revision: reader.GetInt64(2),
                    FactionId: reader.GetString(3),
                    Reputation: reader.GetString(4),
                    Level: reader.GetInt32(5),
                    Experience: reader.GetInt64(6),
                    Credits: reader.GetInt64(7),
                    Gold: reader.GetInt64(8),
                    TorsoType: reader.GetInt32(9),
                    LegsType: reader.GetInt32(10),
                    BootsType: reader.GetInt32(11),
                    TorsoColor: reader.GetString(12),
                    LegsColor: reader.GetString(13),
                    BootsColor: reader.GetString(14),
                    OwnedSkinIds: [],
                    SelectedSkinIds: [])
                {
                    HairType = reader.GetInt32(15),
                    BeardType = reader.GetInt32(16),
                    MustacheType = reader.GetInt32(17),
                    HairColor = reader.GetString(18),

                    FaceShape = reader.GetString(19),
                    SkinColor = reader.GetString(20),
                    EyeColor = reader.GetString(21),

                    FactionPrestige = reader.GetInt64(22),
                    FactionReputation = reader.GetInt32(23)
                };

                if (!CharacterFaceRules.IsValid(
                        profile.HairType,
                        profile.BeardType,
                        profile.MustacheType,
                        profile.HairColor))
                {
                    throw new InvalidDataException(
                        "Character face appearance is invalid.");
                }

                if (!CharacterFaceDetailsRules.IsValid(
                        profile.FaceShape,
                        profile.SkinColor,
                        profile.EyeColor))
                {
                    throw new InvalidDataException(
                        "Character face details are invalid.");
                }

                if (CharacterCreationRules.FindFaction(
                        profile.FactionId) is null ||
                    !FactionProgressRules.IsValid(
                        profile.FactionPrestige,
                        profile.FactionReputation))
                {
                    throw new InvalidDataException(
                        "Character faction progression is invalid.");
                }
            }

            int[] ownedSkinIds = await ReadSkinIdsAsync(
                connection,
                transaction,
                profile.Id,
                selected: false,
                cancellationToken: cancellationToken);

            int[] selectedSkinIds = await ReadSkinIdsAsync(
                connection,
                transaction,
                profile.Id,
                selected: true,
                cancellationToken: cancellationToken);

            HashSet<int> ownedSkins = ownedSkinIds.ToHashSet();

            if (ownedSkinIds.Contains(0) ||
                selectedSkinIds.Any(id => !ownedSkins.Contains(id)))
            {
                throw new InvalidDataException(
                    "Character appearance ownership is invalid.");
            }

            return profile with
            {
                OwnedSkinIds = Array.AsReadOnly(ownedSkinIds),
                SelectedSkinIds = Array.AsReadOnly(selectedSkinIds)
            };
        }

        private static async Task<int[]> ReadSkinIdsAsync(
            MySqlConnection connection,
            MySqlTransaction transaction,
            long characterId,
            bool selected,
            CancellationToken cancellationToken)
        {
            await using MySqlCommand command =
                connection.CreateCommand();

            command.Transaction = transaction;

            command.CommandText = selected
                ? """
                  SELECT skin_id
                  FROM character_appearance
                  WHERE character_id = @characterId
                  ORDER BY selection_index;
                  """
                : """
                  SELECT skin_id
                  FROM character_cosmetics
                  WHERE character_id = @characterId
                  ORDER BY skin_id;
                  """;

            command.Parameters.AddWithValue(
                "@characterId",
                characterId);

            List<int> skinIds = [];

            await using MySqlDataReader reader =
                await command.ExecuteReaderAsync(
                    cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                skinIds.Add(reader.GetInt32(0));
            }

            return skinIds.ToArray();
        }

        public async Task<CharacterProfileResult> CreateAsync(
            long accountId,
            CharacterCreateRequest request,
            CancellationToken cancellationToken,
            string leaseOwnerId)
        {
            if (!CharacterCreationRules.TryValidateCreation(
                    request,
                    out string errorCode))
            {
                return Failure(
                    request.RequestId,
                    errorCode);
            }

            string name =
                CharacterCreationRules.NormalizeName(
                    request.Name);

            byte[] nameKey = Encoding.UTF8.GetBytes(
                name.ToUpperInvariant());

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
                SELECT status
                FROM accounts
                WHERE id = @accountId
                FOR UPDATE;
                """;

            command.Parameters.AddWithValue(
                "@accountId",
                accountId);

            object? status = await command.ExecuteScalarAsync(
                cancellationToken);

            if (status is null ||
                status is DBNull ||
                Convert.ToByte(status) != (byte)AccountStatus.Active)
            {
                return Failure(
                    request.RequestId,
                    "unavailable");
            }

            if (!await GameTicketRepository.CanWriteAsync(
                    connection,
                    transaction,
                    accountId,
                    leaseOwnerId,
                    cancellationToken))
            {
                return Failure(
                    request.RequestId,
                    "unavailable");
            }

            command.CommandText = """
                SELECT id
                FROM characters
                WHERE account_id = @accountId
                LIMIT 1
                FOR UPDATE;
                """;

            if (await command.ExecuteScalarAsync(
                    cancellationToken) is not null)
            {
                return Failure(
                    request.RequestId,
                    "character_exists");
            }

            command.CommandText = """
                INSERT INTO characters
                (
                    account_id,
                    name,
                    name_key,
                    created_at,
                    updated_at,
                    last_login_at
                )
                VALUES
                (
                    @accountId,
                    @name,
                    @nameKey,
                    UTC_TIMESTAMP(6),
                    UTC_TIMESTAMP(6),
                    UTC_TIMESTAMP(6)
                );
                """;

            command.Parameters.AddWithValue(
                "@name",
                name);

            command.Parameters.AddWithValue(
                "@nameKey",
                nameKey);

            try
            {
                await command.ExecuteNonQueryAsync(
                    cancellationToken);
            }
            catch (MySqlException exception)
                when (exception.Number == 1062)
            {
                return Failure(
                    request.RequestId,
                    "name_taken");
            }

            long characterId = command.LastInsertedId;

            command.Parameters.Clear();

            command.Parameters.AddWithValue(
                "@characterId",
                characterId);

            command.Parameters.AddWithValue(
                "@faction",
                request.FactionId);

            command.CommandText = """
                INSERT INTO character_progress
                (
                    character_id,
                    faction
                )
                VALUES
                (
                    @characterId,
                    @faction
                );
                """;

            await command.ExecuteNonQueryAsync(
                cancellationToken);

            command.Parameters.Clear();

            command.Parameters.AddWithValue(
                "@characterId",
                characterId);

            command.CommandText = """
                INSERT INTO character_wallets
                (
                    character_id
                )
                VALUES
                (
                    @characterId
                );
                """;

            await command.ExecuteNonQueryAsync(
                cancellationToken);

            command.CommandText = """
                INSERT INTO character_states
                (
                    character_id,
                    stats_data,
                    saved_at
                )
                VALUES
                (
                    @characterId,
                    '{}',
                    UTC_TIMESTAMP(6)
                );
                """;

            await command.ExecuteNonQueryAsync(
                cancellationToken);

            command.CommandText = """
                INSERT INTO character_starter_appearance
                (
                    character_id,
                    torso_type,
                    legs_type,
                    boots_type,
                    torso_color,
                    legs_color,
                    boots_color,
                    hair_type,
                    beard_type,
                    mustache_type,
                    hair_color,
                    face_shape,
                    skin_color,
                    eye_color
                )
                VALUES
                (
                    @characterId,
                    @torsoType,
                    @legsType,
                    @bootsType,
                    @torsoColor,
                    @legsColor,
                    @bootsColor,
                    @hairType,
                    @beardType,
                    @mustacheType,
                    @hairColor,
                    @faceShape,
                    @skinColor,
                    @eyeColor
                );
                """;

            command.Parameters.AddWithValue(
                "@torsoType",
                request.TorsoType);

            command.Parameters.AddWithValue(
                "@legsType",
                request.LegsType);

            command.Parameters.AddWithValue(
                "@bootsType",
                request.BootsType);

            command.Parameters.AddWithValue(
                "@torsoColor",
                request.TorsoColor);

            command.Parameters.AddWithValue(
                "@legsColor",
                request.LegsColor);

            command.Parameters.AddWithValue(
                "@bootsColor",
                request.BootsColor);

            command.Parameters.AddWithValue(
                "@hairType",
                request.HairType);

            command.Parameters.AddWithValue(
                "@beardType",
                request.BeardType);

            command.Parameters.AddWithValue(
                "@mustacheType",
                request.MustacheType);

            command.Parameters.AddWithValue(
                "@hairColor",
                request.HairColor);

            command.Parameters.AddWithValue(
                "@faceShape",
                request.FaceShape);

            command.Parameters.AddWithValue(
                "@skinColor",
                request.SkinColor);

            command.Parameters.AddWithValue(
                "@eyeColor",
                request.EyeColor);

            await command.ExecuteNonQueryAsync(
                cancellationToken);

            ServerPlayerProfile profile =
                await ReadProfileAsync(
                    connection,
                    transaction,
                    accountId,
                    cancellationToken)
                ?? throw new InvalidDataException(
                    "Created character profile was not found.");

            await transaction.CommitAsync(
                cancellationToken);

            return new CharacterProfileResult
            {
                RequestId = request.RequestId,
                Success = true,
                Character = profile.ToNetwork()
            };
        }

        internal static CharacterProfileResult Failure(
            int requestId,
            string errorCode)
        {
            return new CharacterProfileResult
            {
                RequestId = requestId,
                Success = false,
                ErrorCode = errorCode
            };
        }
    }
}
