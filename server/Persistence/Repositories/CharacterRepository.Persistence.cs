using System.Data;
using MySqlConnector;
using Server.Characters;

namespace Server.Persistence.Repositories
{
    internal sealed partial class CharacterRepository
    {
        public async Task<CharacterPersistenceSnapshot?>
            LoadPersistenceAsync(
                long accountId,
                CancellationToken cancellationToken)
        {
            if (accountId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(accountId));
            }

            await using MySqlConnection connection =
                await _database.OpenConnectionAsync(
                    cancellationToken);

            await using MySqlTransaction transaction =
                await connection.BeginTransactionAsync(
                    IsolationLevel.RepeatableRead,
                    cancellationToken);

            ServerPlayerProfile? profile =
                await ReadProfileAsync(
                    connection,
                    transaction,
                    accountId,
                    cancellationToken);

            if (profile is null)
            {
                await transaction.CommitAsync(
                    cancellationToken);

                return null;
            }

            CharacterPersistenceSnapshot snapshot =
                await ReadPersistenceStateAsync(
                    connection,
                    transaction,
                    profile,
                    cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            return snapshot;
        }

        private static async Task<CharacterPersistenceSnapshot>
            ReadPersistenceStateAsync(
                MySqlConnection connection,
                MySqlTransaction transaction,
                ServerPlayerProfile profile,
                CancellationToken cancellationToken)
        {
            await using MySqlCommand command =
                connection.CreateCommand();

            command.Transaction = transaction;

            command.CommandText = """
                SELECT
                    map_id,
                    position_x,
                    position_y,
                    position_z,
                    rotation_yaw,
                    is_alive,
                    stats_version,
                    stats_data,
                    saved_at
                FROM character_states
                WHERE character_id = @characterId;
                """;

            command.Parameters.AddWithValue(
                "@characterId",
                profile.Id);

            await using MySqlDataReader reader =
                await command.ExecuteReaderAsync(
                    cancellationToken);

            if (!await reader.ReadAsync(cancellationToken))
            {
                throw new InvalidDataException(
                    "Character persistence state was not found.");
            }

            CharacterPosition? position = null;

            if (!reader.IsDBNull(0))
            {
                for (int index = 1; index <= 4; index++)
                {
                    if (reader.IsDBNull(index))
                    {
                        throw new InvalidDataException(
                            "Character position is incomplete.");
                    }
                }

                position = new CharacterPosition(
                    MapId: reader.GetString(0),
                    X: reader.GetDouble(1),
                    Y: reader.GetDouble(2),
                    Z: reader.GetDouble(3),
                    Yaw: reader.GetDouble(4));
            }
            else
            {
                for (int index = 1; index <= 4; index++)
                {
                    if (!reader.IsDBNull(index))
                    {
                        throw new InvalidDataException(
                            "Character position has no map.");
                    }
                }
            }

            int alive = reader.GetInt32(5);

            if (alive is not (0 or 1))
            {
                throw new InvalidDataException(
                    "Invalid character life state.");
            }

            CharacterWorldState state = new(
                Position: position,
                IsAlive: alive == 1,
                StatsVersion: reader.GetInt32(6),
                StatsData: reader.GetString(7));

            state.Validate();

            CharacterProgressState
                .FromProfile(profile)
                .Validate();

            DateTime savedAtUtc =
                DateTime.SpecifyKind(
                    reader.GetDateTime(8),
                    DateTimeKind.Utc);

            return new CharacterPersistenceSnapshot(
                profile,
                state,
                savedAtUtc);
        }

        public async Task<long?> SavePersistenceAsync(
            long accountId,
            long characterId,
            long expectedRevision,
            CharacterWorldState state,
            CharacterProgressState progress,
            CancellationToken cancellationToken,
            string? leaseOwnerId)
        {
            if (accountId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(accountId));
            }

            if (characterId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(characterId));
            }

            if (expectedRevision < 0 ||
                expectedRevision == long.MaxValue)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(expectedRevision));
            }

            ArgumentNullException.ThrowIfNull(state);
            ArgumentNullException.ThrowIfNull(progress);

            state.Validate();
            progress.Validate();

            long nextRevision =
                checked(expectedRevision + 1);

            await using MySqlConnection connection =
                await _database.OpenConnectionAsync(
                    cancellationToken);

            await using MySqlTransaction transaction =
                await connection.BeginTransactionAsync(
                    IsolationLevel.ReadCommitted,
                    cancellationToken);

            bool ownershipValid =
                await GameTicketRepository.CanWriteAsync(
                    connection,
                    transaction,
                    accountId,
                    leaseOwnerId,
                    cancellationToken);

            if (!ownershipValid)
            {
                await transaction.RollbackAsync(
                    cancellationToken);

                return null;
            }

            await using MySqlCommand command =
                connection.CreateCommand();

            command.Transaction = transaction;

            command.CommandText = """
                UPDATE characters
                SET
                    revision = revision + 1,
                    updated_at = UTC_TIMESTAMP(6)
                WHERE id = @characterId
                    AND account_id = @accountId
                    AND revision = @expectedRevision;
                """;

            command.Parameters.AddWithValue(
                "@characterId",
                characterId);

            command.Parameters.AddWithValue(
                "@accountId",
                accountId);

            command.Parameters.AddWithValue(
                "@expectedRevision",
                expectedRevision);

            int affectedRows =
                await command.ExecuteNonQueryAsync(
                    cancellationToken);

            if (affectedRows != 1)
            {
                await transaction.RollbackAsync(
                    cancellationToken);

                return null;
            }

            command.Parameters.Clear();

            command.Parameters.AddWithValue(
                "@characterId",
                characterId);

            command.CommandText = """
                SELECT p.character_id
                FROM character_progress AS p
                INNER JOIN character_states AS s
                    ON s.character_id = p.character_id
                WHERE p.character_id = @characterId
                FOR UPDATE;
                """;

            object? existingState =
                await command.ExecuteScalarAsync(
                    cancellationToken);

            if (existingState is null ||
                existingState is DBNull)
            {
                throw new InvalidDataException(
                    "Character persistence data is incomplete.");
            }

            await UpdateProgressAsync(
                connection,
                transaction,
                characterId,
                progress,
                cancellationToken);

            await UpdateWorldStateAsync(
                connection,
                transaction,
                characterId,
                state,
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            return nextRevision;
        }

        private static async Task UpdateProgressAsync(
            MySqlConnection connection,
            MySqlTransaction transaction,
            long characterId,
            CharacterProgressState progress,
            CancellationToken cancellationToken)
        {
            await using MySqlCommand command =
                connection.CreateCommand();

            command.Transaction = transaction;

            command.CommandText = """
                                  UPDATE character_progress
                                  SET
                                      level_number = @level,
                                      experience = @experience,
                                      reputation = @reputation,
                                      faction_prestige = @factionPrestige,
                                      faction_reputation = @factionReputation
                                  WHERE character_id = @characterId;
                                  """;

            command.Parameters.AddWithValue(
                "@characterId",
                characterId);

            command.Parameters.AddWithValue(
                "@level",
                progress.Level);

            command.Parameters.AddWithValue(
                "@experience",
                progress.Experience);

            command.Parameters.AddWithValue(
                "@reputation",
                progress.Reputation);

            command.Parameters.AddWithValue(
                "@factionPrestige",
                progress.FactionPrestige);

            command.Parameters.AddWithValue(
                "@factionReputation",
                progress.FactionReputation);

            await command.ExecuteNonQueryAsync(
                cancellationToken);
        }

        private static async Task UpdateWorldStateAsync(
            MySqlConnection connection,
            MySqlTransaction transaction,
            long characterId,
            CharacterWorldState state,
            CancellationToken cancellationToken)
        {
            await using MySqlCommand command =
                connection.CreateCommand();

            command.Transaction = transaction;

            command.CommandText = """
                UPDATE character_states
                SET
                    map_id = @mapId,
                    position_x = @positionX,
                    position_y = @positionY,
                    position_z = @positionZ,
                    rotation_yaw = @rotationYaw,
                    is_alive = @isAlive,
                    stats_version = @statsVersion,
                    stats_data = @statsData,
                    saved_at = UTC_TIMESTAMP(6)
                WHERE character_id = @characterId;
                """;

            CharacterPosition? position =
                state.Position;

            command.Parameters.AddWithValue(
                "@characterId",
                characterId);

            command.Parameters.AddWithValue(
                "@mapId",
                (object?)position?.MapId ?? DBNull.Value);

            command.Parameters.AddWithValue(
                "@positionX",
                (object?)position?.X ?? DBNull.Value);

            command.Parameters.AddWithValue(
                "@positionY",
                (object?)position?.Y ?? DBNull.Value);

            command.Parameters.AddWithValue(
                "@positionZ",
                (object?)position?.Z ?? DBNull.Value);

            command.Parameters.AddWithValue(
                "@rotationYaw",
                (object?)position?.Yaw ?? DBNull.Value);

            command.Parameters.AddWithValue(
                "@isAlive",
                state.IsAlive ? 1 : 0);

            command.Parameters.AddWithValue(
                "@statsVersion",
                state.StatsVersion);

            command.Parameters.AddWithValue(
                "@statsData",
                state.StatsData);

            await command.ExecuteNonQueryAsync(
                cancellationToken);
        }
    }
}
