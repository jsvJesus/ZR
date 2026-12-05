using Serilog;
using Serilog.Core;
using Server.Configuration;

namespace Server.Diagnostics;

internal static class ServerLogging
{
    private const string OutputTemplate =
        "[{Timestamp:HH:mm:ss} {Level:u3}] " +
        "{Message:lj}{NewLine}{Exception}";

    private const string FileOutputTemplate =
        "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} {Level:u3}] " +
        "{Message:lj}{NewLine}{Exception}";

    public static Logger CreateBootstrapLogger()
    {
        return new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.Console(
                outputTemplate: OutputTemplate)
            .CreateLogger();
    }

    public static Logger CreateLogger(
        LoggingSettings settings)
    {
        string directory =
            ServerSettings.ResolvePath(settings.Directory);

        Directory.CreateDirectory(directory);

        string logPath = Path.Combine(
            directory,
            "server-.log");

        return new LoggerConfiguration()
            .MinimumLevel.Is(settings.MinimumLevel)
            .Enrich.FromLogContext()
            .WriteTo.Console(
                outputTemplate: OutputTemplate)
            .WriteTo.File(
                path: logPath,
                rollingInterval: RollingInterval.Day,
                rollOnFileSizeLimit: true,
                fileSizeLimitBytes: 10 * 1024 * 1024,
                retainedFileCountLimit: settings.RetainedFileCount,
                outputTemplate: FileOutputTemplate)
            .CreateLogger();
    }
}
