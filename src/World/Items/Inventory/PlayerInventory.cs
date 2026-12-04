namespace ZoneReborn.World.Items.Inventory
{
    public sealed partial class PlayerInventory
    {
        public const int QuickSlotCount = 6;

        private readonly ItemDatabase _database;

        private readonly Dictionary<Guid, ItemInstance> _items = new();

        private readonly List<Guid> _backpack = new();

        private readonly Dictionary<EquipmentSlot, Guid> _equipment = new();

        private readonly Guid?[] _quickSlots =
            new Guid?[QuickSlotCount];

        public event Action? Changed;

        public long Revision { get; private set; }

        public int BaseSlots { get; }

        private ItemInstance? EquippedBackpack => GetEquipped(EquipmentSlot.Backpack);

        public int BackpackSlotBonus => EquippedBackpack is { } pack
            ? _database.Get(pack.TypeId).AdditionalInventorySlots : 0;

        public float BackpackWeightBonus
        {
            get
            {
                if (EquippedBackpack is not { } pack)
                    return 0f;

                ItemDefinition definition = _database.Get(pack.TypeId);
                return pack.Condition is <= 0 && definition.ReadBool("EquipEffectDisableIfBroken")
                    ? 0f : definition.CarryWeightBonus;
            }
        }

        public int MaxSlots => (int)Math.Min(int.MaxValue, (long)BaseSlots + BackpackSlotBonus);

        public int UsedSlots => _backpack.Count;

        public int FreeSlots => Math.Max(
            0,
            MaxSlots - UsedSlots);

        public int ItemCount => _items.Count;

        public double TotalWeight =>
            _items.Values.Sum(item =>
                item.GetWeight(_database) ?? 0d);

        public int UnknownWeightCount =>
            _items.Values.Sum(item =>
                item.GetUnknownWeightCount(_database));

        public IReadOnlyList<ItemInstance> Backpack =>
            _backpack
                .Select(id => _items[id])
                .ToArray();

        public IReadOnlyDictionary<EquipmentSlot, ItemInstance>
            Equipment =>
                _equipment.ToDictionary(
                    pair => pair.Key,
                    pair => _items[pair.Value]);

        public IReadOnlyList<Guid?> QuickSlots =>
            Array.AsReadOnly(
                (Guid?[])_quickSlots.Clone());

        public PlayerInventory(
            ItemDatabase database,
            int maxSlots)
        {
            ArgumentNullException.ThrowIfNull(database);

            if (maxSlots < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxSlots));
            }

            _database = database;
            BaseSlots = maxSlots;
        }

        public ItemDefinition GetDefinition(
            int typeId)
        {
            return _database.Get(typeId);
        }

        public ItemInstance? Find(
            Guid instanceId)
        {
            return _items.TryGetValue(
                instanceId,
                out ItemInstance? item)
                ? item
                : null;
        }

        public ItemInstance? GetEquipped(
            EquipmentSlot slot)
        {
            return _equipment.TryGetValue(
                slot,
                out Guid instanceId)
                ? Find(instanceId)
                : null;
        }

        public bool IsEquipped(
            Guid instanceId)
        {
            return _equipment.ContainsValue(
                instanceId);
        }

        public bool TryCreate(
            int typeId,
            int quantity = 1)
        {
            if (!_database.TryGet(
                    typeId,
                    out ItemDefinition? definition) ||
                definition == null ||
                !definition.IsSpawnable ||
                quantity < 1 ||
                quantity > definition.MaxStack ||
                FreeSlots == 0)
            {
                return false;
            }

            ItemInstance item = ItemInstance.Create(
                _database,
                typeId,
                quantity);

            return TryAdd(item);
        }

        public bool TryAdd(
            ItemInstance item)
        {
            ArgumentNullException.ThrowIfNull(item);

            if (FreeSlots == 0 ||
                item.InstanceId == Guid.Empty ||
                _items.ContainsKey(item.InstanceId))
            {
                return false;
            }

            if (!_database.TryGet(
                    item.TypeId,
                    out ItemDefinition? definition) ||
                definition == null ||
                !definition.IsSpawnable ||
                item.Quantity < 1 ||
                item.Quantity > definition.MaxStack)
            {
                return false;
            }

            _items.Add(
                item.InstanceId,
                item);

            _backpack.Add(
                item.InstanceId);

            NotifyChanged();

            return true;
        }

        public bool TryEquip(
            Guid instanceId,
            EquipmentSlot target)
        {
            if (!_items.TryGetValue(
                    instanceId,
                    out ItemInstance? item) ||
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

            EquipmentSlot[] required =
                EquipmentRules.GetRequiredSlots(
                    definition,
                    target);

            if (required.Length == 0)
            {
                return false;
            }

            Guid[] conflicts = required
                .Where(slot =>
                    _equipment.ContainsKey(slot))
                .Select(slot =>
                    _equipment[slot])
                .Where(id =>
                    id != instanceId)
                .Distinct()
                .ToArray();

            if (!CanEquipWithModules(
                    instanceId,
                    target,
                    required,
                    conflicts))
            {
                return false;
            }

            bool fromBackpack =
                _backpack.Contains(instanceId);

            int usedAfter =
                UsedSlots -
                (fromBackpack ? 1 : 0) +
                conflicts.Length;

            int slotBonusAfter = BackpackSlotBonus;
            if (required.Contains(EquipmentSlot.Backpack))
            {
                slotBonusAfter = definition.AdditionalInventorySlots;
            }
            else if (EquippedBackpack is { } pack && conflicts.Contains(pack.InstanceId))
            {
                slotBonusAfter = 0;
            }

            if (usedAfter > (long)BaseSlots + slotBonusAfter)
            {
                return false;
            }

            _backpack.Remove(instanceId);

            ClearEquipmentSlots(instanceId);

            foreach (Guid conflict in conflicts)
            {
                ClearEquipmentSlots(conflict);

                _backpack.Add(conflict);
            }

            foreach (EquipmentSlot slot in required)
            {
                _equipment[slot] = instanceId;
            }

            NotifyChanged();

            return true;
        }

        public bool TryUnequip(
            EquipmentSlot slot)
        {
            if (!_equipment.TryGetValue(
                    slot,
                    out Guid instanceId))
            {
                return false;
            }

            if (!CanUnequipWithModules(instanceId))
            {
                return false;
            }

            int slotsAfter = EquippedBackpack?.InstanceId == instanceId ? BaseSlots : MaxSlots;
            if (UsedSlots >= slotsAfter)
                return false;

            ClearEquipmentSlots(instanceId);

            _backpack.Add(instanceId);

            NotifyChanged();

            return true;
        }

        public bool TrySwap(
            Guid sourceId,
            Guid targetId)
        {
            if (sourceId == targetId)
            {
                return false;
            }

            int sourceIndex =
                _backpack.IndexOf(sourceId);

            int targetIndex =
                _backpack.IndexOf(targetId);

            if (sourceIndex < 0 ||
                targetIndex < 0)
            {
                return false;
            }

            (_backpack[sourceIndex],
                _backpack[targetIndex]) =
                (_backpack[targetIndex],
                    _backpack[sourceIndex]);

            NotifyChanged();

            return true;
        }

        public bool TryMoveToEnd(
            Guid instanceId)
        {
            int index =
                _backpack.IndexOf(instanceId);

            if (index < 0)
            {
                return false;
            }

            if (index == _backpack.Count - 1)
            {
                return true;
            }

            _backpack.RemoveAt(index);

            _backpack.Add(instanceId);

            NotifyChanged();

            return true;
        }

        public bool TrySplit(
            Guid instanceId,
            int quantity,
            out Guid separatedId)
        {
            separatedId = Guid.Empty;

            if (!_backpack.Contains(instanceId) ||
                !_items.TryGetValue(
                    instanceId,
                    out ItemInstance? item) ||
                FreeSlots == 0 ||
                quantity < 1 ||
                quantity >= item.Quantity ||
                !_database.Get(item.TypeId).IsStackable)
            {
                return false;
            }

            var (remaining, separated) =
                item.Split(quantity);

            _items[instanceId] = remaining;

            _items.Add(
                separated.InstanceId,
                separated);

            int index =
                _backpack.IndexOf(instanceId);

            _backpack.Insert(
                index + 1,
                separated.InstanceId);

            separatedId = separated.InstanceId;

            NotifyChanged();

            return true;
        }

        public bool TryMerge(
            Guid sourceId,
            Guid targetId)
        {
            if (sourceId == targetId ||
                !_backpack.Contains(sourceId) ||
                !_backpack.Contains(targetId))
            {
                return false;
            }

            ItemInstance source =
                _items[sourceId];

            ItemInstance target =
                _items[targetId];

            if (!target.CanStackWith(
                    _database,
                    source))
            {
                return false;
            }

            ItemDefinition definition =
                _database.Get(target.TypeId);

            if (target.Quantity >= definition.MaxStack)
            {
                return false;
            }

            var (merged, remaining) =
                target.Merge(
                    _database,
                    source);

            _items[targetId] = merged;

            if (remaining == null)
            {
                _items.Remove(sourceId);
                _backpack.Remove(sourceId);

                ReplaceQuickSlotReferences(
                    sourceId,
                    targetId);
            }
            else
            {
                _items[sourceId] = remaining;
            }

            NotifyChanged();

            return true;
        }

        public bool TryAssignQuickSlot(
            int index,
            Guid instanceId)
        {
            if (index < 0 ||
                index >= QuickSlotCount ||
                !_items.TryGetValue(
                    instanceId,
                    out ItemInstance? item))
            {
                return false;
            }

            ItemDefinition definition =
                _database.Get(item.TypeId);

            if (!definition.IsEnabled ||
                definition.Class == ItemClass.Weapon ||
                IsAppearanceOnly(definition))
            {
                return false;
            }

            if (definition.Class is
                ItemClass.Weapon or
                ItemClass.Cloth or
                ItemClass.Gadget or
                ItemClass.Part)
            {
                for (int i = 0; i < _quickSlots.Length; i++)
                {
                    if (_quickSlots[i] == instanceId)
                    {
                        _quickSlots[i] = null;
                    }
                }
            }

            _quickSlots[index] = instanceId;

            NotifyChanged();

            return true;
        }

        public bool TryClearQuickSlot(
            int index)
        {
            if (index < 0 ||
                index >= QuickSlotCount)
            {
                return false;
            }

            _quickSlots[index] = null;

            NotifyChanged();

            return true;
        }

        public ItemInstance? GetQuickSlot(
            int index)
        {
            if (index < 0 ||
                index >= QuickSlotCount)
            {
                return null;
            }

            return _quickSlots[index] is Guid id
                ? Find(id)
                : null;
        }

        public bool TryRemove(
            Guid instanceId,
            out ItemInstance? removed)
        {
            removed = null;

            if (!_backpack.Contains(instanceId) ||
                !_items.Remove(
                    instanceId,
                    out ItemInstance? item))
            {
                return false;
            }

            _backpack.Remove(instanceId);

            ReplaceQuickSlotReferences(
                instanceId,
                null);

            removed = item;

            NotifyChanged();

            return true;
        }

        private void ClearEquipmentSlots(
            Guid instanceId)
        {
            EquipmentSlot[] slots = _equipment
                .Where(pair =>
                    pair.Value == instanceId)
                .Select(pair =>
                    pair.Key)
                .ToArray();

            foreach (EquipmentSlot slot in slots)
            {
                _equipment.Remove(slot);
            }
        }

        private void ReplaceQuickSlotReferences(
            Guid previous,
            Guid? replacement)
        {
            for (int i = 0; i < _quickSlots.Length; i++)
            {
                if (_quickSlots[i] == previous)
                {
                    _quickSlots[i] = replacement;
                }
            }
        }

        private void NotifyChanged()
        {
            Revision++;

            Changed?.Invoke();
        }
    }
}
