using System.Globalization;
using System.Text.Json;
using Serilog;
using Server.Characters;
using Server.Configuration;
using Server.Persistence;
using Server.Persistence.Migrations;
using Server.Persistence.Repositories;
using ZoneReborn.Bootstrap;

namespace Server.Diagnostics
{
    internal static class CharacterPersistenceProbe
    {
        private const string TestCharacterName =
            "PresistenceTest";

        private static readonly CharacterPosition TestPosition =
            new(
                MapId: "persistence_test",
                X: 125.5,
                Y: 14.25,
                Z: -84.75,
                Yaw: 180.0);

        private static readonly CharacterProgressState TestProgress =
            new(
                Level: 2,
                Experience: 1250,
                Reputation: "PersistenceTest");

        private static readonly CharacterWorldState TestState =
            new(
                Position: TestPosition,
                IsAlive: false,
                StatsVersion:
                    CharacterWorldState.CurrentStatsVersion,
                StatsData:
                    """{"persistence_test":true}""");

        public static async Task<int> RunAsync(
            string[] args,
            CancellationToken cancellationToken)
        {
            if (args.Length != 3 ||
                args[1] is not ("write" or "verify" or "reset") ||
                !long.TryParse(
                    args[2],
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out long accountId) ||
                accountId <= 0)
            {
                throw new ArgumentException(
                    "Usage: Server --persistence-test " +
                    "<write|verify|reset> <accountId>");
            }

            string mode = args[1];

            string configurationPath =
                ApplicationLayout.ConfigurationFile(
                    "server.json");

            ServerSettings settings =
                ServerSettings.Load(
                    configurationPath);

            if (!settings.Database.Enabled)
            {
                throw new InvalidOperationException(
                    "Persistence testing requires MariaDB.");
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

            CharacterPersistenceSnapshot snapshot =
                await LoadTestCharacterAsync(
                    repository,
                    accountId,
                    cancellationToken);

            Log.Information(
                "Persistence test character: {CharacterId}, revision: {Revision}",
                snapshot.CharacterId,
                snapshot.Revision);

            switch (mode)
            {
                case "write":
                {
                    await WriteAsync(
                        repository,
                        snapshot,
                        cancellationToken);

                    break;
                }

                case "verify":
                {
                    VerifySnapshot(snapshot);

                    break;
                }

                case "reset":
                {
                    await ResetAsync(
                        repository,
                        snapshot,
                        cancellationToken);

                    break;
                }
            }

            Log.Information(
                "Character persistence test completed successfully");

            return 0;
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

            Log.Information(
                "Persistence character loaded: " +
                "AccountId={AccountId}, " +
                "CharacterId={CharacterId}, " +
                "Name='{Name}', " +
                "ExpectedName='{ExpectedName}', " +
                "NameLength={NameLength}",
                snapshot.AccountId,
                snapshot.CharacterId,
                snapshot.Profile.Name,
                TestCharacterName,
                snapshot.Profile.Name.Length);

            if (!string.Equals(
                    snapshot.Profile.Name,
                    TestCharacterName,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Persistence testing requires character " +
                    $"'{TestCharacterName}', but loaded " +
                    $"'{snapshot.Profile.Name}' " +
                    $"from account {snapshot.AccountId}.");
            }

            return snapshot;
        }

        private static async Task WriteAsync(
            CharacterRepository repository,
            CharacterPersistenceSnapshot snapshot,
            CancellationToken cancellationToken)
        {
            long? rejectedRevision =
                await repository.SavePersistenceAsync(
                    snapshot.AccountId == long.MaxValue
                        ? 1
                        : snapshot.AccountId + 1,
                    snapshot.CharacterId,
                    snapshot.Revision,
                    TestState,
                    TestProgress,
                    cancellationToken,
                    leaseOwnerId: null);

            Require(
                rejectedRevision is null,
                "Character ownership validation failed.");

            Log.Information(
                "[PASS] Character ownership validation");

            bool invalidStateRejected = false;

            try
            {
                await repository.SavePersistenceAsync(
                    snapshot.AccountId,
                    snapshot.CharacterId,
                    snapshot.Revision,
                    TestState with
                    {
                        StatsData = "[]"
                    },
                    TestProgress,
                    cancellationToken,
                    leaseOwnerId: null);
            }
            catch (InvalidDataException)
            {
                invalidStateRejected = true;
            }

            Require(
                invalidStateRejected,
                "Invalid character state was accepted.");

            Log.Information(
                "[PASS] Invalid character state rejected");

            long? savedRevision =
                await repository.SavePersistenceAsync(
                    snapshot.AccountId,
                    snapshot.CharacterId,
                    snapshot.Revision,
                    TestState,
                    TestProgress,
                    cancellationToken,
                    leaseOwnerId: null);

            Require(
                savedRevision == snapshot.Revision + 1,
                "Character revision was not incremented.");

            Log.Information(
                "[PASS] Character state saved, revision: {Revision}",
                savedRevision);

            long? staleRevision =
                await repository.SavePersistenceAsync(
                    snapshot.AccountId,
                    snapshot.CharacterId,
                    snapshot.Revision,
                    CharacterWorldState.CreateDefault(),
                    snapshot.Progress,
                    cancellationToken,
                    leaseOwnerId: null);

            Require(
                staleRevision is null,
                "Stale character revision was accepted.");

            Log.Information(
                "[PASS] Stale revision rejected");

            CharacterPersistenceSnapshot restored =
                await LoadTestCharacterAsync(
                    repository,
                    snapshot.AccountId,
                    cancellationToken);

            Require(
                restored.Revision == savedRevision,
                "Restored character revision does not match.");

            Require(
                restored.Profile.Credits ==
                    snapshot.Profile.Credits &&
                restored.Profile.Gold ==
                    snapshot.Profile.Gold &&
                restored.Profile.FactionId ==
                    snapshot.Profile.FactionId,
                "Unrelated character profile data was modified.");

            Log.Information(
                "[PASS] Wallet and faction remain unchanged");

            VerifySnapshot(restored);
        }

        private static void VerifySnapshot(
            CharacterPersistenceSnapshot snapshot)
        {
            Require(
                snapshot.State.Position == TestPosition,
                "Restored character position does not match.");

            Log.Information(
                "[PASS] Character map and position restored");

            Require(
                snapshot.State.IsAlive == TestState.IsAlive,
                "Restored character life state does not match.");

            Log.Information(
                "[PASS] Character life state restored");

            Require(
                snapshot.Progress == TestProgress,
                "Restored character progress does not match.");

            Log.Information(
                "[PASS] Character progress restored");

            Require(
                snapshot.State.StatsVersion ==
                    CharacterWorldState.CurrentStatsVersion,
                "Restored stats version does not match.");

            using JsonDocument document =
                JsonDocument.Parse(
                    snapshot.State.StatsData);

            Require(
                document.RootElement.TryGetProperty(
                    "persistence_test",
                    out JsonElement marker) &&
                marker.ValueKind == JsonValueKind.True,
                "Restored stats data does not match.");

            Log.Information(
                "[PASS] Character stats restored");

            Log.Information(
                "Character: {Name}, revision: {Revision}, saved at: {SavedAtUtc}",
                snapshot.Profile.Name,
                snapshot.Revision,
                snapshot.SavedAtUtc);
        }

        private static async Task ResetAsync(
            CharacterRepository repository,
            CharacterPersistenceSnapshot snapshot,
            CancellationToken cancellationToken)
        {
            long? revision =
                await repository.SavePersistenceAsync(
                    snapshot.AccountId,
                    snapshot.CharacterId,
                    snapshot.Revision,
                    CharacterWorldState.CreateDefault(),
                    new CharacterProgressState(
                        Level: 1,
                        Experience: 0,
                        Reputation: string.Empty),
                    cancellationToken,
                    leaseOwnerId: null);

            Require(
                revision == snapshot.Revision + 1,
                "Unable to reset test character.");

            CharacterPersistenceSnapshot restored =
                await LoadTestCharacterAsync(
                    repository,
                    snapshot.AccountId,
                    cancellationToken);

            Require(
                restored.Revision == revision &&
                restored.State.Position is null &&
                restored.State.IsAlive &&
                restored.Progress ==
                    new CharacterProgressState(
                        1,
                        0,
                        string.Empty) &&
                restored.State.StatsVersion ==
                    CharacterWorldState.CurrentStatsVersion,
                "Test character reset validation failed.");

            using JsonDocument document =
                JsonDocument.Parse(
                    restored.State.StatsData);

            Require(
                !document.RootElement
                    .EnumerateObject()
                    .Any(),
                "Test character stats were not reset.");

            Log.Information(
                "[PASS] Test character reset, revision: {Revision}",
                revision);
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
    }
}
