using System.Numerics;
using Runtime.Gameplay.Loot;
using Runtime.UI.Inventory;
using Runtime.Audio;
using ZoneReborn.World.Items;
using ZoneReborn.World.Items.Inventory;

namespace Runtime.Viewport
{
    public sealed partial class DxViewportHost
    {
        private const int KeyInteract = 0x46;

        private LootWorld? _lootWorld;

        private LootNode? _interactionTarget;

        private LootNode? _searchTarget;

        private LootNode? _openedLoot;

        private float _searchElapsed;

        private float _lootNoticeTime;

        private string _lootNotice = "";

        private FmodInteractionAudio? _interactionAudio;
        private LootInteractionView? _interactionView;

        public event Action<string>? InteractionSoundRequested;

        private bool CanInteractWithWorld =>
            IsPlaying &&
            !IsStarting &&
            !IsCharacterEditing &&
            !IsPlayInspecting &&
            !HasInteractiveWidgets &&
            !IsUsingItem &&
            !IsEquipmentChanging &&
            _pendingWeaponReload == null &&
            _playerStats?.IsAlive == true &&
            _player != null &&
            _inventory != null;

        private void ReleaseWorldLoot()
        {
            _lootWorld = null;
            _openedLoot = null;
            _interactionTarget = null;
            _interactionView = null;
            _lootNotice = "";
            _lootNoticeTime = 0f;
            _interactionAudio?.Dispose();
            _interactionAudio = null;

            CancelLootSearch();

            _renderer?.SetWorldLootVisuals(null);
        }

        private void PlayInteractionSound(string name)
        {
            _interactionAudio?.Play(name);

            InteractionSoundRequested?.Invoke(name);
        }

        private void ShowLootNotice(string message)
        {
            _lootNotice = message;
            _lootNoticeTime = 2f;
        }

        private void CancelLootSearch()
        {
            _searchTarget = null;
            _searchElapsed = 0f;
        }

        private LootNode? ReadInteractionTarget()
        {
            if (_lootWorld == null ||
                _player == null ||
                _orbit == null ||
                _surface == null)
            {
                return null;
            }

            Vector3 direction =
                Vector3.Normalize(_orbit.LookDirection);

            Vector3 origin = _player.ViewRayOrigin(
                _orbit.CameraPosition,
                direction);

            float distance = 15f;

            if (_surface.RaycastScene(
                    origin,
                    direction,
                    distance,
                    out float objectDistance))
            {
                distance = Math.Min(
                    distance,
                    objectDistance);
            }

            if (_renderer != null &&
                _renderer.PickTerrain(
                    origin,
                    direction,
                    out Vector3 groundTarget,
                    maximumDistance: distance))
            {
                float groundDistance = Vector3.Dot(
                    groundTarget - origin,
                    direction);

                if (groundDistance >= 0f)
                {
                    distance = Math.Min(
                        distance,
                        groundDistance);
                }
            }

            return _lootWorld.Pick(
                origin,
                direction,
                _player.Position,
                distance);
        }

        private void UpdateWorldLoot(float deltaTime)
        {
            _lootWorld?.Update(deltaTime);
            _interactionAudio?.Update();
            _renderer?.SetWorldLootVisuals(
                _lootWorld?.GetVisuals() ?? []);

            _lootNoticeTime = Math.Max(
                0f,
                _lootNoticeTime - deltaTime);

            if (_openedLoot != null &&
                (!IsInventoryOpen ||
                 _playerStats?.IsAlive != true ||
                 _player == null ||
                 _lootWorld == null ||
                 !_lootWorld.Contains(_openedLoot) ||
                 !_lootWorld.IsInRange(
                     _openedLoot,
                     _player.Position)))
            {
                _openedLoot = null;

                if (IsInventoryOpen)
                {
                    SetInventoryOpen(false);
                }
            }

            if (!CanInteractWithWorld)
            {
                _interactionTarget = null;
                _interactionView = null;

                CancelLootSearch();

                return;
            }

            _interactionTarget =
                ReadInteractionTarget();

            if (_searchTarget != null)
            {
                if (!ReferenceEquals(
                        _searchTarget,
                        _interactionTarget) ||
                    _fireHeld ||
                    _jumpRequested)
                {
                    CancelLootSearch();
                }
                else
                {
                    _searchElapsed += deltaTime;

                    float duration = Math.Max(
                        0.01f,
                        _searchTarget.SearchSeconds);

                    if (_searchElapsed >= duration)
                    {
                        FinishLootSearch();
                    }
                    else
                    {
                        _interactionView =
                            new LootInteractionView(
                                _searchTarget.Name,

                                _searchTarget.IsGatherable
                                    ? "Сбор"
                                    : "Обыск",

                                true,

                                Math.Clamp(
                                    _searchElapsed / duration,
                                    0f,
                                    1f));

                        return;
                    }
                }
            }

            if (HasInteractiveWidgets)
            {
                _interactionView = null;

                return;
            }

            if (_lootNoticeTime > 0f)
            {
                _interactionView = new LootInteractionView(
                    _lootNotice,
                    "",
                    false,
                    0f);

                return;
            }

            _interactionView =
                BuildInteractionView(_interactionTarget);
        }

        private LootInteractionView? BuildInteractionView(
            LootNode? node)
        {
            if (node == null || _inventory == null)
            {
                return null;
            }

            string name = node.Name;

            if (node.IsGroundItem &&
                node.Items.FirstOrDefault() is { } item)
            {
                name = _inventory
                    .GetDefinition(item.TypeId)
                    .Name;

                if (item.Quantity > 1)
                {
                    name += $" ×{item.Quantity}";
                }
            }

            string action = node.IsGroundItem
                ? "Подобрать"
                : node.IsGatherable
                    ? "Собрать"
                    : node.IsSearched
                        ? "Открыть"
                        : "Обыскать";

            return new LootInteractionView(
                name,
                action,
                false,
                0f);
        }

        private bool HandleWorldInteractionInput(
            uint message,
            nint wParam,
            nint lParam)
        {
            if ((int)wParam != KeyInteract ||
                !IsPlaying ||
                IsCharacterEditing ||
                IsPlayInspecting)
            {
                return false;
            }

            if (message is WmKeyUp or WmSysKeyUp)
            {
                return true;
            }

            if (message != WmKeyDown)
            {
                return false;
            }

            bool firstPress =
                (lParam.ToInt64() & (1L << 30)) == 0;

            if (firstPress && CanInteractWithWorld)
            {
                InteractWithWorld();
            }

            return true;
        }

        private void InteractWithWorld()
        {
            if (_inventory == null ||
                _lootWorld == null)
            {
                return;
            }

            if (_searchTarget != null)
            {
                CancelLootSearch();

                return;
            }

            LootNode? node = ReadInteractionTarget();

            if (node == null)
            {
                return;
            }

            if (node.IsGroundItem)
            {
                ItemInstance? item =
                    node.Items.FirstOrDefault();

                if (item == null)
                {
                    return;
                }

                if (_lootWorld.TryTake(
                        node,
                        item.InstanceId,
                        _inventory))
                {
                    PlayInteractionSound("pickup");
                }
                else
                {
                    ShowLootNotice(
                        "Недостаточно места в инвентаре");
                }

                return;
            }

            if (node.IsSearched)
            {
                if (node.IsGatherable)
                {
                    CollectResource(node);
                }
                else
                {
                    OpenLootContainer(node);
                }

                return;
            }

            _searchTarget = node;
            _searchElapsed = 0f;

            PlayInteractionSound(
                node.IsGatherable
                    ? "gather_start"
                    : "search_start");

            if (node.SearchSeconds <= 0f)
            {
                FinishLootSearch();
            }
        }

        private void FinishLootSearch()
        {
            LootNode? node = _searchTarget;

            CancelLootSearch();

            if (node == null)
            {
                return;
            }

            node.IsSearched = true;

            node.Touch();

            PlayInteractionSound(
                node.IsGatherable
                    ? "gather_finish"
                    : "search_finish");

            if (node.IsGatherable)
            {
                CollectResource(node);
            }
            else
            {
                OpenLootContainer(node);
            }
        }

        private bool CanReachWater()
        {
            if (_player is not { Grounded: true } player ||
                _level?.TerrainDocument is not { } terrain)
                return false;

            // Check the actual wet surface, including the shoreline, within arm's reach.
            const float reach = 1.5f;
            Vector3 position = player.Position;
            foreach (var water in terrain.WaterBodies)
            {
                if (MathF.Abs(position.Y - water.SurfaceHeight) > reach ||
                    MathF.Abs(position.X - water.CenterX) > water.RadiusX + reach ||
                    MathF.Abs(position.Z - water.CenterZ) > water.RadiusZ + reach)
                    continue;

                for (int x = -6; x <= 6; x++)
                for (int z = -6; z <= 6; z++)
                {
                    var point = new Vector3(position.X + x * 0.25f, water.SurfaceHeight, position.Z + z * 0.25f);
                    if (Vector3.DistanceSquared(point, position) <= reach * reach &&
                        water.Contains(point.X, point.Z) && terrain.Descriptor.Contains(point.X, point.Z) &&
                        terrain.SampleWaterTerrainHeight(point.X, point.Z) < water.SurfaceHeight)
                        return true;
                }
            }
            return false;
        }

        private void CollectResource(LootNode node)
        {
            if (_lootWorld == null ||
                _inventory == null)
            {
                return;
            }

            if (_lootWorld.TakeAll(
                    node,
                    _inventory) > 0)
            {
                PlayInteractionSound("pickup");
            }
            else
            {
                ShowLootNotice(
                    "Недостаточно места в инвентаре");
            }
        }

        private void OpenLootContainer(LootNode node)
        {
            if (!node.IsContainer ||
                !node.IsSearched)
            {
                return;
            }

            SetInventoryOpen(true);

            if (IsInventoryOpen)
            {
                _openedLoot = node;

                PlayInteractionSound("container_open");
            }
        }

        private bool TryGetDropPosition(
            out Vector3 position)
        {
            position = default;

            if (_player == null ||
                _surface == null)
            {
                return false;
            }

            Vector3 origin =
                _player.Position +
                Vector3.UnitY * 0.5f;

            Vector3 direction = -Vector3.UnitY;

            float distance = 2f;

            bool found = false;

            if (_surface.RaycastScene(
                    origin,
                    direction,
                    distance,
                    out float objectDistance))
            {
                distance = objectDistance;

                found = true;
            }

            if (_renderer != null &&
                _renderer.PickTerrain(
                    origin,
                    direction,
                    out Vector3 terrainPoint,
                    maximumDistance: distance))
            {
                distance = Vector3.Distance(
                    origin,
                    terrainPoint);

                found = true;
            }

            if (!found)
            {
                return false;
            }

            position = origin +
                       direction * distance;

            return true;
        }

        private InventoryCommandResult ExecuteLootCommand(
            PlayerInventory inventory,
            InventoryCommand command)
        {
            bool success = false;

            string error =
                "Не удалось выполнить действие.";

            if (_lootWorld == null ||
                _player == null ||
                command.Revision != inventory.Revision)
            {
                return new InventoryCommandResult(
                    command.RequestId,
                    false,
                    inventory.Revision,
                    "Игровое состояние изменилось.");
            }

            switch (command.Action)
            {
                case "dropItem":
                {
                    ItemInstance? item =
                        inventory.Find(command.SourceId);

                    if (item == null ||
                        !inventory.Backpack.Any(
                            value => value.InstanceId ==
                                     item.InstanceId))
                    {
                        error = "Предмет отсутствует в инвентаре.";

                        break;
                    }

                    ItemDefinition definition =
                        inventory.GetDefinition(item.TypeId);

                    if (!definition.DropOnDeath ||
                        PlayerInventory.IsAppearanceOnly(definition))
                    {
                        error = "Предмет нельзя выбросить.";

                        break;
                    }

                    if (!TryGetDropPosition(
                            out Vector3 position))
                    {
                        error = "Нет подходящей поверхности.";

                        break;
                    }

                    if (inventory.TryRemove(
                            item.InstanceId,
                            out ItemInstance? removed) &&
                        removed != null)
                    {
                        _lootWorld.Drop(
                            removed,
                            position,
                            _player.Yaw);

                        PlayInteractionSound("drop");

                        success = true;
                    }

                    break;
                }

                case "takeLoot":
                case "takeAllLoot":
                {
                    LootNode? node = _openedLoot;

                    if (node == null ||
                        !node.IsSearched ||
                        command.TargetId != node.Id ||
                        command.LootRevision != node.Revision ||
                        command.SourceStorageId != node.Id ||
                        command.DestinationStorageId != inventory.StorageId ||
                        !_lootWorld.Contains(node) ||
                        !_lootWorld.IsInRange(
                            node,
                            _player.Position))
                    {
                        error = "Контейнер недоступен.";

                        break;
                    }

                    success = command.Action == "takeLoot"
                        ? _lootWorld.TryTake(
                            node,
                            command.SourceId,
                            inventory)
                        : _lootWorld.TakeAll(
                            node,
                            inventory) > 0;

                    if (success)
                    {
                        PlayInteractionSound("pickup");
                    }
                    else
                    {
                        error = command.Action == "takeAllLoot" && node.Items.Count > 0
                            ? "Не всё помещается. Вещи остались в контейнере."
                            : "Нет предметов или свободного места.";
                    }

                    break;
                }
            }

            return new InventoryCommandResult(
                command.RequestId,
                success,
                inventory.Revision,
                success ? "" : error);
        }
    }
}
