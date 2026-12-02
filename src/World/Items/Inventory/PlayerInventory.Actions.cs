namespace ZoneReborn.World.Items.Inventory
{
    public sealed partial class PlayerInventory
    {
        public bool TryMoveBackpack(
            Guid sourceId,
            Guid? targetId,
            bool insert = false)
        {
            int sourceIndex =
                _backpack.IndexOf(sourceId);

            if (sourceIndex < 0)
            {
                return false;
            }

            if (targetId == null)
            {
                return TryMoveToEnd(sourceId);
            }

            if (sourceId == targetId.Value)
            {
                return true;
            }

            int targetIndex =
                _backpack.IndexOf(targetId.Value);

            if (targetIndex < 0)
            {
                return false;
            }

            if (insert)
            {
                _backpack.RemoveAt(sourceIndex);

                _backpack.Insert(
                    targetIndex,
                    sourceId);

                NotifyChanged();

                return true;
            }

            ItemInstance source = _items[sourceId];

            ItemInstance target =
                _items[targetId.Value];

            if (target.CanStackWith(_database, source))
            {
                ItemDefinition definition =
                    _database.Get(target.TypeId);

                if (target.Quantity < definition.MaxStack)
                {
                    return TryMerge(
                        sourceId,
                        targetId.Value);
                }
            }

            return TrySwap(
                sourceId,
                targetId.Value);
        }

        public bool TryMoveEquipment(
            Guid instanceId,
            EquipmentSlot target)
        {
            ItemInstance? item = Find(instanceId);

            if (item == null || item.Quantity != 1)
            {
                return false;
            }

            ItemDefinition definition =
                _database.Get(item.TypeId);

            if (!EquipmentRules.CanEquip(
                    definition,
                    target))
            {
                return false;
            }

            if (GetEquipped(target)?.InstanceId ==
                instanceId)
            {
                return true;
            }

            if (EquipmentRules.IsWeaponSlot(target))
            {
                EquipmentSlot? sourceSlot = null;

                foreach (var pair in _equipment)
                {
                    if (pair.Value == instanceId &&
                        EquipmentRules.IsWeaponSlot(pair.Key))
                    {
                        sourceSlot = pair.Key;

                        break;
                    }
                }

                ItemInstance? targetItem =
                    GetEquipped(target);

                if (sourceSlot.HasValue &&
                    targetItem != null)
                {
                    ItemDefinition targetDefinition =
                        _database.Get(targetItem.TypeId);

                    if (EquipmentRules.CanEquip(
                            targetDefinition,
                            sourceSlot.Value))
                    {
                        _equipment[sourceSlot.Value] =
                            targetItem.InstanceId;

                        _equipment[target] =
                            instanceId;

                        NotifyChanged();

                        return true;
                    }
                }
            }

            return TryEquip(
                instanceId,
                target);
        }

        public bool TryAutoEquip(Guid instanceId)
        {
            if (!_backpack.Contains(instanceId))
            {
                return false;
            }

            ItemInstance? item =
                Find(instanceId);

            if (item == null ||
                item.Quantity != 1)
            {
                return false;
            }

            ItemDefinition definition =
                _database.Get(item.TypeId);

            if (!definition.IsEnabled)
            {
                return false;
            }

            EquipmentSlot[] slots =
                EquipmentRules
                    .GetAllowedSlots(definition)
                    .Where(IsVisibleEquipmentSlot)
                    .ToArray();

            if (slots.Length == 0)
            {
                return false;
            }

            if (definition.Class == ItemClass.Weapon &&
                slots.Contains(EquipmentSlot.PrimaryWeapon))
            {
                EquipmentSlot target =
                    GetEquipped(
                        EquipmentSlot.SecondaryPrimaryWeapon) == null

                        ? EquipmentSlot.SecondaryPrimaryWeapon
                        : EquipmentSlot.PrimaryWeapon;

                return TryEquip(
                    instanceId,
                    target);
            }

            return TryEquip(
                instanceId,
                slots[0]);
        }

        public bool TrySwapQuickSlots(
            int sourceIndex,
            int targetIndex)
        {
            if (sourceIndex < 0 ||
                sourceIndex >= QuickSlotCount ||
                targetIndex < 0 ||
                targetIndex >= QuickSlotCount ||
                _quickSlots[sourceIndex] == null)
            {
                return false;
            }

            if (sourceIndex == targetIndex)
            {
                return true;
            }

            (_quickSlots[sourceIndex],
                _quickSlots[targetIndex]) =
                (_quickSlots[targetIndex],
                    _quickSlots[sourceIndex]);

            NotifyChanged();

            return true;
        }

        public static bool IsVisibleEquipmentSlot(
            EquipmentSlot slot)
        {
            int id = (int)slot;

            return id is >= 105 and <= 127 ||
                   id is 50 or 51 or 52 or 133;
        }
    }
}
