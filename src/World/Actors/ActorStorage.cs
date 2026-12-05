using ZoneReborn.World.Levels.Storage;

namespace ZoneReborn.World.Actors
{
    public static class ActorStorage
    {
        public const string FileName = "actors.json";

        public static async Task<ActorDocument> LoadAsync(
            string directory,
            CancellationToken cancellationToken = default)
        {
            string path = Path.Combine(directory, FileName);

            if (!File.Exists(path))
            {
                return new ActorDocument();
            }

            var document = await LevelJson.ReadAsync<ActorDocument>(
                path,
                cancellationToken);

            Validate(document);

            MigrateLootLocations(document);

            return document;
        }

        private static void MigrateLootLocations(ActorDocument document)
        {
            bool changed = false;

            foreach (LevelActor actor in document.Actors)
            {
                if (actor.Kind != ActorKind.LootSpawn)
                {
                    continue;
                }

                for (int index = 0;
                     index < actor.LootLocations.Count;
                     index++)
                {
                    LootSpawnLocation location =
                        actor.LootLocations[index];

                    if (location.Loot != null)
                    {
                        continue;
                    }

                    location.Loot = [];

                    if (actor.Loot.Count > 0)
                    {
                        LootSpawnEntry entry =
                            actor.Loot[index % actor.Loot.Count];

                        location.Loot.Add(new LootSpawnEntry
                        {
                            TypeId = entry.TypeId,
                            Category = entry.Category,
                            Chance = entry.Chance,
                            Rarity = entry.Rarity,
                            MinCount = entry.MinCount,
                            MaxCount = entry.MaxCount
                        });
                    }

                    changed = true;
                }
            }

            if (changed)
            {
                document.Touch();
            }
        }

        public static async Task SaveAsync(
            string directory,
            ActorDocument document,
            CancellationToken cancellationToken = default)
        {
            Validate(document);

            long revision = document.Revision;

            string path = Path.Combine(directory, FileName);

            string temporary = Path.Combine(
                directory,
                $".actors-{Guid.NewGuid():N}.tmp");

            try
            {
                await LevelJson.WriteAsync(
                    temporary,
                    document,
                    cancellationToken);

                cancellationToken.ThrowIfCancellationRequested();

                File.Move(temporary, path, true);

                document.MarkSaved(revision);
            }
            finally
            {
                if (File.Exists(temporary))
                {
                    File.Delete(temporary);
                }
            }
        }

        private static void Validate(ActorDocument document)
        {
            if (document.Version != 1 || document.Actors == null)
            {
                throw new InvalidDataException(
                    "Неподдерживаемый формат акторов.");
            }

            var ids = new HashSet<Guid>();

            foreach (LevelActor actor in document.Actors)
            {
                if (actor == null ||
                    actor.Id == Guid.Empty ||
                    !ids.Add(actor.Id) ||
                    !Enum.IsDefined(actor.Kind) ||
                    string.IsNullOrWhiteSpace(actor.Name) ||
                    !float.IsFinite(actor.X) ||
                    !float.IsFinite(actor.Y) ||
                    !float.IsFinite(actor.Z) ||
                    !float.IsFinite(actor.Yaw) ||
                    !float.IsFinite(actor.Radius) ||
                    !float.IsFinite(actor.SearchSeconds) ||
                    actor.SearchSeconds is < 0f or > 300f ||
                    MathF.Abs(actor.X) > 10000000f ||
                    MathF.Abs(actor.Y) > 10000000f ||
                    MathF.Abs(actor.Z) > 10000000f ||
                    MathF.Abs(actor.Yaw) > MathF.Tau ||
                    actor.Radius < 0.1f ||
                    actor.Radius > 100f ||
                    actor.Count is < 1 or > 1000 ||
                    actor.RespawnSeconds is < 0 or > 604800 ||
                    actor.Loot == null)
                {
                    throw new InvalidDataException(
                        "Некорректные параметры актора.");
                }

                if (actor.LootLocations == null ||
                    actor.LootLocations.Count > 256 ||
                    !ActorItemCatalog.Categories.Contains(actor.LootCategory))
                {
                    throw new InvalidDataException(
                        $"Некорректный LootSpawn: {actor.Name}.");
                }

                var locationIds = new HashSet<Guid>();

                foreach (LootSpawnLocation location in actor.LootLocations)
                {
                    if (location == null ||
                        location.Id == Guid.Empty ||
                        !locationIds.Add(location.Id) ||
                        !float.IsFinite(location.X) ||
                        !float.IsFinite(location.Y) ||
                        !float.IsFinite(location.Z) ||
                        MathF.Abs(location.X) > 20000000f ||
                        MathF.Abs(location.Y) > 20000000f ||
                        MathF.Abs(location.Z) > 20000000f)
                    {
                        throw new InvalidDataException(
                            $"Некорректная позиция лута: {actor.Name}.");
                    }
                }

                foreach (LootSpawnEntry entry in actor.Loot.Concat(
                             actor.LootLocations.SelectMany(
                                 location => location.Loot ?? [])))
                {
                    if (entry == null ||
                        entry.TypeId <= 0 ||
                        string.IsNullOrWhiteSpace(entry.Category) ||
                        entry.Chance is < 0 or > 100 ||
                        !Enum.IsDefined(entry.Rarity) ||
                        entry.MinCount < 1 ||
                        entry.MaxCount < entry.MinCount ||
                        entry.MaxCount > 10000)
                    {
                        throw new InvalidDataException(
                            $"Некорректный лут актора {actor.Name}.");
                    }
                }
            }
        }
    }
}
