using System.Net;
using ZoneReborn.Bootstrap;

namespace Launcher.Configuration
{
    public sealed record LauncherSettings
    {
        public string Language { get; init; } = "en";

        public string ApiAddress { get; init; } =
            "https://localhost:27443";

        public string GameHost { get; init; } = "127.0.0.1";

        public int GamePort { get; init; } = 27015;

        public string InstallationPath { get; init; } =
            ApplicationLayout.Root;

        public Uri GetApiUri()
        {
            return new Uri(
                ApiAddress.TrimEnd('/') + "/",
                UriKind.Absolute);
        }

        public LauncherSettings Validate()
        {
            if (Language is not ("ru" or "en"))
            {
                throw new InvalidDataException(
                    "Invalid language.");
            }

            if (!Uri.TryCreate(
                    ApiAddress,
                    UriKind.Absolute,
                    out Uri? apiUri) ||
                apiUri.Scheme != Uri.UriSchemeHttps ||
                apiUri.AbsolutePath != "/" ||
                !string.IsNullOrEmpty(apiUri.UserInfo) ||
                !string.IsNullOrEmpty(apiUri.Query) ||
                !string.IsNullOrEmpty(apiUri.Fragment) ||
                apiUri.Port is < 1 or > 65535)
            {
                throw new InvalidDataException(
                    "Invalid HTTPS API address.");
            }

            if (string.IsNullOrWhiteSpace(GameHost) ||
                (!IPAddress.TryParse(GameHost, out _) &&
                 Uri.CheckHostName(GameHost) ==
                 UriHostNameType.Unknown))
            {
                throw new InvalidDataException(
                    "Invalid game server address.");
            }

            if (GamePort is < 1 or > 65535)
            {
                throw new InvalidDataException(
                    "Invalid game server port.");
            }

            if (string.IsNullOrWhiteSpace(InstallationPath) ||
                !Path.IsPathFullyQualified(InstallationPath))
            {
                throw new InvalidDataException(
                    "Invalid installation path.");
            }

            return this with
            {
                ApiAddress = apiUri.GetLeftPart(
                    UriPartial.Authority),

                GameHost = GameHost.Trim(),

                InstallationPath = Path.GetFullPath(
                    InstallationPath)
            };
        }
    }
}
