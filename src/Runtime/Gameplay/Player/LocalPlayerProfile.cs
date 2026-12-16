using System.Text.Json;
using ZoneReborn.Bootstrap;

namespace Runtime.Gameplay.Player
{
    internal sealed class LocalPlayerProfile
    {
        public string Name { get; init; } = string.Empty;

        public long Credits { get; init; }

        public long? Silver { get; init; }

        public long Gold { get; init; }

        public string Faction { get; init; } = string.Empty;

        public int Level { get; init; } = 1;

        public long Experience { get; init; }

        public long ExperienceToNextLevel { get; init; }

        public string Reputation { get; init; } = string.Empty;

        public string PortraitPath { get; init; } = string.Empty;

        public string FactionEmblemPath { get; init; } = string.Empty;

        public int[] OwnedSkinIds { get; init; } = [];

        public int[] SelectedSkinIds { get; init; } = [];

        public static LocalPlayerProfile LoadForLocalPlay()
        {
            string path = Path.Combine(
                ApplicationLayout.Root,
                "development",
                "local-player.json");

            if (!File.Exists(path))
            {
                throw new FileNotFoundException(
                    "Local Play profile was not found.",
                    path);
            }

            LocalPlayerProfile? profile =
                JsonSerializer.Deserialize<LocalPlayerProfile>(
                    File.ReadAllText(path),
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

            if (profile is null ||
                string.IsNullOrWhiteSpace(profile.Name))
            {
                throw new InvalidDataException(
                    "Local Play profile has no player name.");
            }

            return new LocalPlayerProfile
            {
                Name = profile.Name.Trim(),

                Credits = Math.Max(0, profile.Credits),
                Silver = profile.Silver is long silver ? Math.Max(0, silver) : null,
                Gold = Math.Max(0, profile.Gold),

                Faction = profile.Faction ?? string.Empty,
                Reputation = profile.Reputation ?? string.Empty,

                Level = Math.Max(1, profile.Level),
                Experience = Math.Max(0, profile.Experience),

                ExperienceToNextLevel = Math.Max(
                    0,
                    profile.ExperienceToNextLevel),

                PortraitPath =
                    profile.PortraitPath ?? string.Empty,

                FactionEmblemPath =
                    profile.FactionEmblemPath ?? string.Empty,

                OwnedSkinIds =
                    profile.OwnedSkinIds ?? [],

                SelectedSkinIds =
                    profile.SelectedSkinIds ?? []
            };
        }
    }
}
