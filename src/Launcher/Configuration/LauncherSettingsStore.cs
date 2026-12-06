using System.Text.Json;
using System.Text.Json.Serialization;

namespace Launcher.Configuration
{
    internal static class LauncherSettingsStore
    {
        private static readonly JsonSerializerOptions Options =
            new()
            {
                PropertyNamingPolicy =
                    JsonNamingPolicy.CamelCase,

                PropertyNameCaseInsensitive = true,

                WriteIndented = true,

                UnmappedMemberHandling =
                    JsonUnmappedMemberHandling.Disallow
            };

        private static readonly string SettingsPath =
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "ZoneReborn",
                "launcher.json");

        public static LauncherSettings Load()
        {
            if (!File.Exists(SettingsPath))
            {
                return new LauncherSettings().Validate();
            }

            string json = File.ReadAllText(SettingsPath);

            LauncherSettings settings =
                JsonSerializer.Deserialize<LauncherSettings>(
                    json,
                    Options)
                ?? throw new InvalidDataException(
                    "Launcher settings are empty.");

            return settings.Validate();
        }

        public static async Task SaveAsync(
            LauncherSettings settings,
            CancellationToken cancellationToken)
        {
            settings = settings.Validate();

            string directory =
                Path.GetDirectoryName(SettingsPath)
                ?? throw new InvalidDataException(
                    "Invalid settings directory.");

            Directory.CreateDirectory(directory);

            string temporaryPath =
                SettingsPath + "." + Guid.NewGuid().ToString("N") + ".tmp";

            try
            {
                string json = JsonSerializer.Serialize(
                    settings,
                    Options);

                await File.WriteAllTextAsync(
                    temporaryPath,
                    json,
                    cancellationToken);

                cancellationToken.ThrowIfCancellationRequested();

                File.Move(
                    temporaryPath,
                    SettingsPath,
                    overwrite: true);
            }
            finally
            {
                try
                {
                    File.Delete(temporaryPath);
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
        }
    }
}
