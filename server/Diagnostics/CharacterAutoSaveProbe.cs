using System.Data;
using System.Globalization;
using MySqlConnector;
using Serilog;
using Server.Characters;
using Server.Configuration;
using Server.Persistence;
using Server.Persistence.Migrations;
using Server.Persistence.Repositories;
using ZoneReborn.Bootstrap;

namespace Server.Diagnostics
{
    internal static class CharacterAutoSaveProbe
    {
        private const string TestCharacterName =
            "PresistenceTest";

        public static async Task<int> RunAsync(
            string[] args,
            CancellationToken cancellationToken)
        {
            if (args.Length != 2 ||
                !long.TryParse(
                    args[1],
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out long accountId) ||
                accountId <= 0)
            {
                throw new ArgumentException(
                    "Usage: Server --autosave-test <accountId>");
            }

            ServerSettings settings =
                ServerSettings.Load(
                    ApplicationLayout.ConfigurationFile(
                        "server.json"));

            if (!settings.Database.Enabled)
            {
                throw new InvalidOperationException(
                    "Auto save testing requires MariaDB.");
            }

            await using DatabaseConnectionFactory database =
                new(settings.Database);

            await database.VerifyConnectionAsync(
                cancellationToken);

            await MigrationRunner.VerifyAsync(
                database,
                cancellationToken);

            CharacterRepository repository =
                new(database);

            GameTicketRepository leases =
                new(database);

            CharacterPersistenceSnapshot initial =
                await LoadTestCharacterAsync(
                    repository,
                    accountId,
                    cancellationToken);

            string ownerId =
                Guid.NewGuid().ToString("D");

            Require(
                await leases.AcquireLeaseAsync(
                    accountId,
                    ownerId,
                    cancellationToken),
                "Test account is already connected.");

            CharacterPersistenceSnapshot? original = null;

            try
            {
                original =
                    await LoadTestCharacterAsync(
                        repository,
                        accountId,
                        cancellationToken);

                Require(
                    original.CharacterId == initial.CharacterId,
                    "Test character identity changed.");

                await TestAutoSaveAsync(
                    repository,
                    leases,
                    original,
                    ownerId,
                    cancellationToken);

                await TestRollbackAsync(
                    database,
                    repository,
                    original.AccountId,
                    original.CharacterId,
                    ownerId,
                    cancellationToken);
            }
            finally
            {
                using CancellationTokenSource cleanup =
                    new(TimeSpan.FromSeconds(15));

                try
                {
                    if (original is not null)
                    {
                        await RestoreOriginalAsync(
                            repository,
                            original,
                            ownerId,
                            cleanup.Token);
                    }
                }
                finally
                {
                    await leases.ReleaseLeaseAsync(
                        accountId,
                        ownerId,
                        cleanup.Token);
                }
            }

            Log.Information(
                "Character auto save test completed successfully");

            return 0;
        }

        private static async Task TestAutoSaveAsync(
            CharacterRepository repository,
            GameTicketRepository leases,
            CharacterPersistenceSnapshot original,
            string ownerId,
            CancellationToken cancellationToken)
        {
            ProbeClock clock = new();

            CharacterSaveBuffer buffer =
                new(original, clock);

            CharacterWorldState firstState =
                original.State with
                {
                    StatsData = """{"autosave_probe":1}"""
                };

            CharacterWorldState secondState =
                original.State with
                {
                    StatsData = """{"autosave_probe":2}"""
                };

            CharacterWorldState criticalState =
                original.State with
                {
                    StatsData = """{"autosave_probe":3}"""
                };

            Require(
                !buffer.IsDirty &&
                buffer.StartAutoSave(
                    repository,
                    ownerId,
                    force: true) is null,
                "Unchanged character was scheduled for saving.");

            Log.Information(
                "[PASS] Clean character does not require saving");

            buffer.Stage(
                firstState,
                original.Progress);

            Require(
                buffer.IsDirty,
                "Character change was not detected.");

            clock.Advance(
                TimeSpan.FromSeconds(29));

            Require(
                !buffer.IsAutoSaveDue &&
                buffer.StartAutoSave(
                    repository,
                    ownerId) is null,
                "Auto save started too early.");

            Log.Information(
                "[PASS] Auto save interval respected");

            clock.Advance(
                TimeSpan.FromSeconds(1));

            Require(
                buffer.IsAutoSaveDue,
                "Auto save was not scheduled.");

            Task<long?> firstSave =
                buffer.StartAutoSave(
                    repository,
                    ownerId)
                ?? throw new InvalidOperationException(
                    "Auto save could not start.");

            buffer.Stage(
                secondState,
                original.Progress);

            Require(
                buffer.StartAutoSave(
                    repository,
                    ownerId,
                    force: true) is null,
                "Parallel character save was accepted.");

            await firstSave;

            Require(
                buffer.Complete() ==
                    CharacterSaveResult.Saved &&
                buffer.Profile.Revision ==
                    original.Revision + 1,
                "First character save was not confirmed.");

            Require(
                buffer.IsDirty &&
                buffer.State == secondState,
                "Changes made during saving were lost.");

            Log.Information(
                "[PASS] Auto save committed");

            Log.Information(
                "[PASS] Parallel save rejected");

            Log.Information(
                "[PASS] Changes during saving preserved");

            CharacterPersistenceSnapshot firstRestored =
                await LoadTestCharacterAsync(
                    repository,
                    original.AccountId,
                    cancellationToken);

            Require(
                firstRestored.State == firstState,
                "Incorrect first state stored in MariaDB.");

            Require(
                await leases.RenewLeaseAsync(
                    original.AccountId,
                    ownerId,
                    cancellationToken),
                "Test lease renewal failed.");

            Require(
                await buffer.FlushAsync(
                    repository,
                    ownerId),
                "Final save failed.");

            Require(
                !buffer.IsDirty &&
                buffer.Profile.Revision ==
                    original.Revision + 2,
                "Final save revision mismatch.");

            CharacterPersistenceSnapshot secondRestored =
                await LoadTestCharacterAsync(
                    repository,
                    original.AccountId,
                    cancellationToken);

            Require(
                secondRestored.State == secondState,
                "Final save state mismatch.");

            Log.Information(
                "[PASS] Final save committed");

            Task<long?> criticalSave =
                buffer.StartCriticalSave(
                    repository,
                    ownerId,
                    criticalState,
                    original.Progress);

            Require(
                buffer.IsCriticalPending &&
                buffer.State == secondState,
                "Critical change applied before commit.");

            await criticalSave;

            Require(
                buffer.Complete() ==
                    CharacterSaveResult.CriticalSaved &&
                buffer.State == criticalState &&
                buffer.Profile.Revision ==
                    original.Revision + 3,
                "Critical save was not confirmed.");

            Log.Information(
                "[PASS] Critical change applied after commit");

            string invalidOwner =
                Guid.NewGuid().ToString("D");

            Task<long?> invalidSave =
                buffer.StartCriticalSave(
                    repository,
                    invalidOwner,
                    firstState,
                    original.Progress);

            await invalidSave;

            Require(
                buffer.Complete() ==
                    CharacterSaveResult.Failed &&
                buffer.Failed &&
                buffer.State == criticalState,
                "Unauthorized critical save was accepted.");

            CharacterPersistenceSnapshot afterFailure =
                await LoadTestCharacterAsync(
                    repository,
                    original.AccountId,
                    cancellationToken);

            Require(
                afterFailure.State == criticalState &&
                afterFailure.Revision ==
                    original.Revision + 3,
                "Failed save modified persisted character.");

            Log.Information(
                "[PASS] Failed critical save rejected");
        }

        private static async Task TestRollbackAsync(
            DatabaseConnectionFactory database,
            CharacterRepository repository,
            long accountId,
            long characterId,
            string ownerId,
            CancellationToken cancellationToken)
        {
            CharacterPersistenceSnapshot before =
                await LoadTestCharacterAsync(
                    repository,
                    accountId,
                    cancellationToken);

            await using (MySqlConnection connection =
                await database.OpenConnectionAsync(
                    cancellationToken))
            {
                await using MySqlTransaction transaction =
                    await connection.BeginTransactionAsync(
                        IsolationLevel.ReadCommitted,
                        cancellationToken);

                Require(
                    await GameTicketRepository.CanWriteAsync(
                        connection,
                        transaction,
                        accountId,
                        ownerId,
                        cancellationToken),
                    "Rollback test ownership failed.");

                await using MySqlCommand command =
                    connection.CreateCommand();

                command.Transaction = transaction;

                command.CommandText = """
                    UPDATE characters
                    SET revision = revision + 1
                    WHERE id = @characterId
                        AND account_id = @accountId
                        AND revision = @revision;
                    """;

                command.Parameters.AddWithValue(
                    "@characterId",
                    characterId);

                command.Parameters.AddWithValue(
                    "@accountId",
                    accountId);

                command.Parameters.AddWithValue(
                    "@revision",
                    before.Revision);

                Require(
                    await command.ExecuteNonQueryAsync(
                        cancellationToken) == 1,
                    "Rollback test could not update revision.");

                command.Parameters.Clear();

                command.Parameters.AddWithValue(
                    "@characterId",
                    characterId);

                command.CommandText = """
                    UPDATE character_progress
                    SET level_number = 0
                    WHERE character_id = @characterId;
                    """;

                bool rejected = false;

                try
                {
                    await command.ExecuteNonQueryAsync(
                        cancellationToken);
                }
                catch (MySqlException exception)
                    when (exception.Number == 4025)
                {
                    rejected = true;
                }

                await transaction.RollbackAsync(
                    cancellationToken);

                Require(
                    rejected,
                    "Invalid database level was not rejected.");
            }

            CharacterPersistenceSnapshot restored =
                await LoadTestCharacterAsync(
                    repository,
                    accountId,
                    cancellationToken);

            Require(
                restored.Revision == before.Revision &&
                restored.Progress == before.Progress &&
                restored.State == before.State,
                "Transaction rollback did not restore state.");

            Log.Information(
                "[PASS] Database transaction rollback");
        }

        private static async Task RestoreOriginalAsync(
            CharacterRepository repository,
            CharacterPersistenceSnapshot original,
            string ownerId,
            CancellationToken cancellationToken)
        {
            CharacterPersistenceSnapshot current =
                await LoadTestCharacterAsync(
                    repository,
                    original.AccountId,
                    cancellationToken);

            long? revision =
                await repository.SavePersistenceAsync(
                    original.AccountId,
                    original.CharacterId,
                    current.Revision,
                    original.State,
                    original.Progress,
                    cancellationToken,
                    ownerId);

            Require(
                revision == current.Revision + 1,
                "Unable to restore original test character state.");

            CharacterPersistenceSnapshot restored =
                await LoadTestCharacterAsync(
                    repository,
                    original.AccountId,
                    cancellationToken);

            Require(
                restored.State == original.State &&
                restored.Progress == original.Progress &&
                restored.Profile.Credits ==
                    original.Profile.Credits &&
                restored.Profile.Gold ==
                    original.Profile.Gold &&
                restored.Profile.FactionId ==
                    original.Profile.FactionId &&
                restored.Profile.OwnedSkinIds.SequenceEqual(
                    original.Profile.OwnedSkinIds) &&
                restored.Profile.SelectedSkinIds.SequenceEqual(
                    original.Profile.SelectedSkinIds),
                "Original character state was not restored.");

            Log.Information(
                "[PASS] Original test character data restored");
        }

        private static async Task<CharacterPersistenceSnapshot>
            LoadTestCharacterAsync(
                CharacterRepository repository,
                long accountId,
                CancellationToken cancellationToken)
        {
            CharacterPersistenceSnapshot snapshot =
                await repository.LoadPersistenceAsync(
                    accountId,
                    cancellationToken)
                ?? throw new InvalidOperationException(
                    "Test character was not found.");

            Require(
                string.Equals(
                    snapshot.Profile.Name,
                    TestCharacterName,
                    StringComparison.Ordinal),
                $"Auto save test requires character '{TestCharacterName}'.");

            return snapshot;
        }

        private static void Require(
            bool condition,
            string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(
                    message);
            }
        }

        private sealed class ProbeClock : TimeProvider
        {
            private long _timestamp;

            public override long TimestampFrequency =>
                TimeSpan.TicksPerSecond;

            public override long GetTimestamp()
            {
                return _timestamp;
            }

            public void Advance(TimeSpan duration)
            {
                _timestamp = checked(
                    _timestamp + duration.Ticks);
            }
        }
    }
}
