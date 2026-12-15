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
                // Keep the filtered body distinct from the raw model used by editor previews.
                string modelPath = candidate.WeaponBody?.File ?? candidate.ModelPath;

                if (string.IsNullOrWhiteSpace(modelPath))
                {
                    continue;
                }

                if (!_lootPreviewScene.Models.TryGet(
                        modelPath,
                        out SceneModel geometry))
                {
                    if (candidate.WeaponBody == null)
                    {
                        _lootPreviewScene.Models.Request(modelPath);
                        continue;
                    }

                    geometry = candidate.WeaponBody;
                    _lootPreviewScene.Models.Store(geometry);
                }

                Matrix4x4 rotation =
                    Matrix4x4.CreateRotationY(
                        candidate.Yaw);

                float minimumY = geometry.Bounds.Transform(rotation).Minimum.Y;
                foreach (var module in candidate.Modules)
                {
                    if (_lootPreviewScene.Models.TryGet(module.Model, out SceneModel part))
                    {
                        minimumY = Math.Min(minimumY,
                            part.Bounds.Transform(module.Transform * rotation).Minimum.Y);
                    }
                    else
                    {
                        _lootPreviewScene.Models.Request(module.Model);
                    }
                }

                Vector3 position = candidate.Position;
                position.Y -= minimumY;
                Matrix4x4 world = rotation * Matrix4x4.CreateTranslation(position);
                string id = $"world-loot/{candidate.Id:N}";
                AddInstance(modelPath, geometry, world, id);

                for (int i = 0; i < candidate.Modules.Length; i++)
                {
                    var module = candidate.Modules[i];
                    if (_lootPreviewScene.Models.TryGet(module.Model, out SceneModel part))
                    {
                        AddInstance(module.Model, part, module.Transform * world, $"{id}/module/{i}");
                    }
                }
            }

            void AddInstance(string path, SceneModel model, Matrix4x4 transform, string id)
            {
                if (!Matrix4x4.Invert(transform, out Matrix4x4 inverse))
                {
                    return;
                }

                instances.Add(new SceneInstance(path, transform, inverse, model.Bounds.Transform(transform), false)
                {
                    Id = id,
                    LocalBounds = model.Bounds,
                    VisualLocalBounds = model.Bounds,
                    FollowTerrain = false
                });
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
