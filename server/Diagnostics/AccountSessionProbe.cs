using System.Globalization;
using System.Security.Cryptography;
using Serilog;
using Server.Accounts;
using Server.Characters;
using Server.Configuration;
using Server.Persistence;
using Server.Persistence.Migrations;
using Server.Persistence.Repositories;
using ZoneReborn.Bootstrap;

namespace Server.Diagnostics
{
    internal static class AccountSessionProbe
    {
        private const string TestAccountLogin =
            "PersistenceTest";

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
                    "Usage: Server --account-test <accountId>");
            }

            ServerSettings settings =
                ServerSettings.Load(
                    ApplicationLayout.ConfigurationFile(
                        "server.json"));

            if (!settings.Database.Enabled)
            {
                throw new InvalidOperationException(
                    "Account testing requires MariaDB.");
            }

            await using DatabaseConnectionFactory database =
                new(settings.Database);

            await database.VerifyConnectionAsync(
                cancellationToken);

            await MigrationRunner.VerifyAsync(
                database,
                cancellationToken);

            AccountRepository accounts = new(database);

            SessionRepository sessions = new(database);

            GameTicketRepository tickets = new(database);

            CharacterRepository characters = new(database);

            CharacterPersistenceSnapshot snapshot =
                await characters.LoadPersistenceAsync(
                    accountId,
                    cancellationToken)
                ?? throw new InvalidOperationException(
                    "Test character was not found.");

            Require(
                string.Equals(
                    snapshot.Profile.Name,
                    TestCharacterName,
                    StringComparison.Ordinal),
                $"Account testing requires character '{TestCharacterName}'.");

            Require(
                AccountValidation.TryNormalizeLogin(
                    TestAccountLogin,
                    out _,
                    out byte[] loginKey),
                "Invalid test account login.");

            AccountCredentials credentials =
                await accounts.FindByLoginAsync(
                    loginKey,
                    cancellationToken)
                ?? throw new InvalidOperationException(
                    "Test account was not found.");

            Require(
                credentials.Id == accountId &&
                credentials.Status == AccountStatus.Active,
                "Test account identity mismatch.");

            Require(
                snapshot.AccountId == credentials.Id,
                "Character ownership mismatch.");

            Log.Information(
                "[PASS] Account and character ownership");

            string sessionToken =
                SessionToken.Create();

            byte[] sessionHash =
                SessionToken.Hash(sessionToken);

            try
            {
                await TestSessionsAsync(
                    credentials,
                    sessions,
                    tickets,
                    sessionHash,
                    cancellationToken);
            }
            finally
            {
                try
                {
                    using CancellationTokenSource cleanup =
                        new(TimeSpan.FromSeconds(10));

                    await sessions.RevokeSessionAsync(
                        sessionHash,
                        cleanup.Token);
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(
                        sessionHash);
                }
            }

            Log.Information(
                "Account session test completed successfully");

            return 0;
        }

        private static async Task TestSessionsAsync(
            AccountCredentials credentials,
            SessionRepository sessions,
            GameTicketRepository tickets,
            byte[] sessionHash,
            CancellationToken cancellationToken)
        {
            DateTime? sessionExpiresAt =
                await sessions.CreateSessionAsync(
                    credentials,
                    sessionHash,
                    cancellationToken);

            Require(
                sessionExpiresAt.HasValue,
                "Unable to create test account session.");

            Log.Information(
                "[PASS] Account session created");

            AuthorizedAccount? account =
                await sessions.FindAccountAsync(
                    sessionHash,
                    cancellationToken);

            Require(
                account is not null &&
                account.Id == credentials.Id,
                "Account session validation failed.");

            Log.Information(
                "[PASS] Account session validated");

            byte[] invalidHash =
                RandomNumberGenerator.GetBytes(32);

            try
            {
                AuthorizedAccount? invalidAccount =
                    await sessions.FindAccountAsync(
                        invalidHash,
                        cancellationToken);

                Require(
                    invalidAccount is null,
                    "Unknown session token was accepted.");

                Log.Information(
                    "[PASS] Unknown session token rejected");

                await TestTicketsAsync(
                    credentials.Id,
                    sessions,
                    tickets,
                    sessionHash,
                    sessionExpiresAt!.Value,
                    cancellationToken);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(
                    invalidHash);
            }
        }

        private static async Task TestTicketsAsync(
            long accountId,
            SessionRepository sessions,
            GameTicketRepository tickets,
            byte[] sessionHash,
            DateTime sessionExpiresAt,
            CancellationToken cancellationToken)
        {
            Guid firstTicketId = Guid.NewGuid();

            Guid secondTicketId = Guid.NewGuid();

            Guid revokedTicketId = Guid.NewGuid();

            byte[] firstHash =
                CreateTicketHash(firstTicketId);

            byte[] secondHash =
                CreateTicketHash(secondTicketId);

            byte[] revokedHash =
                CreateTicketHash(revokedTicketId);

            byte[] invalidHash =
                RandomNumberGenerator.GetBytes(32);

            try
            {
                DateTime? ticketExpiresAt =
                    await sessions.CreateGameTicketAsync(
                        firstTicketId.ToString("D"),
                        sessionHash,
                        firstHash,
                        cancellationToken);

                Require(
                    ticketExpiresAt.HasValue &&
                    ticketExpiresAt.Value <= sessionExpiresAt,
                    "Invalid game ticket expiration.");

                Log.Information(
                    "[PASS] Game ticket created");

                GameIdentity? invalidIdentity =
                    await tickets.ConsumeAsync(
                        firstTicketId.ToString("D"),
                        invalidHash,
                        cancellationToken);

                Require(
                    invalidIdentity is null,
                    "Invalid game ticket secret was accepted.");

                Log.Information(
                    "[PASS] Invalid game ticket secret rejected");

                GameIdentity?[] results =
                    await Task.WhenAll(
                        tickets.ConsumeAsync(
                            firstTicketId.ToString("D"),
                            firstHash,
                            cancellationToken),
                        tickets.ConsumeAsync(
                            firstTicketId.ToString("D"),
                            firstHash,
                            cancellationToken));

                Require(
                    results.Count(
                        result => result is not null) == 1,
                    "Game ticket was consumed more than once.");

                GameIdentity identity =
                    results.First(
                        result => result is not null)!;

                Require(
                    identity.AccountId == accountId &&
                    identity.TicketId ==
                        firstTicketId.ToString("D"),
                    "Game ticket identity mismatch.");

                Log.Information(
                    "[PASS] Concurrent game ticket consumption");

                GameIdentity? replay =
                    await tickets.ConsumeAsync(
                        firstTicketId.ToString("D"),
                        firstHash,
                        cancellationToken);

                Require(
                    replay is null,
                    "Consumed game ticket was accepted again.");

                Log.Information(
                    "[PASS] Game ticket replay rejected");

                Require(
                    await tickets.IsSessionValidAsync(
                        identity,
                        cancellationToken),
                    "Consumed game ticket session is invalid.");

                Log.Information(
                    "[PASS] Active game identity validated");

                DateTime? secondTicket =
                    await sessions.CreateGameTicketAsync(
                        secondTicketId.ToString("D"),
                        sessionHash,
                        secondHash,
                        cancellationToken);

                Require(
                    secondTicket.HasValue,
                    "Unable to create second test ticket.");

                await sessions.RevokeSessionAsync(
                    sessionHash,
                    cancellationToken);

                Require(
                    await sessions.FindAccountAsync(
                        sessionHash,
                        cancellationToken) is null,
                    "Revoked account session was accepted.");

                Log.Information(
                    "[PASS] Revoked account session rejected");

                Require(
                    !await tickets.IsSessionValidAsync(
                        identity,
                        cancellationToken),
                    "Game identity survived account session revocation.");

                Log.Information(
                    "[PASS] Active game identity invalidated");

                Require(
                    await tickets.ConsumeAsync(
                        secondTicketId.ToString("D"),
                        secondHash,
                        cancellationToken) is null,
                    "Unused ticket survived account session revocation.");

                Log.Information(
                    "[PASS] Unused game ticket invalidated");

                Require(
                    await sessions.CreateGameTicketAsync(
                        revokedTicketId.ToString("D"),
                        sessionHash,
                        revokedHash,
                        cancellationToken) is null,
                    "Revoked session created a new game ticket.");

                Log.Information(
                    "[PASS] Ticket creation from revoked session rejected");
            }
            finally
            {
                CryptographicOperations.ZeroMemory(firstHash);
                CryptographicOperations.ZeroMemory(secondHash);
                CryptographicOperations.ZeroMemory(revokedHash);
                CryptographicOperations.ZeroMemory(invalidHash);
            }
        }

        private static byte[] CreateTicketHash(
            Guid ticketId)
        {
            byte[] secret =
                GameTicketKeys.Derive(ticketId);

            try
            {
                return SHA256.HashData(secret);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(secret);
            }
        }

        private static void Require(
            bool condition,
            string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
