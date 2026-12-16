using ZoneReborn.World.Items.Inventory.Grid;
using ZoneReborn.World.Items;
using ZoneReborn.World.Items.Inventory;

namespace Runtime.UI.Inventory
{
    internal sealed record InventoryCommand(
        int RequestId,
        long Revision,
        string Action,
        Guid SourceId,
        Guid? TargetId,
        int Slot,
        int SourceSlot,
        int Quantity,
        bool Insert,
        Guid? SourceStorageId = null,
        Guid? DestinationStorageId = null,
        InventoryPosition? Position = null,
        long? LootRevision = null);

    internal sealed record InventoryCommandResult(
        int RequestId,
        bool Ok,
        long Revision,
        string Message);

    internal static class InventoryCommandHandler
    {
        public static InventoryCommandResult Execute(
            PlayerInventory inventory,
            InventoryCommand command)
        {
            if (command.Revision != inventory.Revision)
            {
                return Result(
                    inventory,
                    command,
                    false,
                    "Инвентарь изменился. Повторите действие.");
            }

            if (command.Action is "move" or "swap" or "merge" or "sort" or "autoSort" or "manualSort" ||
                command.Position.HasValue)
            {
                if (command.DestinationStorageId != inventory.StorageId ||
                    command.SourceStorageId != inventory.StorageId)
                    return Result(inventory, command, false, "Хранилище изменилось.");

                if (command.Action == "manualSort")
                {
                    inventory.DisableAutoSort();
                    return Result(inventory, command, true, "");
                }

                if (command.Action is "sort" or "autoSort")
                {
                    bool sorted = inventory.TrySort(command.Action == "autoSort");
                    return Result(inventory, command, sorted,
                        sorted ? "" : "Не удалось уложить все предметы. Раскладка сохранена.");
                }
            }

            if (command.Action is
                "attachWeaponModule" or
                "detachWeaponModule")
            {
                if (command.TargetId is not Guid weaponId ||
                    !Enum.IsDefined(
                        typeof(WeaponModuleKind),
                        command.Slot))
                {
                    return Result(
                        inventory,
                        command,
                        false,
                        "Некорректный слот оружейного модуля.");
                }

                var kind = (WeaponModuleKind)command.Slot;

                bool changed = command.Action == "attachWeaponModule"
                    ? inventory.TryAttachWeaponModule(
                        weaponId,
                        command.SourceId,
                        kind)
                    : inventory.TryDetachWeaponModule(
                        weaponId,
                        command.SourceId,
                        kind);

                return Result(
                    inventory,
                    command,
                    changed,
                    changed
                        ? string.Empty
                        : "Модуль несовместим, занят или недостаточно места.");
            }

            ItemInstance? item =
                inventory.Find(command.SourceId);

            if (item == null)
            {
                return Result(
                    inventory,
                    command,
                    false,
                    "Предмет не найден.");
            }

            bool success;

            string error;

            switch (command.Action)
            {
                case "reloadWeapon":
                    success = inventory.TryReloadWeapon(
                        item.InstanceId);

                    error =
                        "Нет подходящего заряженного магазина.";

                    break;

                case "replaceWeaponMagazine":
                    success =
                        command.TargetId is Guid targetWeaponId &&
                        inventory.TryReplaceWeaponMagazine(
                            targetWeaponId,
                            item.InstanceId);

                    error =
                        "Невозможно заменить магазин.";

                    break;

                case "loadMagazine":
                    success =
                        command.TargetId is Guid magazineOwnerId &&
                        inventory.TryLoadMagazine(
                            item.InstanceId,
                            magazineOwnerId,
                            command.Quantity);

                    error =
                        "Несовместимые патроны или магазин заполнен.";

                    break;

                case "unloadMagazine":
                    success = inventory.TryUnloadMagazine(
                        item.InstanceId);

                    error =
                        "Магазин пуст или недостаточно места.";

                    break;

                case "move":
                case "swap":
                    success = command.Position is { } position &&
                        (command.Action == "swap") == command.TargetId.HasValue &&
                        inventory.TryMove(item.InstanceId, position, command.TargetId);
                    error = "Недостаточно места для перемещения.";
                    break;

                case "merge":
                    success = command.TargetId is Guid stackId &&
                        inventory.TryMerge(item.InstanceId, stackId);
                    error = "Эти предметы нельзя объединить.";
                    break;

                case "equip":
                    success = TryEquip(
                        inventory,
                        item,
                        command.Slot);

                    error =
                        "Несовместимый слот или недостаточно места.";

                    break;

                case "autoEquip":
                    success = inventory.TryAutoEquip(
                        item.InstanceId);

                    error =
                        "Предмет нельзя экипировать.";

                    break;

                case "unequip":
                    success = TryUnequip(inventory, item, command.Slot, command.Position);

                    error =
                        "Невозможно снять предмет. Проверьте вместимость.";

                    break;

                case "split":
                    success = inventory.TrySplit(
                        item.InstanceId,
                        command.Quantity,
                        out _);

                    error =
                        "Невозможно разделить предмет.";

                    break;

                case "assignQuick":
                    success = inventory.TryAssignQuickSlot(
                        command.Slot,
                        item.InstanceId);

                    error =
                        "Невозможно назначить быстрый слот.";

                    break;

                case "swapQuick":
                    success =
                        inventory.GetQuickSlot(
                            command.SourceSlot)?.InstanceId ==
                            item.InstanceId &&

                        inventory.TrySwapQuickSlots(
                            command.SourceSlot,
                            command.Slot);

                    error =
                        "Невозможно переместить быстрый слот.";

                    break;

                case "clearQuick":
                    success =
                        inventory.GetQuickSlot(
                            command.Slot)?.InstanceId ==
                            item.InstanceId &&

                        inventory.TryClearQuickSlot(
                            command.Slot);

                    error =
                        "Невозможно очистить быстрый слот.";

                    break;

                default:
                    success = false;

                    error =
                        "Неизвестная команда инвентаря.";

                    break;
            }

            return Result(
                inventory,
                command,
                success,
                success ? string.Empty : error);
        }

        private static bool TryEquip(
            PlayerInventory inventory,
            ItemInstance item,
            int slotId)
        {
            if (!Enum.IsDefined(
                    typeof(EquipmentSlot),
                    slotId))
            {
                return false;
            }

            var slot = (EquipmentSlot)slotId;

            if (!PlayerInventory.IsVisibleEquipmentSlot(
                    slot))
            {
                return false;
            }

            return inventory.TryMoveEquipment(
                item.InstanceId,
                slot);
        }

        private static bool TryUnequip(
            PlayerInventory inventory,
            ItemInstance item,
            int slotId, InventoryPosition? position)
        {
            if (!Enum.IsDefined(
                    typeof(EquipmentSlot),
                    slotId))
            {
                return false;
            }

            var slot = (EquipmentSlot)slotId;

            if (inventory.GetEquipped(slot)?.InstanceId !=
                item.InstanceId)
            {
                return false;
            }

            return inventory.TryUnequip(slot, position);
        }

        private static InventoryCommandResult Result(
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
