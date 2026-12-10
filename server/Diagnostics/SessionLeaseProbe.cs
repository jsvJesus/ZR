using System.Globalization;
using Serilog;
using Server.Characters;
using Server.Configuration;
using Server.Persistence;
using Server.Persistence.Migrations;
using Server.Persistence.Repositories;
using ZoneReborn.Bootstrap;

namespace Server.Diagnostics
{
    internal static class SessionLeaseProbe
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
                    "Usage: Server --lease-test <accountId>");
            }

            ServerSettings settings =
                ServerSettings.Load(
                    ApplicationLayout.ConfigurationFile(
                        "server.json"));

            if (!settings.Database.Enabled)
            {
                throw new InvalidOperationException(
                    "Session lease testing requires MariaDB.");
            }

            await using DatabaseConnectionFactory database =
                new(settings.Database);

            await database.VerifyConnectionAsync(
                cancellationToken);

            await MigrationRunner.VerifyAsync(
                database,
                cancellationToken);

            GameTicketRepository leases =
                new(database);

            CharacterRepository characters =
                new(database);

            CharacterPersistenceSnapshot snapshot =
                await characters.LoadPersistenceAsync(
                    accountId,
                    cancellationToken)
                ?? throw new InvalidOperationException(
                    "Test character was not found.");

            if (!string.Equals(
                    snapshot.Profile.Name,
                    TestCharacterName,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Session lease test requires character '{TestCharacterName}'.");
            }

            string firstOwner =
                Guid.NewGuid().ToString("D");

            string secondOwner =
                Guid.NewGuid().ToString("D");

            try
            {
                bool[] acquisitions = await Task.WhenAll(
                    leases.AcquireLeaseAsync(
                        accountId,
                        firstOwner,
                        cancellationToken),
                    leases.AcquireLeaseAsync(
                        accountId,
                        secondOwner,
                        cancellationToken));

                Require(
                    acquisitions.Count(value => value) == 1,
                    "Exactly one lease must be acquired.");

                string activeOwner = acquisitions[0]
                    ? firstOwner
                    : secondOwner;

                string rejectedOwner = acquisitions[0]
                    ? secondOwner
                    : firstOwner;

                Log.Information(
                    "[PASS] Concurrent account acquisition");

                Require(
                    await leases.RenewLeaseAsync(
                        accountId,
                        activeOwner,
                        cancellationToken),
                    "Active owner could not renew lease.");

                Log.Information(
                    "[PASS] Active lease renewal");

                Require(
                    !await leases.RenewLeaseAsync(
                        accountId,
                        rejectedOwner,
                        cancellationToken),
                    "Foreign owner renewed lease.");

                Log.Information(
                    "[PASS] Foreign lease renewal rejected");

                Require(
                    !await leases.ReleaseLeaseAsync(
                        accountId,
                        rejectedOwner,
                        cancellationToken),
                    "Foreign owner released lease.");

                Log.Information(
                    "[PASS] Foreign lease release rejected");

                long? offlineSave =
                    await characters.SavePersistenceAsync(
                        accountId,
                        snapshot.CharacterId,
                        snapshot.Revision,
                        snapshot.State,
                        snapshot.Progress,
                        cancellationToken,
                        leaseOwnerId: null);

                Require(
                    offlineSave is null,
                    "Offline save bypassed active lease.");

                Log.Information(
                    "[PASS] Offline save rejected while account is active");

                long? unauthorizedSave =
                    await characters.SavePersistenceAsync(
                        accountId,
                        snapshot.CharacterId,
                        snapshot.Revision,
                        snapshot.State,
                        snapshot.Progress,
                        cancellationToken,
                        rejectedOwner);

                Require(
                    unauthorizedSave is null,
                    "Unauthorized owner saved character.");

                Log.Information(
                    "[PASS] Unauthorized character save rejected");

                Require(
                    await leases.ReleaseLeaseAsync(
                        accountId,
                        activeOwner,
                        cancellationToken),
                    "Unable to release active lease.");

                Log.Information(
                    "[PASS] Active lease released");

                Require(
                    await leases.AcquireLeaseAsync(
                        accountId,
                        rejectedOwner,
                        cancellationToken),
                    "Unable to acquire released account.");

                Log.Information(
                    "[PASS] Account reacquired by new owner");

                Require(
                    !await leases.ReleaseLeaseAsync(
                        accountId,
                        activeOwner,
                        cancellationToken),
                    "Previous owner released new lease.");

                Log.Information(
                    "[PASS] Previous owner cannot release new lease");

                long? staleOwnerSave =
                    await characters.SavePersistenceAsync(
                        accountId,
                        snapshot.CharacterId,
                        snapshot.Revision,
                        snapshot.State,
                        snapshot.Progress,
                        cancellationToken,
                        activeOwner);

                Require(
                    staleOwnerSave is null,
                    "Previous owner saved character.");

                Log.Information(
                    "[PASS] Previous owner cannot save character");

                long? savedRevision =
                    await characters.SavePersistenceAsync(
                        accountId,
                        snapshot.CharacterId,
                        snapshot.Revision,
                        snapshot.State,
                        snapshot.Progress,
                        cancellationToken,
                        rejectedOwner);

                Require(
                    savedRevision == snapshot.Revision + 1,
                    "Current owner could not save character.");

                Log.Information(
                    "[PASS] Current owner saved character");

                CharacterPersistenceSnapshot restored =
                    await characters.LoadPersistenceAsync(
                        accountId,
                        cancellationToken)
                    ?? throw new InvalidOperationException(
                        "Saved character was not found.");

                Require(
                    restored.Revision == savedRevision &&
                    restored.State == snapshot.State &&
                    restored.Progress == snapshot.Progress &&
                    restored.Profile.Credits ==
                        snapshot.Profile.Credits &&
                    restored.Profile.Gold ==
                        snapshot.Profile.Gold &&
                    restored.Profile.FactionId ==
                        snapshot.Profile.FactionId &&
                    restored.Profile.OwnedSkinIds.SequenceEqual(
                        snapshot.Profile.OwnedSkinIds) &&
                    restored.Profile.SelectedSkinIds.SequenceEqual(
                        snapshot.Profile.SelectedSkinIds),
                    "Character data was unexpectedly modified.");

                Log.Information(
                    "[PASS] Character data preserved");
            }
            finally
            {
                using CancellationTokenSource timeout =
                    new(TimeSpan.FromSeconds(10));

                try
                {
                    await leases.ReleaseLeaseAsync(
                        accountId,
                        firstOwner,
                        timeout.Token);
                }
                finally
                {
                    await leases.ReleaseLeaseAsync(
                        accountId,
                        secondOwner,
                        timeout.Token);
                }
            }

            Log.Information(
                "Session lease test completed successfully");

            return 0;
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
