using System.Data;
using MySqlConnector;
using Network.Characters;
using Network.Messages;
using Server.Characters;

namespace Server.Persistence.Repositories
{
    internal sealed partial class CharacterRepository
    {
        public async Task<CharacterPersistenceSnapshot?>
            UpdateAppearanceAsync(
                long accountId,
                long characterId,
                CharacterCreateRequest request,
                string leaseOwnerId,
                CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (accountId <= 0 ||
                characterId <= 0 ||
                request.ExpectedRevision < 0 ||
                request.ExpectedRevision == long.MaxValue ||
                !CharacterCreationRules.TryValidate(
                    request,
                    out _))
            {
                return null;
            }

            await using MySqlConnection connection =
                await _database.OpenConnectionAsync(
                    cancellationToken);

            await using MySqlTransaction transaction =
                await connection.BeginTransactionAsync(
                    IsolationLevel.ReadCommitted,
                    cancellationToken);

            if (!await GameTicketRepository.CanWriteAsync(
                    connection,
                    transaction,
                    accountId,
                    leaseOwnerId,
                    cancellationToken))
            {
                return null;
            }

            ServerPlayerProfile? current =
                await ReadProfileAsync(
                    connection,
                    transaction,
                    accountId,
                    cancellationToken);

            if (current is null ||
                current.Id != characterId ||
                current.Revision != request.ExpectedRevision ||
                current.Name != request.Name ||
                current.FactionId != request.FactionId)
            {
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
                request.ExpectedRevision);

            int affectedRows =
                await command.ExecuteNonQueryAsync(
                    cancellationToken);

            if (affectedRows != 1)
            {
                return null;
            }

            command.Parameters.Clear();

            command.CommandText = """
                UPDATE character_starter_appearance
                SET
                    torso_type = @torsoType,
                    legs_type = @legsType,
                    boots_type = @bootsType,
                    torso_color = @torsoColor,
                    legs_color = @legsColor,
                    boots_color = @bootsColor,
                    hair_type = @hairType,
                    beard_type = @beardType,
                    mustache_type = @mustacheType,
                    hair_color = @hairColor,
                    face_shape = @faceShape,
                    skin_color = @skinColor,
                    eye_color = @eyeColor
                WHERE character_id = @characterId;
                """;

            command.Parameters.AddWithValue(
                "@characterId",
                characterId);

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

            ServerPlayerProfile updated =
                await ReadProfileAsync(
                    connection,
                    transaction,
                    accountId,
                    cancellationToken)
                ?? throw new InvalidDataException(
                    "Updated character was not found.");

            if (updated.Id != characterId ||
                updated.Revision != request.ExpectedRevision + 1)
            {
                throw new InvalidDataException(
                    "Invalid character appearance revision.");
            }

            CharacterPersistenceSnapshot snapshot =
                await ReadPersistenceStateAsync(
                    connection,
                    transaction,
                    updated,
                    cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            return snapshot;
        }
    }
}
