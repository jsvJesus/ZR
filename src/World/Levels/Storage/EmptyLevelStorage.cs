using ZoneReborn.World.Assets;
using ZoneReborn.World.Levels.Models;
using ZoneReborn.World.Scene;

namespace ZoneReborn.World.Levels.Storage;

public static class EmptyLevelStorage
{
    public static void ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 64 ||
            name.Any(character => !char.IsLetterOrDigit(character) && character is not ('_' or '-')))
            throw new InvalidDataException("Имя уровня: от 1 до 64 букв, цифр, символов _ или -.");

        string upper = name.ToUpperInvariant();
        if (upper is "CON" or "PRN" or "AUX" or "NUL" ||
            upper.Length == 4 && (upper.StartsWith("COM", StringComparison.Ordinal) ||
                                  upper.StartsWith("LPT", StringComparison.Ordinal)) &&
            upper[3] is >= '1' and <= '9')
            throw new InvalidDataException("Это имя зарезервировано системой. Укажите другое имя уровня.");
    }

    public static async Task<string> CreateAsync(
        string levelsDirectory,
        string name,
        CancellationToken cancellationToken = default)
    {
        ValidateName(name);
        string destination = AssetPathResolver.Resolve(levelsDirectory, name);
        if (Directory.Exists(destination) || File.Exists(destination))
            throw new IOException($"Уровень или каталог «{name}» уже существует. Укажите другое имя.");

        cancellationToken.ThrowIfCancellationRequested();
        Directory.CreateDirectory(levelsDirectory);
        string staging = AssetPathResolver.Resolve(levelsDirectory, $".new-{Guid.NewGuid():N}");
        Directory.CreateDirectory(staging);
        try
        {
            var manifest = new LevelManifest
            {
                Name = name,
                HasTerrain = false,
                LayersFile = "",
                OverviewFile = "",
                Camera = new(0, 4, -12, 0, -0.18f, 8)
            };
            await LevelJson.WriteAsync(Path.Combine(staging, "level.json"), manifest, cancellationToken);
            await LevelJson.WriteAsync(
                Path.Combine(staging, SceneEditStorage.FileName),
                new SceneEditStorage.Document { Level = name, Added = [] },
                cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            // A directory move publishes both documents together and never replaces an existing level.
            Directory.Move(staging, destination);
            return Path.Combine(destination, "level.json");
        }
        finally
        {
            if (Directory.Exists(staging))
            {
                File.Delete(Path.Combine(staging, "level.json"));
                File.Delete(Path.Combine(staging, SceneEditStorage.FileName));
                Directory.Delete(staging);
            }
        }
    }
}
