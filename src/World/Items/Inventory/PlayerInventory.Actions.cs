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

            if (EquipmentModuleRules.GetSlots(definition) != null)
            {
                foreach (EquipmentSlot slot in slots)
                {
                    if (GetEquipped(slot) != null ||
                        !IsModuleSlotAvailable(slot))
                    {
                        continue;
                    }

                    if (TryEquip(instanceId, slot))
                    {
                        return true;
                    }
                }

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

        private PlayerInventory? _equipmentPreviewOwner;

        public PlayerInventory CreateEquipmentPreview()
        {
            var preview = new PlayerInventory(
                _database,
                BaseSlots)
            {
                Revision = Revision,

                _equipmentPreviewOwner = this
            };

            foreach (var pair in _items)
            {
                preview._items.Add(
                    pair.Key,
                    pair.Value);
            }

            preview._backpack.AddRange(
                _backpack);

            foreach (var pair in _equipment)
            {
                preview._equipment.Add(
                    pair.Key,
                    pair.Value);
            }

            Array.Copy(
                _quickSlots,
                preview._quickSlots,
                _quickSlots.Length);

            preview._accountSkins =
                _accountSkins?.Copy();
            foreach (var pair in _inventorySelectedSkins)
                preview._inventorySelectedSkins.Add(pair.Key, pair.Value);

            return preview;
        }

        public bool CanCommitEquipmentPreview(
            PlayerInventory preview,
            long expectedRevision)
        {
            ArgumentNullException.ThrowIfNull(preview);

            if (!ReferenceEquals(
                    preview._equipmentPreviewOwner,
                    this) ||
                !ReferenceEquals(
                    preview._database,
                    _database) ||
                Revision != expectedRevision ||
                preview.Revision < expectedRevision ||
                preview.BaseSlots != BaseSlots)
            {
                return false;
            }

            if (preview._modulePreviewChanged)
            {
                if (preview.Revision != expectedRevision + 1 ||
                    !HasSamePhysicalItems(preview))
                {
                    return false;
                }

                for (int i = 0; i < _quickSlots.Length; i++)
                {
                    if (_quickSlots[i] == preview._quickSlots[i])
                    {
                        continue;
                    }

                    if (preview._quickSlots[i] != null ||
                        _quickSlots[i] is not Guid previousId ||
                        preview._items.ContainsKey(previousId))
                    {
                        return false;
                    }
                }

                return true;
            }

            if (preview._items.Count != _items.Count)
            {
                return false;
            }

            foreach (var pair in _items)
            {
                if (!preview._items.TryGetValue(
                        pair.Key,
                        out ItemInstance? item) ||
                    item != pair.Value)
                {
                    return false;
                }
            }

            return preview._quickSlots.SequenceEqual(
                _quickSlots);
        }

        public bool TryCommitEquipmentPreview(
            PlayerInventory preview,
            long expectedRevision)
        {
            if (!CanCommitEquipmentPreview(
                    preview,
                    expectedRevision))
            {
                return false;
            }

            if (preview.Revision == expectedRevision)
            {
                return true;
            }

            if (preview._modulePreviewChanged)
            {
                _items.Clear();

                foreach (var pair in preview._items)
                {
                    _items.Add(pair.Key, pair.Value);
                }

                Array.Copy(
                    preview._quickSlots,
                    _quickSlots,
                    _quickSlots.Length);
            }

            _backpack.Clear();

            _backpack.AddRange(
                preview._backpack);

            _equipment.Clear();

            foreach (var pair in preview._equipment)
            {
                _equipment.Add(
                    pair.Key,
                    pair.Value);
            }

            _accountSkins =
                preview._accountSkins?.Copy();
            _inventorySelectedSkins.Clear();
            foreach (var pair in preview._inventorySelectedSkins)
                _inventorySelectedSkins.Add(pair.Key, pair.Value);

            NotifyChanged();

            return true;
        }

        public static bool IsVisibleEquipmentSlot(
            EquipmentSlot slot)
        {
            return slot is EquipmentSlot.PrimaryWeapon or EquipmentSlot.SecondaryPrimaryWeapon or
                EquipmentSlot.SecondaryWeapon or EquipmentSlot.Helmet or EquipmentSlot.Armor or
                EquipmentSlot.Gloves or EquipmentSlot.Backpack or EquipmentSlot.Mouth or EquipmentSlot.Belt or
                EquipmentSlot.HelmetDevice or EquipmentSlot.HelmetVisor or EquipmentSlot.ArmorPlate or
                EquipmentSlot.Artifact1 or EquipmentSlot.Artifact2 or EquipmentSlot.Artifact3;
        }
    }
}
