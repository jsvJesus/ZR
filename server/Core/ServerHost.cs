using Serilog;
using Server.Commands;
using Server.Configuration;
using Server.Data;
using Server.Networking;
using Server.Simulation;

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

    public void Run(CancellationToken cancellationToken)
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

            Log.Information(
                "Database configuration: {Enabled}",
                _settings.Database.Enabled
                    ? "Enabled, not connected"
                    : "Disabled");

            ServerData data = ServerData.Load(
                _settings,
                cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            SimulationState state = new(
                data,
                _settings.Simulation.TickRate);

            using ServerTransport transport = new(
                _settings.Network,
                _settings.Simulation.TickRate,
                data.CatalogVersion,
                data.PublicManifestSha256);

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
                "Waiting for local development connections");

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
