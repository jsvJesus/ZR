using ZoneReborn.World.Items.Inventory.Grid;

namespace ZoneReborn.World.Items.Inventory
{
    public sealed partial class PlayerInventory
    {
        public const int QuickSlotCount = 6;

        private readonly ItemDatabase _database;

        private readonly Dictionary<Guid, ItemInstance> _items = new();

        private InventoryGrid _grid;

        private readonly Dictionary<EquipmentSlot, Guid> _equipment = new();

        private readonly Guid?[] _quickSlots =
            new Guid?[QuickSlotCount];

        public event Action? Changed;

        public long Revision { get; private set; }

        public int BaseSlots { get; private set; }

        private ItemInstance? EquippedBackpack => GetEquipped(EquipmentSlot.Backpack);

        public int BackpackSlotBonus => MaxSlots - BaseSlots;

        public float BackpackWeightBonus => (float)GetJigsawBackpackCapacity().CarryWeightBonusKg;

        public int MaxSlots => _grid.Cells;

        public int UsedSlots => _grid.UsedCells;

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
            _grid.Ids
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
            int maxSlots,
            int columns = DefaultColumns,
            Guid? storageId = null,
            bool autoSort = false)
        {
            ArgumentNullException.ThrowIfNull(database);

            if (maxSlots < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxSlots));
            }

            _database = database;
            BaseSlots = maxSlots;
            AutoSort = autoSort;
            _grid = new InventoryGrid(storageId ?? Guid.NewGuid(), columns, maxSlots);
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
                (quantity != 1 && (definition.Class == ItemClass.Weapon ||
                    WeaponModuleRules.IsMagazine(definition))))
            {
                return false;
            }

            ItemInstance item = ItemInstance.Create(
                _database,
                typeId,
                quantity);

            return TryAdd(item);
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

            var conflicts = required
                .Where(slot =>
                    _equipment.ContainsKey(slot))
                .Select(slot =>
                    _equipment[slot])
                .Where(id =>
                    id != instanceId)
                .ToHashSet();

            if (!CanEquipWithModules(
                    instanceId,
                    target,
                    required,
                    conflicts))
            {
                return false;
            }

            int cells = MaxSlots;
            if (required.Contains(EquipmentSlot.Backpack))
            {
                int bonus = ResolveCapacity(item).AdditionalCells;
                if (bonus > int.MaxValue - BaseSlots)
                    return false;
                cells = BaseSlots + bonus;
            }
            else if (EquippedBackpack is { } pack && conflicts.Contains(pack.InstanceId))
            {
                cells = BaseSlots;
            }

            var plan = _grid.Copy();
            plan.Remove(instanceId);
            if (!plan.TryResize(cells) ||
                !conflicts.OrderByDescending(id => CatalogV2GridRules.GetArea(GetFootprint(_items[id])))
                    .All(id => plan.TryAdd(id, GetFootprint(_items[id]))))
                return false;

            _grid = plan;
            ClearEquipmentSlots(instanceId);

            foreach (Guid conflict in conflicts)
            {
                ClearEquipmentSlots(conflict);
            }

            foreach (EquipmentSlot slot in required)
            {
                _equipment[slot] = instanceId;
            }

            NotifyChanged();

            return true;
        }

        public bool TryUnequip(
            EquipmentSlot slot, InventoryPosition? position = null)
        {
            if (!_equipment.TryGetValue(
                    slot,
                    out Guid instanceId))
            {
                return false;
            }

            var displaced = new HashSet<Guid>();
            if (!CanUnequipWithModules(instanceId, displaced))
            {
                return false;
            }

            int slotsAfter = EquippedBackpack?.InstanceId == instanceId ? BaseSlots : MaxSlots;
            var plan = _grid.Copy();
            if (!plan.TryResize(slotsAfter) ||
                !plan.TryAdd(instanceId, GetFootprint(_items[instanceId]), position) ||
                !displaced.All(id => plan.TryAdd(id, GetFootprint(_items[id]))))
                return false;

            _grid = plan;
            ClearEquipmentSlots(instanceId);
            foreach (Guid id in displaced)
                ClearEquipmentSlots(id);

            NotifyChanged();

            return true;
        }

        public bool TrySplit(
            Guid instanceId,
            int quantity,
            out Guid separatedId)
        {
            separatedId = Guid.Empty;

            if (!_grid.Contains(instanceId) ||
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

            if (!_grid.TryAdd(separated.InstanceId, GetFootprint(separated)))
                return false;

            _items[instanceId] = remaining;

            _items.Add(
                separated.InstanceId,
                separated);

            separatedId = separated.InstanceId;

            NotifyChanged();

            return true;
        }

        public bool TryMerge(
            Guid sourceId,
            Guid targetId)
        {
            if (sourceId == targetId ||
                !_grid.Contains(sourceId) ||
                !_grid.Contains(targetId))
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
                _grid.Remove(sourceId);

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

            if (!_grid.Contains(instanceId) ||
                !_items.Remove(
                    instanceId,
                    out ItemInstance? item))
            {
                return false;
            }

            _grid.Remove(instanceId);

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

        private void CommitRevision(bool sort = true)
        {
            if (sort && AutoSort && _grid.Sorted() is { } sorted)
                _grid = sorted;

            Revision++;
        }

        private void NotifyChanged(bool sort = true)
        {
            CommitRevision(sort);
            Changed?.Invoke();
        }
    }
}
