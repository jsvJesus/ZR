using System.Diagnostics;
using System.Numerics;
using Runtime.Gameplay.Loot;
using Runtime.Viewport.Scene;
using ZoneReborn.World.Actors;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Scene;

namespace Runtime.Viewport
{
    public sealed partial class Dx11Renderer
    {
        private const int MaximumLootPreviews = 256;

        private const float LootPreviewDistance = 120f;

        private AssetPaths? _lootPreviewAssets;

        private SceneData? _lootPreviewScene;

        private SceneRenderer? _lootPreviewRenderer;

        private bool _lootPreviewVisible;

        private IReadOnlyList<LootVisual>? _worldLootVisuals;

        internal void SetWorldLootVisuals(
            IReadOnlyList<LootVisual>? visuals)
        {
            _worldLootVisuals = visuals;
        }

        private void SetLootPreviewLevel(AssetPaths? assets)
        {
            DisposeLootPreview();

            _lootPreviewAssets = assets;
        }

        private IEnumerable<LootVisual> ReadEditorLootVisuals()
        {
            if (_actorDocument == null)
            {
                yield break;
            }

            foreach (LevelActor actor in _actorDocument.Actors)
            {
                if (!actor.Enabled ||
                    (!actor.IsLootSource && actor.Kind != ActorKind.MobSpawn))
                {
                    continue;
                }

                if (actor.Kind != ActorKind.LootSpawn)
                {
                    string model = actor.InteractionModel;

                    if (actor.IsGatherable &&
                        string.IsNullOrWhiteSpace(model) &&
                        actor.Loot.FirstOrDefault() is { } resource)
                    {
                        model = _lootItemCatalog?.Items
                            .FirstOrDefault(
                                item => item.TypeId ==
                                        resource.TypeId)
                            ?.ModelPath ?? "";
                    }

                    if (!string.IsNullOrWhiteSpace(model))
                    {
                        yield return new LootVisual(
                            actor.Id,
                            model,
                            actor.Position,
                            actor.Yaw);
                    }

                    continue;
                }

                foreach (LootSpawnLocation location
                         in actor.LootLocations)
                {
                    LootSpawnEntry? entry =
                        location.Loot?.FirstOrDefault();

                    if (entry == null)
                    {
                        continue;
                    }

                    ActorItemDefinition? item =
                        _lootItemCatalog?.Items.FirstOrDefault(
                            definition =>
                                definition.TypeId ==
                                entry.TypeId &&
                                definition.Category ==
                                entry.Category);

                    if (item == null ||
                        string.IsNullOrWhiteSpace(item.ModelPath))
                    {
                        continue;
                    }

                    yield return new LootVisual(
                        location.Id,
                        item.ModelPath,
                        location.GetWorldPosition(actor),
                        actor.Yaw);
                }
            }
        }

        private void RenderLootPreview(
            FreeCamera camera,
            Matrix4x4 viewProjection,
            float farPlane)
        {
            _lootPreviewVisible = false;

            if (!_lootPreviewEnabled ||
                _lootPreviewAssets == null)
            {
                return;
            }

            _lootPreviewScene ??= new SceneData(
                _lootPreviewAssets,
                []);

            while (_lootPreviewScene.Warnings.TryDequeue(
                       out string? warning))
            {
                Trace.TraceWarning(
                    $"Loot preview: {warning}");
            }

            float distance = Math.Min(
                LootPreviewDistance,
                farPlane);

            float distanceSquared =
                distance * distance;

            IEnumerable<LootVisual> source =
                _worldLootVisuals ??
                ReadEditorLootVisuals();

            var candidates = source
                .Where(candidate =>
                    Vector3.DistanceSquared(
                        candidate.Position,
                        camera.Position) <= distanceSquared)

                .OrderBy(candidate =>
                    Vector3.DistanceSquared(
                        candidate.Position,
                        camera.Position))

                .Take(MaximumLootPreviews);

            var instances = new List<SceneInstance>();

            foreach (LootVisual candidate in candidates)
            {
                string modelPath = candidate.ModelPath;

                if (string.IsNullOrWhiteSpace(modelPath))
                {
                    continue;
                }

                if (!_lootPreviewScene.Models.TryGet(
                        modelPath,
                        out SceneModel geometry))
                {
                    _lootPreviewScene.Models.Request(
                        modelPath);

                    continue;
                }

                Matrix4x4 rotation =
                    Matrix4x4.CreateRotationY(
                        candidate.Yaw);

                SceneBounds rotatedBounds =
                    geometry.Bounds.Transform(rotation);

                Vector3 position = candidate.Position;

                position.Y -= rotatedBounds.Minimum.Y;

                Matrix4x4 world =
                    rotation *
                    Matrix4x4.CreateTranslation(position);

                if (!Matrix4x4.Invert(
                        world,
                        out Matrix4x4 inverse))
                {
                    continue;
                }

                var instance = new SceneInstance(
                    modelPath,
                    world,
                    inverse,
                    geometry.Bounds.Transform(world),
                    false)
                {
                    Id = $"world-loot/{candidate.Id:N}",

                    LocalBounds = geometry.Bounds,

                    VisualLocalBounds = geometry.Bounds,

                    FollowTerrain = false
                };

                instances.Add(instance);
            }

            if (instances.Count == 0)
            {
                return;
            }

            _lootPreviewRenderer ??= new SceneRenderer(
                _device,
                _context,
                _lootPreviewAssets,
                _lootPreviewScene);

            _lootPreviewRenderer.SetTransientInstances(
                instances);

            _lootPreviewRenderer.Render(
                camera,
                viewProjection,
                farPlane);

            _lootPreviewVisible = true;
        }

        private void RenderLootPreviewTransparency(
            FreeCamera camera,
            Matrix4x4 viewProjection)
        {
            if (!_lootPreviewVisible)
            {
                return;
            }

            _lootPreviewRenderer?.RenderTransparent(
                camera,
                viewProjection);
        }

        private void DisposeLootPreview()
        {
            _lootPreviewRenderer?.Dispose();

            _lootPreviewRenderer = null;
            _lootPreviewScene = null;
            _lootPreviewAssets = null;
            _lootPreviewVisible = false;
            _worldLootVisuals = null;
        }
    }
}
