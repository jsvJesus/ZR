using System.Runtime.InteropServices;
using Serilog;
using Server.Configuration;
using Server.Core;
using Server.Diagnostics;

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
            ZoneReborn.Bootstrap.ApplicationLayout.InitializeNativeSearch();
            using PosixSignalRegistration? termination =
                RegisterTerminationSignal(shutdown);

            Log.Information("Server starting");

            string configurationPath =
                GetConfigurationPath(args);

            ServerSettings settings =
                ServerSettings.Load(configurationPath);

            var logger =
                ServerLogging.CreateLogger(settings.Logging);

            Log.CloseAndFlush();
            Log.Logger = logger;

            Log.Information(
                "Configuration loaded: {Path}",
                configurationPath);

            ServerHost server = new(settings);

            await server.RunAsync(shutdown.Token);

            Log.Information(
                "Server stopped successfully");

            return 0;
        }
        catch (OperationCanceledException)
            when (shutdown.IsCancellationRequested)
        {
            Log.Information(
                "Server startup or execution cancelled");

            return 0;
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

    private static string GetConfigurationPath(
        string[] args)
    {
        if (args.Length == 0)
        {
            return ZoneReborn.Bootstrap.ApplicationLayout.ConfigurationFile("server.json");
        }

        if (args.Length == 2 &&
            args[0] == "--config")
        {
            return Path.GetFullPath(args[1]);
        }

        throw new ArgumentException(
            "Usage: Server [--config <path>]");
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
