using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Serilog.Events;

namespace Server.Configuration;

internal sealed class ServerSettings
{
    public required NetworkSettings Network { get; init; }
    public required SimulationSettings Simulation { get; init; }
    public required DataSettings Data { get; init; }
    public required WorldSettings Worlds { get; init; }
    public required DatabaseSettings Database { get; init; }
    public required AccountApiSettings AccountApi { get; init; }
    public required LoggingSettings Logging { get; init; }

    public static ServerSettings Load(string path)
    {
        path = Path.GetFullPath(path);

        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                "Server configuration was not found.",
                path);
        }

        JsonSerializerOptions options = new()
        {
            PropertyNameCaseInsensitive = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            Converters =
            {
                new JsonStringEnumConverter(
                    namingPolicy: null,
                    allowIntegerValues: false)
            }
        };

        using FileStream stream = File.OpenRead(path);

        ServerSettings settings =
            JsonSerializer.Deserialize<ServerSettings>(stream, options)
            ?? throw new InvalidDataException(
                "Server configuration is empty.");

        settings.Validate();

        return settings;
    }

    public string GetDataRoot()
    {
        string? environmentPath =
            Environment.GetEnvironmentVariable("SERVER_DATA_ROOT");

        string path = string.IsNullOrWhiteSpace(environmentPath)
            ? Data.Root
            : environmentPath;

        return ResolvePath(path);
    }

    public static string ResolvePath(string path)
    {
        return Path.GetFullPath(
            path,
            ZoneReborn.Bootstrap.ApplicationLayout.Root);
    }

    private void Validate()
    {
        ArgumentNullException.ThrowIfNull(Network);
        ArgumentNullException.ThrowIfNull(Simulation);
        ArgumentNullException.ThrowIfNull(Data);
        ArgumentNullException.ThrowIfNull(Worlds);
        ArgumentNullException.ThrowIfNull(Database);
        ArgumentNullException.ThrowIfNull(AccountApi);
        ArgumentNullException.ThrowIfNull(Logging);

        Require(
            IPAddress.TryParse(Network.Address, out _),
            "network.address is invalid.");

        Require(
            Network.Port is >= 1 and <= 65535,
            "network.port must be between 1 and 65535.");

        Require(
            Network.MaxConnections is >= 1 and <= 10000,
            "network.maxConnections is invalid.");

        Require(
            Network.Address == "127.0.0.1",
            "Only localhost networking is currently supported.");

        Require(
            Network.IsolatedDevelopment ||
            (Database.Enabled && AccountApi.Enabled),
            "Account authentication requires MariaDB and Account API.");

        Require(
            Simulation.TickRate is >= 1 and <= 128,
            "simulation.tickRate must be between 1 and 128.");

        Require(
            Simulation.MaxCatchUpTicks is >= 1 and <= 16,
            "simulation.maxCatchUpTicks is invalid.");

        Require(
            Simulation.CommandQueueCapacity is >= 1 and <= 1000000,
            "simulation.commandQueueCapacity is invalid.");

        Require(
            Simulation.MaxCommandsPerTick >= 1 &&
            Simulation.MaxCommandsPerTick <=
            Simulation.CommandQueueCapacity,
            "simulation.maxCommandsPerTick is invalid.");

        Require(
            Simulation.StatisticsIntervalSeconds is >= 1 and <= 3600,
            "simulation.statisticsIntervalSeconds is invalid.");

        Require(
            !string.IsNullOrWhiteSpace(Data.Root),
            "data.root is required.");

        Require(
            !string.IsNullOrWhiteSpace(Worlds.LevelsPath),
            "worlds.levelsPath is required.");

        Require(
            Worlds.MaxWorldInstances > 0,
            "worlds.maxWorldInstances must be positive.");

        Require(
            Worlds.MaxPlayersPerWorld > 0 &&
            Worlds.MaxPlayersPerWorld <= Network.MaxConnections,
            "worlds.maxPlayersPerWorld is invalid.");

        Require(
            Database.Port is >= 1 and <= 65535,
            "database.port is invalid.");

        Require(
            !string.IsNullOrWhiteSpace(Database.Host),
            "database.host is required.");

        Require(
            !string.IsNullOrWhiteSpace(Database.DatabaseName),
            "database.databaseName is required.");

        Require(
            !string.IsNullOrWhiteSpace(
                Database.ConnectionStringEnvironmentVariable),
            "Database secret environment variable is required.");

        Require(
            !string.IsNullOrWhiteSpace(
                Database.MigrationConnectionStringEnvironmentVariable),
            "Database migration secret environment variable is required.");

        Require(
            !string.Equals(
                Database.ConnectionStringEnvironmentVariable,
                Database.MigrationConnectionStringEnvironmentVariable,
                StringComparison.OrdinalIgnoreCase),
            "Runtime and migration database secrets must be separate.");

        Require(
            Database.MinimumPoolSize <= Database.MaximumPoolSize &&
            Database.MaximumPoolSize is >= 1 and <= 256,
            "database connection pool limits are invalid.");

        Require(
            Database.ConnectionTimeoutSeconds is >= 1 and <= 120,
            "database.connectionTimeoutSeconds is invalid.");

        Require(
            Database.CommandTimeoutSeconds is >= 1 and <= 300,
            "database.commandTimeoutSeconds is invalid.");

        Require(
            Database.ConnectionIdleTimeoutSeconds is >= 1 and <= 3600,
            "database.connectionIdleTimeoutSeconds is invalid.");

        Require(
            !Database.Enabled || Database.Host == "127.0.0.1",
            "Only local development database connections are currently supported.");

        Require(
            Enum.IsDefined(Logging.MinimumLevel),
            "logging.minimumLevel is invalid.");

        Require(
            AccountApi.Port is >= 1 and <= 65535,
            "accountApi.port is invalid.");

        Require(
            !string.IsNullOrWhiteSpace(Logging.Directory),
            "logging.directory is required.");

        Require(
            Logging.RetainedFileCount is >= 1 and <= 365,
            "logging.retainedFileCount is invalid.");

        _ = GetDataRoot();
        _ = ResolvePath(Worlds.LevelsPath);
        _ = ResolvePath(Logging.Directory);
    }

    private static void Require(
        bool condition,
        string message)
    {
        if (!condition)
        {
            throw new InvalidDataException(message);
        }
    }
}

internal sealed class NetworkSettings
{
    public bool IsolatedDevelopment { get; init; }

    public required string Address { get; init; }
    public required int Port { get; init; }
    public required int MaxConnections { get; init; }
}

internal sealed class SimulationSettings
{
    public required int TickRate { get; init; }
    public required int MaxCatchUpTicks { get; init; }
    public required int CommandQueueCapacity { get; init; }
    public required int MaxCommandsPerTick { get; init; }
    public required int StatisticsIntervalSeconds { get; init; }
}

internal sealed class DataSettings
{
    public required string Root { get; init; }
}

internal sealed class WorldSettings
{
    public required string LevelsPath { get; init; }
    public required int MaxWorldInstances { get; init; }
    public required int MaxPlayersPerWorld { get; init; }
}

internal sealed class LoggingSettings
{
    public required LogEventLevel MinimumLevel { get; init; }
    public required string Directory { get; init; }
    public required int RetainedFileCount { get; init; }
}
