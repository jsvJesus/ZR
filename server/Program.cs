using System.Runtime.InteropServices;
using Serilog;
using Server.Configuration;
using Server.Core;
using Server.Diagnostics;
using Server.Persistence;
using Server.Persistence.Migrations;

namespace Server;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        Log.Logger =
            ServerLogging.CreateBootstrapLogger();

        using CancellationTokenSource shutdown = new();

        ConsoleCancelEventHandler cancelHandler =
            (_, eventArgs) =>
            {
                eventArgs.Cancel = true;
                shutdown.Cancel();
            };

        Console.CancelKeyPress += cancelHandler;

        try
        {
            ZoneReborn.Bootstrap.ApplicationLayout
                .InitializeNativeSearch();

            using PosixSignalRegistration? termination =
                RegisterTerminationSignal(shutdown);

            if (args.Length > 0 &&
                args[0] == "--persistence-test")
            {
                return await CharacterPersistenceProbe.RunAsync(
                    args,
                    shutdown.Token);
            }

            if (args.Length > 0 &&
                args[0] == "--lease-test")
            {
                return await SessionLeaseProbe.RunAsync(
                    args,
                    shutdown.Token);
            }

            if (args.Length > 0 &&
                args[0] == "--autosave-test")
            {
                return await CharacterAutoSaveProbe.RunAsync(
                    args,
                    shutdown.Token);
            }

            if (args.Length > 0 &&
                args[0] == "--account-test")
            {
                return await AccountSessionProbe.RunAsync(
                    args,
                    shutdown.Token);
            }

            bool accountAccessMode =
                args.Length > 0 &&
                args[0] == "--account-access";

            if (accountAccessMode && args.Length < 5)
            {
                throw new ArgumentException(
                    "Usage: Server --account-access <accountId> " +
                    "<player|moderator|admin> <true|false> " +
                    "<none|yyyy-MM-ddTHH:mm:ssZ>");
            }

            string[] configurationArguments =
                accountAccessMode
                    ? args[5..]
                    : args;

            string configurationPath =
                GetConfigurationPath(
                    configurationArguments,
                    out bool migrationMode);

            if (accountAccessMode && migrationMode)
            {
                throw new ArgumentException(
                    "Account access and migration modes cannot be combined.");
            }

            Log.Information(
                migrationMode
                    ? "Database migration mode starting"
                    : "Server starting");

            ServerSettings settings =
                ServerSettings.Load(configurationPath);

            var logger =
                ServerLogging.CreateLogger(settings.Logging);

            Log.CloseAndFlush();
            Log.Logger = logger;

            Log.Information(
                "Configuration loaded: {Path}",
                configurationPath);

            if (accountAccessMode)
            {
                return await AccountAccessCommand.RunAsync(
                    settings,
                    args[1..5],
                    shutdown.Token);
            }

            if (migrationMode)
            {
                return await RunMigrationsAsync(
                    settings,
                    shutdown.Token);
            }

            ServerHost server = new(settings);

            await server.RunAsync(shutdown.Token);

            Log.Information(
                "Server stopped successfully");

            return 0;
        }
        catch (OperationCanceledException)
            when (shutdown.IsCancellationRequested)
        {
            Log.Warning(
                "Server execution cancelled");

            return 2;
        }
        catch (Exception exception)
        {
            Log.Fatal(
                exception,
                "Server terminated unexpectedly");

            return 1;
        }
        finally
        {
            Console.CancelKeyPress -= cancelHandler;

            Log.CloseAndFlush();
        }
    }

    private static async Task<int> RunMigrationsAsync(
        ServerSettings settings,
        CancellationToken cancellationToken)
    {
        if (!settings.Database.Enabled)
        {
            throw new InvalidOperationException(
                "Database migrations require database.enabled=true.");
        }

        await using DatabaseConnectionFactory database = new(
            settings.Database,
            migrationMode: true);

        Log.Information(
            "Connecting to MariaDB: {Host}:{Port}/{Database}",
            settings.Database.Host,
            settings.Database.Port,
            settings.Database.DatabaseName);

        await database.VerifyConnectionAsync(
            cancellationToken);

        Log.Information(
            "Migration database connection established successfully");

        await MigrationRunner.ApplyAsync(
            database,
            cancellationToken);

        Log.Information(
            "Database migration mode finished successfully");

        return 0;
    }

    private static string GetConfigurationPath(
        string[] args,
        out bool migrationMode)
    {
        migrationMode = false;

        string? configurationPath = null;

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--migrate" when !migrationMode:
                {
                    migrationMode = true;

                    break;
                }

                case "--config"
                    when configurationPath is null &&
                         i + 1 < args.Length &&
                         !args[i + 1].StartsWith("--"):
                {
                    configurationPath =
                        Path.GetFullPath(args[++i]);

                    break;
                }

                default:
                {
                    throw new ArgumentException(
                        "Usage: Server [--config <path>] [--migrate]");
                }
            }
        }

        return configurationPath
            ?? ZoneReborn.Bootstrap.ApplicationLayout
                .ConfigurationFile("server.json");
    }

    private static PosixSignalRegistration?
        RegisterTerminationSignal(
            CancellationTokenSource shutdown)
    {
        if (!OperatingSystem.IsLinux() &&
            !OperatingSystem.IsMacOS())
        {
            return null;
        }

        return PosixSignalRegistration.Create(
            PosixSignal.SIGTERM,
            context =>
            {
                context.Cancel = true;

                shutdown.Cancel();
            });
    }
}
