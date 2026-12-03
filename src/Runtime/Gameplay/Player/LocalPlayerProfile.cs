using System.Text.Json;
using ZoneReborn.World.Assets;

namespace Runtime.Gameplay.Player
{
    public sealed class LocalPlayerProfile
    {
        public string Name { get; init; } = string.Empty;

        public long Credits { get; init; }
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

        public static LocalPlayerProfile Load(
            AssetPaths assets)
        {
            ArgumentNullException.ThrowIfNull(assets);

            string path = Path.Combine(
                assets.Root,
                "config",
                "local-player.json");

            if (!File.Exists(path))
            {
                throw new FileNotFoundException(
                    "Не найден профиль локального персонажа.",
                    path);
            }

            var profile =
                JsonSerializer.Deserialize<LocalPlayerProfile>(
                    File.ReadAllText(path),
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

            if (profile == null ||
                string.IsNullOrWhiteSpace(profile.Name))
            {
                throw new InvalidDataException(
                    "Не указано имя локального персонажа.");
            }

            return new LocalPlayerProfile
            {
                Name = profile.Name.Trim(),
                Credits = Math.Max(0, profile.Credits),
                Gold = Math.Max(0, profile.Gold),
                Faction = profile.Faction,
                Level = Math.Max(1, profile.Level),
                Experience = Math.Max(0, profile.Experience),
                ExperienceToNextLevel = Math.Max(0, profile.ExperienceToNextLevel),
                Reputation = profile.Reputation,
                PortraitPath = profile.PortraitPath,
                FactionEmblemPath = profile.FactionEmblemPath,

                OwnedSkinIds =
                    profile.OwnedSkinIds ?? [],

                SelectedSkinIds =
                    profile.SelectedSkinIds ?? []
            };
        }
    }
}
