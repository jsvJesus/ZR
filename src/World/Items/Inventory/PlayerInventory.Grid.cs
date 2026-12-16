using ZoneReborn.World.Items.Inventory.Grid;

namespace ZoneReborn.World.Items.Inventory;

public sealed partial class PlayerInventory
{
    public const int DefaultColumns = 6;
    private static readonly CatalogV2Grid SingleCell = new(1, 1, false);

    public ItemDatabase Database => _database;
    public Guid StorageId => _grid.StorageId;
    public int Columns => _grid.Columns;
    public bool AutoSort { get; private set; }
    public InventoryPlacement? GetPlacement(Guid id) => _grid.Find(id);
    public CatalogV2Grid GetFootprint(ItemInstance item) =>
        _database.Get(item.TypeId).Grid ?? SingleCell;

    public IReadOnlyList<InventoryPlacement>? PreviewSort() =>
        _grid.Sorted()?.Placements.ToArray();

    public bool TrySort(bool autoSort)
    {
        if (_grid.Sorted() is not { } plan)
            return false;

        _grid = plan;
        AutoSort = autoSort;
        NotifyChanged(sort: false);
        return true;
    }

    public void DisableAutoSort()
    {
        if (!AutoSort)
            return;
        AutoSort = false;
        NotifyChanged();
    }

    public bool TryMove(Guid id, InventoryPosition position, Guid? swapId = null)
    {
        if (swapId == null && _grid.Find(id)?.Position == position)
            return true;
        if (!_grid.TryMove(id, position, swapId))
            return false;

        AutoSort = false;
        NotifyChanged();
        return true;
    }

    public bool TrySwap(Guid sourceId, Guid targetId) =>
        _grid.Find(sourceId) is { } source && _grid.Find(targetId) is { } target &&
        TryMove(sourceId, target.Position with { Rotated = source.Position.Rotated }, targetId);

    public bool TryAdd(ItemInstance item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!TryReceive(item, null))
            return false;

        NotifyChanged();
        return true;
    }

    // Validate the entire incoming stack before committing any partial merges.
    private bool TryReceive(ItemInstance item, InventoryPosition? position)
    {
        if (!_database.TryGet(item.TypeId, out var definition) || definition == null ||
            !definition.IsSpawnable || item.Quantity < 1 || item.Quantity > definition.MaxStack)
            return false;

        var ids = new HashSet<Guid>();
        foreach (var part in EnumeratePhysicalItems(item))
            if (part.InstanceId == Guid.Empty || !ids.Add(part.InstanceId))
                return false;
        if (_items.Values.SelectMany(EnumeratePhysicalItems).Any(part => ids.Contains(part.InstanceId)))
            return false;

        ItemInstance? remainder = item;
        List<ItemInstance> updates = [];
        if (definition.IsStackable && position == null)
        {
            foreach (var p in _grid.Placements.OrderBy(p => p.Position.Y).ThenBy(p => p.Position.X))
            {
                var target = _items[p.InstanceId];
                if (target.Quantity >= definition.MaxStack || !target.CanStackWith(_database, remainder))
                    continue;

                var (merged, rest) = target.Merge(_database, remainder);
                updates.Add(merged);
                remainder = rest;
                if (remainder == null)
                    break;
            }
        }

        if (remainder != null)
        {
            if (!_grid.TryAdd(remainder.InstanceId, GetFootprint(remainder), position))
                return false;
            _items.Add(remainder.InstanceId, remainder);
        }
        foreach (var update in updates)
            _items[update.InstanceId] = update;
        return true;
    }

    public bool TryTransferTo(PlayerInventory destination, Guid id,
        long sourceRevision, long destinationRevision, InventoryPosition? position = null)
    {
        if (!CanTransferTo(destination, sourceRevision, destinationRevision) ||
            !_grid.Contains(id) || !destination.TryReceive(_items[id], position))
            return false;

        RemoveTransferredItem(id);
        if (position.HasValue)
            destination.AutoSort = false;

        CompleteTransfer(destination);
        return true;
    }

    public bool TryTransferAllTo(PlayerInventory destination, long sourceRevision, long destinationRevision)
    {
        if (!CanTransferTo(destination, sourceRevision, destinationRevision))
            return false;

        var ids = _grid.Placements.OrderByDescending(p => p.Width * p.Height)
            .ThenBy(p => p.Position.Y).ThenBy(p => p.Position.X)
            .Select(p => p.InstanceId).ToArray();
        if (ids.Length == 0)
            return false;

        // ItemInstance is immutable. Stage both merges and placements on a private copy.
        var plan = destination.CreateEquipmentPreview();
        foreach (var id in ids)
            if (!plan.TryReceive(_items[id], null))
                return false;

        destination._grid = plan._grid;
        foreach (var pair in plan._items)
            destination._items[pair.Key] = pair.Value;
        foreach (var id in ids)
            RemoveTransferredItem(id);
        CompleteTransfer(destination);
        return true;
    }

    private bool CanTransferTo(PlayerInventory destination, long sourceRevision, long destinationRevision) =>
        _equipmentPreviewOwner == null && destination._equipmentPreviewOwner == null &&
        destination.StorageId != StorageId && _database == destination._database &&
        Revision == sourceRevision && destination.Revision == destinationRevision;

    private void RemoveTransferredItem(Guid id)
    {
        _grid.Remove(id);
        _items.Remove(id);
        ReplaceQuickSlotReferences(id, null);
    }

    private void CompleteTransfer(PlayerInventory destination)
    {
        // Both owners and both revisions must be current before subscribers run.
        CommitRevision();
        destination.CommitRevision();
        Changed?.Invoke();
        destination.Changed?.Invoke();
    }

    // Local loot has no authored capacity. Reserve one full row band per item
    // during generation, then trim unused rows. Never truncate a generated drop.
    public static PlayerInventory CreateLootStorage(ItemDatabase database, Guid id,
        IReadOnlyList<ItemInstance> items)
    {
        var shapes = items.Select(item => database.Get(item.TypeId).Grid ?? SingleCell).ToArray();
        int columns = Math.Max(DefaultColumns, shapes.Select(s => s.Width).DefaultIfEmpty().Max());
        int rows = Math.Max(1, shapes.Sum(s => Math.Max(s.Height, s.Width)));
        var storage = new PlayerInventory(database, checked(columns * rows), columns, id);
        foreach (var item in items)
        {
            if (!storage._grid.TryAdd(item.InstanceId, storage.GetFootprint(item)))
                throw new InvalidDataException("Invalid local loot layout.");
            storage._items.Add(item.InstanceId, item);
        }
        int usedRows = storage._grid.Placements.Select(p => p.Position.Y + p.Height)
            .DefaultIfEmpty(1).Max();
        storage._grid.TryResize(usedRows * columns);
        storage.BaseSlots = storage.MaxSlots;
        return storage;
    }
}
