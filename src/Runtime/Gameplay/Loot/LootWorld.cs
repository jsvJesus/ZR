using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using ZoneReborn.World.Actors;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Characters;
using ZoneReborn.World.Items;
using ZoneReborn.World.Items.Inventory;
using ZoneReborn.World.Scene;

namespace Runtime.Gameplay.Loot
{
    internal sealed class LootWorld
    {
        public const float InteractionDistance = 2.5f;

        private const int DroppedLifetimeSeconds = 1800;

        private readonly ItemDatabase _database;

        private readonly AssetPaths _assets;

        private readonly List<LootNode> _nodes = [];

        private readonly Dictionary<int, string> _models = new();

        private readonly Dictionary<int, SceneModel> _weaponBodies = new();

        private double _time;

        public LootWorld(
            ActorDocument document,
            ItemDatabase database,
            AssetPaths assets)
        {
            _database = database;
            _assets = assets;

            foreach (LevelActor actor in document.Actors)
            {
                if (!actor.Enabled || !actor.IsLootSource)
                {
                    continue;
                }

                if (actor.Kind == ActorKind.LootSpawn)
                {
                    foreach (LootSpawnLocation location
                             in actor.LootLocations)
                    {
                        if (location.Loot is not { Count: > 0 })
                        {
                            continue;
                        }

                        AddSource(
                            actor,
                            location.GetWorldPosition(actor),
                            location.Loot);
                    }

                    continue;
                }

                AddSource(
                    actor,
                    actor.Position,
                    actor.Loot);
            }
        }

        private void AddSource(
            LevelActor actor,
            Vector3 position,
            IReadOnlyList<LootSpawnEntry> entries)
        {
            var node = new LootNode
            {
                Kind = actor.Kind,
                Name = actor.Name,
                Position = position,
                Yaw = actor.Yaw,

                ModelPath = actor.InteractionModel,

                Radius = actor.Kind == ActorKind.LootSpawn
                    ? 0.28f
                    : Math.Clamp(actor.Radius, 0.1f, 2f),

                SearchSeconds = actor.SearchSeconds,

                RespawnSeconds = actor.RespawnSeconds,

                Entries = entries.ToArray()
            };

            _nodes.Add(node);

            GenerateLoot(node);
        }

        private void GenerateLoot(LootNode node)
        {
            var generated = new List<ItemInstance>();

            node.IsSearched = false;

            node.RespawnAt = double.PositiveInfinity;

            foreach (LootSpawnEntry entry in node.Entries)
            {
                if (entry.Chance <= 0m ||
                    Random.Shared.NextDouble() * 100d >=
                    (double)entry.Chance)
                {
                    continue;
                }

                if (!_database.TryGet(
                        entry.TypeId,
                        out ItemDefinition? definition) ||
                    definition == null ||
                    !definition.IsSpawnable)
                {
                    continue;
                }

                int minimum = Math.Clamp(
                    entry.MinCount,
                    1,
                    10000);

                int maximum = Math.Clamp(
                    entry.MaxCount,
                    minimum,
                    10000);

                int count = Random.Shared.Next(
                    minimum,
                    maximum + 1);

                int stackSize =
                    definition.Class == ItemClass.Weapon ||
                    WeaponModuleRules.IsMagazine(definition)
                        ? 1
                        : Math.Max(1, definition.MaxStack);

                while (count > 0)
                {
                    int quantity = Math.Min(
                        count,
                        stackSize);

                    try
                    {
                        generated.Add(
                            ItemInstance.Create(
                                _database,
                                definition.TypeId,
                                quantity));
                    }
                    catch (Exception exception)
                        when (exception is InvalidOperationException
                            or ArgumentException)
                    {
                        Trace.TraceWarning(
                            $"Loot {entry.TypeId}: " +
                            exception.Message);

                        break;
                    }

                    count -= quantity;
                }
            }

            node.Storage = PlayerInventory.CreateLootStorage(_database, node.Id, generated);
            node.Touch();

            if (node.Items.Count == 0)
            {
                ScheduleRespawn(node);
            }
        }

        private void ScheduleRespawn(LootNode node)
        {
            if (node.IsDropped ||
                node.RespawnSeconds <= 0 ||
                !double.IsPositiveInfinity(node.RespawnAt))
            {
                return;
            }

            node.RespawnAt =
                _time + node.RespawnSeconds;
        }

        public void Update(float deltaTime)
        {
            if (!float.IsFinite(deltaTime) ||
                deltaTime <= 0f)
            {
                return;
            }

            _time += deltaTime;

            for (int index = _nodes.Count - 1;
                 index >= 0;
                 index--)
            {
                LootNode node = _nodes[index];

                if (node.IsDropped)
                {
                    if (node.Items.Count == 0 ||
                        _time >= node.ExpiresAt)
                    {
                        _nodes.RemoveAt(index);
                    }

                    continue;
                }

                if (node.Items.Count == 0 &&
                    _time >= node.RespawnAt)
                {
                    GenerateLoot(node);
                }
            }
        }

        public bool Contains(LootNode node)
        {
            return _nodes.Contains(node);
        }

        public bool IsInRange(
            LootNode node,
            Vector3 playerPosition)
        {
            Vector3 playerCenter =
                playerPosition + Vector3.UnitY * 0.8f;

            return Vector3.DistanceSquared(
                playerCenter,
                node.InteractionCenter) <=
                InteractionDistance * InteractionDistance;
        }

        public LootNode? Pick(
            Vector3 origin,
            Vector3 direction,
            Vector3 playerPosition,
            float maximumDistance)
        {
            if (direction.LengthSquared() < 0.00001f)
            {
                return null;
            }

            direction = Vector3.Normalize(direction);

            LootNode? selected = null;

            float nearest = maximumDistance;

            foreach (LootNode node in _nodes)
            {
                if (!node.CanInteract ||
                    !IsInRange(node, playerPosition))
                {
                    continue;
                }

                if (!IntersectSphere(
                        origin,
                        direction,
                        node.InteractionCenter,
                        node.Radius,
                        out float distance))
                {
                    continue;
                }

                if (distance < 0f || distance > nearest)
                {
                    continue;
                }

                selected = node;
                nearest = distance;
            }

            return selected;
        }

        private static bool IntersectSphere(
            Vector3 origin,
            Vector3 direction,
            Vector3 center,
            float radius,
            out float distance)
        {
            Vector3 offset = origin - center;

            float b = Vector3.Dot(offset, direction);

            float c =
                Vector3.Dot(offset, offset) -
                radius * radius;

            float discriminant = b * b - c;

            distance = 0f;

            if (discriminant < 0f)
            {
                return false;
            }

            float root = MathF.Sqrt(discriminant);

            float near = -b - root;
            float far = -b + root;

            if (far < 0f)
            {
                return false;
            }

            distance = Math.Max(0f, near);

            return true;
        }

        public bool TryTake(
            LootNode node,
            Guid instanceId,
            PlayerInventory inventory)
        {
            if (!Contains(node))
            {
                return false;
            }

            if ((node.IsContainer || node.IsGatherable) &&
                !node.IsSearched)
            {
                return false;
            }

            if (!node.Storage.TryTransferTo(inventory, instanceId,
                    node.Storage.Revision, inventory.Revision))
                return false;

            node.Touch();

            if (node.Items.Count == 0)
            {
                ScheduleRespawn(node);
            }

            return true;
        }

        public int TakeAll(
            LootNode node,
            PlayerInventory inventory)
        {
            if (!Contains(node) || ((node.IsContainer || node.IsGatherable) && !node.IsSearched))
                return 0;

            int count = node.Items.Count;
            if (!node.Storage.TryTransferAllTo(inventory, node.Storage.Revision, inventory.Revision))
                return 0;

            node.Touch();
            ScheduleRespawn(node);
            return count;
        }

        public void Drop(
            ItemInstance item,
            Vector3 position,
            float yaw)
        {
            var node = new LootNode
            {
                Kind = ActorKind.LootSpawn,

                Name = _database.Get(item.TypeId).Name,

                Position = position,
                Yaw = yaw,
                Radius = 0.28f,

                IsDropped = true,

                ExpiresAt =
                    _time + DroppedLifetimeSeconds
            };

            node.Storage = PlayerInventory.CreateLootStorage(_database, node.Id, [item]);

            _nodes.Add(node);
        }

        private string GetModelPath(int typeId)
        {
            if (_models.TryGetValue(
                    typeId,
                    out string? cached))
            {
                return cached;
            }

            var definition = _database.Get(typeId);
            string path = definition.ResolveWorldModel(_assets);

            if (definition.Class == ItemClass.Weapon && !string.IsNullOrWhiteSpace(path))
            {
                try
                {
                    if (CharacterLoader.ReadWorldWeaponBody(_assets, _database, definition, path) is { } body)
                    {
                        _weaponBodies[typeId] = body;
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or JsonException)
                {
                    Trace.TraceWarning($"Оружие {typeId} ({path}): {ex.Message}");
                }
            }

            _models[typeId] = path;

            return path;
        }

        // ItemInstance is immutable. A swap creates a new key, and a picked-up item
        // does not keep its cached placement alive after leaving the inventory.
        private readonly ConditionalWeakTable<ItemInstance, (string Model, Matrix4x4 Transform)[]> _modules = new();

        private (string Model, Matrix4x4 Transform)[] LoadModules(ItemInstance item)
        {
            string path = GetModelPath(item.TypeId);
            try
            {
                return CharacterLoader.ReadWorldModules(_assets, _database, item, path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or JsonException)
            {
                Trace.TraceWarning($"Оружие {item.TypeId} ({path}): {ex.Message}");
                return [];
            }
        }

        public IReadOnlyList<LootVisual> GetVisuals()
        {
            var result = new List<LootVisual>();

            foreach (LootNode node in _nodes)
            {
                if (!node.IsContainer &&
                    node.Items.Count == 0)
                {
                    continue;
                }

                string path = node.ModelPath;

                if (node.IsGroundItem ||
                    (node.IsGatherable &&
                     string.IsNullOrWhiteSpace(path)))
                {
                    path = node.Items.Count > 0
                        ? GetModelPath(node.Items[0].TypeId)
                        : "";
                }

                if (string.IsNullOrWhiteSpace(path))
                {
                    continue;
                }

                result.Add(new LootVisual(
                    node.Id,
                    path,
                    node.Position,
                    node.Yaw)
                {
                    WeaponBody = node.IsGroundItem
                        ? _weaponBodies.GetValueOrDefault(node.Items[0].TypeId)
                        : null,
                    Modules = node.IsGroundItem && node.Items[0].WeaponModules.Count > 0
                        ? _modules.GetValue(node.Items[0], LoadModules)
                        : []
                });
            }

            return result;
        }
    }
}
