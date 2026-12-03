using System.Text.Json;
using ZoneReborn.World.Assets;

namespace Runtime.Gameplay.Player
{
    public sealed class LocalPlayerProfile
    {
        public string Name { get; init; } = string.Empty;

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

                OwnedSkinIds =
                    profile.OwnedSkinIds ?? [],

                SelectedSkinIds =
                    profile.SelectedSkinIds ?? []
            };
        }
    }
}
