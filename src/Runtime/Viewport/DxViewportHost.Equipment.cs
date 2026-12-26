using System.Diagnostics;
using Runtime.UI.Inventory;
using ZoneReborn.World.Characters;
using ZoneReborn.World.Characters.Locomotion;
using ZoneReborn.World.Items;
using ZoneReborn.World.Items.Inventory;
using ZoneReborn.World.Items.Weapons;

namespace Runtime.Viewport
{
    public sealed partial class DxViewportHost
    {
        private Guid? _activeInventoryWeaponId;
        private InventoryAppearance? _displayedInventoryAppearance;
        private bool _inventoryAppearanceRefreshRequested;
        private long _inventoryAppearanceRetryAt;

        private PendingEquipmentChange?
            _pendingEquipmentChange;

        public bool IsEquipmentChanging =>
            _pendingEquipmentChange != null;

        public Guid? ActiveInventoryWeaponId =>
            _activeInventoryWeaponId;

        public WeaponEffectiveStats? ActiveWeaponStats =>
            _activeInventoryWeaponId is Guid weaponId
                ? _inventory?.GetWeaponStats(weaponId)
                : null;

        private sealed record EquippedWeapon(
            EquipmentSlot Slot,
            Guid InstanceId,
            int TypeId,
            string ModuleSignature);

        private sealed record InventoryAppearance(
            int[] Clothing,
            int? RaisedHoodType,
            EquippedWeapon[] Weapons,
            EquippedWeapon? ActiveWeapon);

        private sealed class PendingEquipmentChange
        {
            public bool AllowClosedInventory { get; init; }

            public required PlayerInventory Inventory
            {
                get;
                init;
            }

            public required PlayerInventory Preview
            {
                get;
                init;
            }

            public required InventoryCommand Command
            {
                get;
                init;
            }

            public required InventoryAppearance Appearance
            {
                get;
                init;
            }

            public required CharacterLocomotion Player
            {
                get;
                init;
            }

            public required Dx11Renderer Renderer
            {
                get;
                init;
            }

            public required CharacterAsset PreviousAsset
            {
                get;
                init;
            }

            public required Task<CharacterAsset> Load
            {
                get;
                init;
            }

            public required CancellationTokenSource Cancellation
            {
                get;
                init;
            }

            public bool PreserveWeapon { get; init; }

            public bool WeaponWasRequested { get; init; }

            public bool HolsterStarted { get; set; }

            public long StartedAt { get; } =
                Stopwatch.GetTimestamp();

            public TaskCompletionSource<InventoryCommandResult>
                Completion { get; } = new(
                    TaskCreationOptions.RunContinuationsAsynchronously);
        }

        private static InventoryAppearance ReadInventoryAppearance(
            PlayerInventory inventory,
            Guid? previousActiveWeapon,
            Guid? preferredWeapon)
        {
            var equipment = inventory.CombatEquipment;

            var occupiedSlots = equipment
                .Where(pair =>
                    !EquipmentRules.IsWeaponSlot(pair.Key))
                .Select(pair =>
                    EquipmentRules.ToOriginalSlot(pair.Key))
                .ToHashSet();

            int[] equipmentClothing = equipment.Values
                .DistinctBy(item => item.InstanceId)
                .Where(item =>
                    inventory.GetDefinition(item.TypeId).Class ==
                    ItemClass.Cloth)
                .Select(item => item.TypeId)
                .ToArray();

            int[] customizationClothing = inventory.AppearanceTypes
                .Where(typeId =>
                {
                    ItemDefinition definition =
                        inventory.GetDefinition(typeId);

                    EquipmentSlot[] slots =
                        EquipmentRules.GetOriginalClothingSlots(
                            definition);

                    return !slots.Any(occupiedSlots.Contains);
                })
                .ToArray();

            int[] clothing = equipmentClothing
                .Concat(customizationClothing)
                .Distinct()
                .OrderBy(typeId => typeId)
                .ToArray();

            EquippedWeapon[] weapons = equipment
                .Where(pair =>
                    EquipmentRules.IsWeaponSlot(pair.Key))
                .OrderBy(pair => (int)pair.Key)
                .Select(pair =>
                    new EquippedWeapon(
                        pair.Key,
                        pair.Value.InstanceId,
                        pair.Value.TypeId,
                        string.Join(
                            ",",
                            pair.Value.WeaponModules
                                .OrderBy(module => module.Key)
                                .Select(module =>
                                    $"{(int)module.Key}:{module.Value.TypeId}"))))
                .ToArray();

            EquippedWeapon? active = null;

            if (preferredWeapon.HasValue)
            {
                active = weapons.FirstOrDefault(
                    weapon =>
                        weapon.InstanceId ==
                        preferredWeapon.Value);
            }

            if (active == null &&
                previousActiveWeapon.HasValue)
            {
                active = weapons.FirstOrDefault(
                    weapon =>
                        weapon.InstanceId ==
                        previousActiveWeapon.Value);
            }

            active ??= weapons.FirstOrDefault(
                weapon =>
                    weapon.Slot ==
                    EquipmentSlot.PrimaryWeapon);

            active ??= weapons.FirstOrDefault(
                weapon =>
                    weapon.Slot ==
                    EquipmentSlot.SecondaryPrimaryWeapon);

            active ??= weapons.FirstOrDefault(
                weapon =>
                    weapon.Slot ==
                    EquipmentSlot.SecondaryWeapon);

            return new InventoryAppearance(
                clothing,
                inventory.RaisedHoodType,
                weapons,
                active);
        }

        private static bool SameAppearance(
            InventoryAppearance previous,
            InventoryAppearance next)
        {
            return previous.RaisedHoodType == next.RaisedHoodType &&
                   previous.Clothing.SequenceEqual(
                       next.Clothing) &&

                   previous.Weapons.SequenceEqual(
                       next.Weapons) &&

                   previous.ActiveWeapon ==
                       next.ActiveWeapon;
        }

        private void RefreshInventoryAppearance()
        {
            if (!_inventoryAppearanceRefreshRequested || _inventory == null || IsEquipmentChanging ||
                Stopwatch.GetTimestamp() < _inventoryAppearanceRetryAt)
                return;
            InventoryAppearance next = ReadInventoryAppearance(_inventory, _activeInventoryWeaponId, null);
            if (_displayedInventoryAppearance != null && SameAppearance(_displayedInventoryAppearance, next))
            {
                _inventoryAppearanceRefreshRequested = false;
                return;
            }
            _inventoryAppearanceRetryAt = Stopwatch.GetTimestamp() + Stopwatch.Frequency;
            // Reuse the existing transactional model swap after a held cosmetic is removed.
            // This internal action does not grant or select a skin and accepts no browser input.
            _ = ExecuteInventoryCommand(_inventory, new InventoryCommand(0, _inventory.Revision,
                "refreshAppearance", Guid.Empty, null, 0, 0, 0, false), fromQuickSlot: true);
        }

        private Task<InventoryCommandResult>
            ExecuteInventoryCommand(
                PlayerInventory inventory,
                InventoryCommand command,
                bool fromQuickSlot = false)
        {
            if (!ReferenceEquals(
                    _inventory,
                    inventory) ||

                !IsPlaying ||
                (!HasInteractiveWidgets && !fromQuickSlot) ||
                IsCharacterEditing ||
                IsPlayInspecting ||

                _playerStats?.IsAlive != true)
            {
                return Task.FromResult(
                    EquipmentResult(
                        inventory,
                        command,
                        false,
                        "Игровой инвентарь недоступен."));
            }

            if (_pendingWeaponReload != null)
            {
                return Task.FromResult(
                    EquipmentResult(
                        inventory,
                        command,
                        false,
                        "Выполняется перезарядка оружия."));
            }

            if (IsEquipmentChanging)
            {
                return Task.FromResult(
                    EquipmentResult(
                        inventory,
                        command,
                        false,
                        "Выполняется смена экипировки."));
            }

            if (IsUsingItem)
            {
                return Task.FromResult(
                    EquipmentResult(
                        inventory,
                        command,
                        false,
                        "Сначала завершите использование предмета."));
            }

            if (command.Action is
                "dropItem" or
                "takeLoot" or
                "takeAllLoot")
            {
                return Task.FromResult(
                    ExecuteLootCommand(
                        inventory,
                        command));
            }

            if (command.Action == "fillFlask")
            {
                bool nearWater = CanReachWater();
                bool filled = nearWater && command.Revision == inventory.Revision &&
                    command.SourceStorageId == inventory.StorageId && inventory.TryFillFlask(command.SourceId);
                return Task.FromResult(EquipmentResult(inventory, command, filled,
                    filled ? "" : !nearWater ? "Подойдите к воде." : "Не удалось наполнить флягу."));
            }

            if (command.Action == "use")
            {
                bool success = false;

                string error = "Инвентарь изменился.";

                if (command.Revision == inventory.Revision)
                {
                    success = TryBeginItemUse(
                        command.SourceId,
                        out error);
                }

                return Task.FromResult(
                    EquipmentResult(
                        inventory,
                        command,
                        success,
                        error));
            }

            bool refreshAppearance = fromQuickSlot && command.Action == "refreshAppearance";
            if (!refreshAppearance && command.Action is not (
                "equip" or
                "autoEquip" or
                "unequip" or
                "selectWeapon" or
                "customizeAppearance" or
                "toggleHood" or
                "attachWeaponModule" or
                "detachWeaponModule" or
                "reloadWeapon" or
                "replaceWeaponMagazine"))
            {
                return Task.FromResult(
                    InventoryCommandHandler.Execute(
                        inventory,
                        command));
            }

            var player = _player;
            var renderer = _renderer;
            var assets = _assets;
            var catalog = _characterCatalog;
            var template = _characterAsset;

            if (player == null ||
                renderer == null ||
                assets == null ||
                catalog == null ||
                template == null)
            {
                return Task.FromResult(
                    EquipmentResult(
                        inventory,
                        command,
                        false,
                        "Модель персонажа не готова."));
            }

            PlayerInventory preview = inventory.CreateEquipmentPreview();

            if (refreshAppearance)
            {
                if (command.Revision != inventory.Revision)
                    return Task.FromResult(EquipmentResult(inventory, command, false, "Инвентарь изменился."));
            }
            else if (command.Action == "toggleHood")
            {
                if (command.Revision != inventory.Revision || command.SourceStorageId != inventory.StorageId ||
                    !preview.TryToggleHood(command.Slot))
                    return Task.FromResult(EquipmentResult(inventory, command, false,
                        "Эта одежда или текущая экипировка не позволяет изменить капюшон."));
            }
            else if (command.Action == "customizeAppearance")
            {
                bool valid =
                    command.Revision == inventory.Revision &&
                    preview.TrySetAppearance(command.Slot);

                if (!valid)
                {
                    return Task.FromResult(
                        EquipmentResult(
                            inventory,
                            command,
                            false,
                            "Этот вариант внешнего вида недоступен."));
                }
            }
            else if (command.Action == "selectWeapon")
            {
                bool valid =
                    command.Revision == inventory.Revision &&

                    inventory.Equipment.Any(pair =>
                        EquipmentRules.IsWeaponSlot(
                            pair.Key) &&

                        pair.Value.InstanceId ==
                        command.SourceId);

                if (!valid)
                {
                    return Task.FromResult(
                        EquipmentResult(
                            inventory,
                            command,
                            false,
                            "Оружие не экипировано."));
                }
            }
            else
            {
                InventoryCommandResult result =
                    InventoryCommandHandler.Execute(
                        preview,
                        command);

                if (!result.Ok)
                {
                    return Task.FromResult(
                        EquipmentResult(
                            inventory,
                            command,
                            false,
                            result.Message));
                }
            }

            InventoryAppearance previous = _displayedInventoryAppearance ??
                ReadInventoryAppearance(
                    inventory,
                    _activeInventoryWeaponId,
                    null);

            Guid? preferredWeapon =
                command.Action is
                    "equip" or
                    "autoEquip" or
                    "selectWeapon"

                    ? command.SourceId
                    : null;

            InventoryAppearance next =
                ReadInventoryAppearance(
                    preview,
                    _activeInventoryWeaponId,
                    preferredWeapon);

            if (SameAppearance(previous, next))
            {
                bool committed =
                    inventory.TryCommitEquipmentPreview(
                        preview,
                        command.Revision);

                if (committed)
                {
                    _activeInventoryWeaponId =
                        next.ActiveWeapon?.InstanceId;
                    _displayedInventoryAppearance = next;
                    _inventoryAppearanceRefreshRequested = false;
                }

                return Task.FromResult(
                    EquipmentResult(
                        inventory,
                        command,
                        committed,
                        committed
                            ? string.Empty
                            : "Инвентарь изменился."));
            }

            bool preserveWeapon =
                previous.ActiveWeapon?.InstanceId ==
                next.ActiveWeapon?.InstanceId &&

                previous.ActiveWeapon?.TypeId ==
                next.ActiveWeapon?.TypeId &&

                previous.ActiveWeapon?.Slot ==
                next.ActiveWeapon?.Slot;

            var cancellation =
                new CancellationTokenSource();

            CancellationToken token =
                cancellation.Token;

            var load = Task.Run(() =>
            {
                token.ThrowIfCancellationRequested();

                var weapons = next.Weapons
                    .ToDictionary(
                        weapon => weapon.Slot,
                        weapon => weapon.TypeId);

                var weaponInstances = next.Weapons.ToDictionary(
                    weapon => weapon.Slot,
                    weapon => preview.Find(weapon.InstanceId)
                              ?? throw new InvalidDataException(
                                  "Экземпляр оружия не найден."));

                CharacterPartSelection[] parts =
                    catalog.ComposeInventory(
                        next.Clothing,
                        weapons,
                        next.ActiveWeapon?.Slot,
                        weaponInstances,
                        next.RaisedHoodType);

                token.ThrowIfCancellationRequested();

                return CharacterLoader.Rebuild(
                    assets,
                    parts,
                    template,
                    token);
            }, token);

            var pending = new PendingEquipmentChange
            {
                Inventory = inventory,

                Preview = preview,

                Command = command,

                Appearance = next,

                Player = player,

                Renderer = renderer,

                PreviousAsset = template,

                Load = load,

                Cancellation = cancellation,

                PreserveWeapon = preserveWeapon,

                WeaponWasRequested =
                    player.Weapon.RequestedHeld,

                AllowClosedInventory = fromQuickSlot
            };

            _pendingEquipmentChange = pending;

            return pending.Completion.Task;
        }

        private void UpdateEquipmentChange()
        {
            PendingEquipmentChange? pending =
                _pendingEquipmentChange;

            if (pending == null)
            {
                return;
            }

            if (!IsPlaying ||
                (!HasInteractiveWidgets && !pending.AllowClosedInventory) ||
                IsCharacterEditing ||
                IsPlayInspecting ||
                _playerStats?.IsAlive != true ||

                !ReferenceEquals(
                    _inventory,
                    pending.Inventory) ||

                !ReferenceEquals(
                    _player,
                    pending.Player) ||

                !ReferenceEquals(
                    _renderer,
                    pending.Renderer) ||

                !ReferenceEquals(
                    _characterAsset,
                    pending.PreviousAsset) ||

                !pending.Inventory.CanCommitEquipmentPreview(
                    pending.Preview,
                    pending.Command.Revision))
            {
                FinishEquipmentChange(
                    pending,
                    false,
                    "Смена экипировки отменена.");

                return;
            }

            if (Stopwatch.GetElapsedTime(
                    pending.StartedAt).TotalSeconds > 20)
            {
                FinishEquipmentChange(
                    pending,
                    false,
                    "Не удалось завершить смену экипировки.");

                return;
            }

            if (!pending.Load.IsCompleted)
            {
                return;
            }

            if (pending.Load.IsCanceled ||
                pending.Load.IsFaulted)
            {
                string error = pending.Load.Exception?
                    .GetBaseException().Message ??
                    "Загрузка модели отменена.";

                FinishEquipmentChange(
                    pending,
                    false,
                    error);

                return;
            }

            CharacterLocomotion player =
                pending.Player;

            if (!pending.PreserveWeapon &&
                player.Weapon.Definition != null &&
                player.Weapon.State !=
                    CharacterWeaponState.Holstered)
            {
                if (!pending.HolsterStarted)
                {
                    pending.HolsterStarted = true;

                    player.Weapon.Request(false);
                }

                return;
            }

            CharacterAsset asset =
                pending.Load.GetAwaiter().GetResult();

            try
            {
                var prepared =
                    player.PrepareAppearance(
                        asset,
                        pending.PreserveWeapon,
                        pending.WeaponWasRequested);

                pending.Renderer.SetCharacter(
                    _assets!,
                    asset,
                    player,
                    prepared.Pose);

                player.CommitAppearance(
                    prepared.Pose,
                    prepared.Weapon);
            }
            catch (Exception exception)
            {
                Trace.WriteLine(
                    $"Equipment appearance: {exception}");

                FinishEquipmentChange(
                    pending,
                    false,
                    $"Не удалось применить модель: {exception.Message}");

                return;
            }

            _characterAsset = asset;

            _activeInventoryWeaponId =
                pending.Appearance.ActiveWeapon?.InstanceId;
            _displayedInventoryAppearance = pending.Appearance;
            _inventoryAppearanceRefreshRequested = false;

            bool committed =
                pending.Inventory.TryCommitEquipmentPreview(
                    pending.Preview,
                    pending.Command.Revision);

            Debug.Assert(
                committed,
                "Equipment revision changed during commit.");

            PublishCharacterWeaponState();

            FinishEquipmentChange(
                pending,
                committed,
                committed
                    ? string.Empty
                    : "Не удалось сохранить экипировку.");
        }

        private void CancelEquipmentChange()
        {
            PendingEquipmentChange? pending =
                _pendingEquipmentChange;

            if (pending == null)
            {
                return;
            }

            FinishEquipmentChange(
                pending,
                false,
                "Смена экипировки отменена.");
        }

        private void FinishEquipmentChange(
            PendingEquipmentChange pending,
            bool success,
            string message)
        {
            if (!ReferenceEquals(
                    _pendingEquipmentChange,
                    pending))
            {
                return;
            }

            _pendingEquipmentChange = null;

            if (!success)
            {
                pending.Cancellation.Cancel();

                if (pending.HolsterStarted &&
                    ReferenceEquals(
                        _player,
                        pending.Player) &&

                    ReferenceEquals(
                        _characterAsset,
                        pending.PreviousAsset))
                {
                    pending.Player.Weapon.Request(
                        pending.WeaponWasRequested);
                }

                Trace.WriteLine(
                    $"Equipment: {message}");
            }

            _ = pending.Load.ContinueWith(
                task =>
                {
                    _ = task.Exception;

                    pending.Cancellation.Dispose();
                },
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);

            pending.Completion.TrySetResult(
                EquipmentResult(
                    pending.Inventory,
                    pending.Command,
                    success,
                    message));
        }

        private static InventoryCommandResult
            EquipmentResult(
                PlayerInventory inventory,
                InventoryCommand command,
                bool success,
                string message)
        {
            return new InventoryCommandResult(
                command.RequestId,
                success,
                inventory.Revision,
                message);
        }
    }
}
