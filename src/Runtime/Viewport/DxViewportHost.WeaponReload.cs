using Runtime.UI.Inventory;
using ZoneReborn.World.Characters.Locomotion;
using ZoneReborn.World.Items;
using ZoneReborn.World.Items.Inventory;

namespace Runtime.Viewport
{
    public sealed partial class DxViewportHost
    {
        private sealed record PendingWeaponReload(
            PlayerInventory Inventory,
            CharacterWeaponController Controller,
            Guid WeaponId,
            InventoryCommand Command,
            bool Scripted,
            int AppliedRounds);

        private PendingWeaponReload? _pendingWeaponReload;

        public bool IsWeaponReloading
        {
            get;
            private set;
        }

        public float WeaponReloadProgress =>
            _pendingWeaponReload?.Controller
                .ReloadAnimationProgress ?? 0f;

        private void TryBeginWeaponReload()
        {
            if (!IsPlaying ||
                IsStarting ||
                HasInteractiveWidgets ||
                IsCharacterEditing ||
                IsPlayInspecting ||
                _inventory == null ||
                _player == null ||
                _playerStats?.IsAlive != true)
            {
                return;
            }

            if (IsUsingItem ||
                IsEquipmentChanging ||
                IsWeaponReloading ||
                _quickEquipmentTask != null)
            {
                return;
            }

            CharacterWeaponController controller =
                _player.Weapon;

            if (controller.State !=
                CharacterWeaponState.Held)
            {
                ShowItemUseNotice(
                    "Оружие должно находиться в руках.");

                return;
            }

            if (!_player.Grounded ||
                _jumpRequested ||
                _fireHeld)
            {
                return;
            }

            if (_activeInventoryWeaponId is not Guid weaponId)
            {
                return;
            }

            ItemInstance? weapon =
                _inventory.Find(weaponId);

            if (weapon == null ||
                !_inventory.IsEquippedModularWeapon(weaponId))
            {
                return;
            }

            ItemDefinition definition =
                _inventory.GetDefinition(
                    weapon.TypeId);

            if (definition.Class != ItemClass.Weapon ||
                !definition.IsEnabled)
            {
                return;
            }

            string animationName =
                definition.ReadText(
                    "reload_weapon_animation");

            bool scripted =
                animationName.StartsWith(
                    "script:",
                    StringComparison.Ordinal);

            bool builtin =
                definition.ReadInt(
                    "BuiltinMagazine") is > 0;

            InventoryCommand command;

            int rounds = 0;

            if (builtin)
            {
                ItemInstance? ammo =
                    _inventory.FindBuiltinReloadAmmo(
                        weaponId);

                if (ammo == null)
                {
                    ShowReloadUnavailable(weapon);

                    return;
                }

                rounds =
                    _inventory.GetBuiltinReloadCount(
                        weaponId,
                        ammo.InstanceId);

                if (rounds <= 0)
                {
                    ShowReloadUnavailable(weapon);

                    return;
                }

                command = new InventoryCommand(
                    1,
                    _inventory.Revision,
                    "loadMagazine",
                    ammo.InstanceId,
                    weaponId,
                    -1,
                    -1,
                    rounds,
                    false);
            }
            else
            {
                ItemInstance? magazine =
                    _inventory.FindReloadMagazine(
                        weaponId);

                if (magazine == null)
                {
                    ShowReloadUnavailable(weapon);

                    return;
                }

                command = new InventoryCommand(
                    1,
                    _inventory.Revision,
                    "replaceWeaponMagazine",
                    magazine.InstanceId,
                    weaponId,
                    (int)WeaponModuleKind.Magazine,
                    -1,
                    0,
                    false);
            }

            float reloadSpeed = (float)Math.Clamp(
                1d + (definition.ReadNumber(
                    "reload_speed_mod") ?? 0d),
                0.1d,
                5d);

            bool started;

            if (scripted)
            {
                if (!builtin)
                {
                    ShowItemUseNotice(
                        "Этот сценарий магазина ещё не поддерживается.");

                    return;
                }

                started =
                    controller.TryStartScriptedReload(
                        animationName,
                        rounds,
                        reloadSpeed);
            }
            else
            {
                started =
                    controller.TryStartReloadAnimation(
                        animationName,
                        reloadSpeed);
            }

            if (!started)
            {
                ShowItemUseNotice(
                    $"Анимация недоступна: {animationName}");

                return;
            }

            _pendingWeaponReload =
                new PendingWeaponReload(
                    _inventory,
                    controller,
                    weaponId,
                    command,
                    scripted,
                    0);

            IsWeaponReloading = true;
        }

        private void UpdateWeaponReload()
        {
            PendingWeaponReload? pending =
                _pendingWeaponReload;

            if (pending == null)
            {
                return;
            }

            if (!IsPlaying ||
                IsStarting ||
                HasInteractiveWidgets ||
                IsCharacterEditing ||
                IsPlayInspecting ||
                _player == null ||
                _playerStats?.IsAlive != true ||
                !_player.Grounded ||
                _jumpRequested ||
                !ReferenceEquals(
                    _inventory,
                    pending.Inventory) ||
                !ReferenceEquals(
                    _player.Weapon,
                    pending.Controller) ||
                _activeInventoryWeaponId !=
                    pending.WeaponId ||
                pending.Inventory.Revision !=
                    pending.Command.Revision ||
                pending.Controller.State !=
                    CharacterWeaponState.Held ||
                !pending.Controller.HasReloadAnimation)
            {
                CancelWeaponReload(
                    "Перезарядка прервана.");

                return;
            }

            if (pending.Scripted)
            {
                int completedRounds =
                    pending.Controller.ReloadInsertedRounds;

                int roundsToApply =
                    completedRounds -
                    pending.AppliedRounds;

                while (roundsToApply > 0)
                {
                    bool loaded =
                        pending.Inventory.TryLoadMagazine(
                            pending.Command.SourceId,
                            pending.WeaponId,
                            1);

                    if (!loaded)
                    {
                        CancelWeaponReload(
                            "Загрузка патронов прервана.");

                        return;
                    }

                    pending = pending with
                    {
                        AppliedRounds =
                            pending.AppliedRounds + 1,

                        Command = pending.Command with
                        {
                            Revision =
                                pending.Inventory.Revision
                        }
                    };

                    _pendingWeaponReload = pending;

                    roundsToApply--;
                }
            }

            if (!pending.Controller.IsReloadAnimationComplete)
            {
                return;
            }

            pending.Controller.StopReloadAnimation();

            _pendingWeaponReload = null;

            if (pending.Scripted)
            {
                IsWeaponReloading = false;

                ShowItemUseNotice(
                    "Оружие перезаряжено.");

                return;
            }

            _quickWeaponToDraw = null;

            _quickEquipmentTask =
                ExecuteInventoryCommand(
                    pending.Inventory,
                    pending.Command,
                    fromQuickSlot: true);
        }

        private void ShowReloadUnavailable(
            ItemInstance weapon)
        {
            var magazine =
                _inventory?.GetMagazineView(
                    weapon);

            if (magazine != null &&
                magazine.Capacity > 0 &&
                magazine.Count >= magazine.Capacity)
            {
                ShowItemUseNotice(
                    "Магазин уже полностью заряжен.");

                return;
            }

            if (_inventory?.GetDefinition(
                    weapon.TypeId)
                    .ReadInt("BuiltinMagazine") is > 0)
            {
                ShowItemUseNotice(
                    "Нет подходящих патронов.");

                return;
            }

            if (magazine?.Count is > 0)
            {
                ShowItemUseNotice(
                    "Нет более заряженного магазина.");

                return;
            }

            ShowItemUseNotice(
                "Нет подходящего заряженного магазина.");
        }

        private void CancelWeaponReload(
            string message = "")
        {
            PendingWeaponReload? pending =
                _pendingWeaponReload;

            if (pending == null)
            {
                return;
            }

            pending.Controller.StopReloadAnimation();

            _pendingWeaponReload = null;

            IsWeaponReloading = false;

            if (!string.IsNullOrWhiteSpace(message))
            {
                ShowItemUseNotice(message);
            }
        }
    }
}
