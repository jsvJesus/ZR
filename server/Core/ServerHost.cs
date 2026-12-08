using Serilog;
using Server.Commands;
using Server.Configuration;
using Server.Data;
using Server.Networking;
using Server.Persistence;
using Server.Simulation;
using Server.Persistence.Migrations;
using Server.Persistence.Repositories;
using Server.Accounts;

namespace Server.Core;

internal sealed class ServerHost
{
    private readonly ServerSettings _settings;
    private readonly ServerCommandQueue _commands;

    public ServerHost(ServerSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        _settings = settings;

        _commands = new ServerCommandQueue(
            settings.Simulation.CommandQueueCapacity);
    }

    public bool TryEnqueue(IServerCommand command)
    {
        return _commands.TryEnqueue(command);
    }

    public async Task RunAsync(
        CancellationToken cancellationToken)
    {
        Log.Information("Initializing server");

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            Log.Information(
                "Operating system: {OperatingSystem}",
                Environment.OSVersion);

            Log.Information(
                ".NET runtime: {RuntimeVersion}",
                Environment.Version);

            Log.Information(
                "Available processors: {ProcessorCount}",
                Environment.ProcessorCount);

            Log.Information(
                "Configured endpoint: {Address}:{Port}",
                _settings.Network.Address,
                _settings.Network.Port);

            Log.Information(
                "Connection limit: {MaxConnections}",
                _settings.Network.MaxConnections);

            Log.Information(
                "Command queue capacity: {Capacity}",
                _settings.Simulation.CommandQueueCapacity);

            await using DatabaseConnectionFactory? database =
                _settings.Database.Enabled
                    ? new DatabaseConnectionFactory(_settings.Database)
                    : null;

            if (database is not null)
            {
                Log.Information(
                    "Connecting to MariaDB: {Host}:{Port}/{Database}",
                    _settings.Database.Host,
                    _settings.Database.Port,
                    _settings.Database.DatabaseName);

                await database.VerifyConnectionAsync(
                    cancellationToken);

                Log.Information(
                    "MariaDB connection established successfully");

                await MigrationRunner.VerifyAsync(
                    database,
                    cancellationToken);

                Log.Information(
                    "Database connection pool: {Minimum}-{Maximum}",
                    _settings.Database.MinimumPoolSize,
                    _settings.Database.MaximumPoolSize);
            }
            else
            {
                Log.Warning(
                    "Database is disabled. Running in isolated development mode");
            }

            cancellationToken.ThrowIfCancellationRequested();

            ServerData data = ServerData.Load(
                _settings,
                cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            SimulationState state = new(
                data,
                _settings.Simulation.TickRate);

            await using AccountApi? accountApi =
                database is not null &&
                _settings.AccountApi.Enabled
                    ? await AccountApi.StartAsync(
                        _settings.AccountApi,
                        database,
                        cancellationToken)
                    : null;

            if (accountApi is null)
            {
                Log.Information("Account API is disabled");
            }

            GameTicketRepository? ticketRepository =
                !_settings.Network.IsolatedDevelopment &&
                database is not null
                    ? new GameTicketRepository(database)
                    : null;

            CharacterRepository? characterRepository = ticketRepository is not null
                ? new CharacterRepository(database!)
                : null;

            await using ServerTransport transport = new(
                _settings.Network,
                _settings.Simulation.TickRate,
                data.CatalogVersion,
                data.PublicManifestSha256,
                ticketRepository,
                characterRepository);

            transport.Start();

            cancellationToken.ThrowIfCancellationRequested();

            FixedTickLoop tickLoop = new(
                _settings.Simulation,
                state,
                _commands,
                transport);

            Log.Information(
                "Server initialized successfully");

            Log.Information(
                "Networking is active");

            Log.Information(
                _settings.Network.IsolatedDevelopment
                    ? "Waiting for local development connections"
                    : "Waiting for authenticated game connections");

            Log.Information(
                "Press Ctrl+C to stop the server");

            tickLoop.Run(cancellationToken);
        }
        finally
        {
            Stop();
        }
    }

    private void Stop()
    {
        Log.Information("Stopping server");

        int discardedCommands =
            _commands.StopAndDiscardPending();

        if (discardedCommands > 0)
        {
            Log.Warning(
                "Discarded {Count} pending commands",
                discardedCommands);
        }

        Log.Information(
            "Server resources released");
    }
}
