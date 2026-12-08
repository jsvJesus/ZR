using System.Numerics;
using Runtime.Environment;
using Runtime.Levels;
using ZoneReborn.World.Actors;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Levels.Models;

namespace Runtime.UI.MainMenu;

public sealed record MainMenuScene(
    LoadedLevel Level,
    EnvironmentSettings Environment,
    Vector3 PlayerPosition,
    float PlayerYaw)
{
    public const string LevelName = "lvl_00_mainmenu";
    public const string PlayerSpawnName = "Player3DScene";

    public static async Task<MainMenuScene> LoadAsync(
        AssetPaths assets,
        CancellationToken cancellationToken)
    {
        string manifest = AssetPathResolver.Resolve(assets.Levels, LevelName + "/level.json");
        LoadedLevel level = await new LevelLoader(assets).OpenAsync(manifest, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        if (level.Objects is not { CanSave: true })
            throw new InvalidDataException("Не удалось загрузить объекты сцены главного меню: " +
                string.Join("; ", level.Objects?.Warnings.ToArray() ?? []));

        LevelActor[] spawns = level.Actors.Actors.Where(actor =>
            actor.Enabled && actor.Kind == ActorKind.PlayerSpawn &&
            string.Equals(actor.Name, PlayerSpawnName, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (spawns.Length != 1)
            throw new InvalidDataException($"В {LevelName} должна быть одна активная точка PlayerSpawn «{PlayerSpawnName}».");

        EnvironmentSettings environment = EnvironmentSettings.Load(level.Directory, assets);
        return new MainMenuScene(level, environment, spawns[0].Position, spawns[0].Yaw);
    }
}
