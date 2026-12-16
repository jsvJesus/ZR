namespace ZoneReborn.World.Items.Inventory.Grid;

public readonly record struct InventoryPosition(int X, int Y, bool Rotated = false);

public sealed record InventoryPlacement(
    Guid InstanceId, Guid StorageId, InventoryPosition Position, CatalogV2Grid Footprint)
{
    public int Width => Position.Rotated ? Footprint.Height : Footprint.Width;
    public int Height => Position.Rotated ? Footprint.Width : Footprint.Height;
}

// Placements are authoritative. The occupancy index is derived lazily and never serialized.
public sealed class InventoryGrid
{
    private readonly Dictionary<Guid, InventoryPlacement> _entries = [];
    private HashSet<int>? _occupied;
    private int _firstFree;

    public Guid StorageId { get; }
    public int Columns { get; }
    public int Cells { get; private set; }
    public int Rows => BackpackCapacityRules.CalculateRows(Cells, Columns);
    public int UsedCells => _entries.Values.Sum(p => p.Width * p.Height);
    public IEnumerable<Guid> Ids => _entries.Keys;
    public IEnumerable<InventoryPlacement> Placements => _entries.Values;

    public InventoryGrid(Guid storageId, int columns, int cells)
    {
        if (storageId == Guid.Empty)
            throw new ArgumentException("Storage ID is required.", nameof(storageId));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(columns);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cells);
        StorageId = storageId;
        Columns = columns;
        Cells = cells;
    }

    public InventoryGrid Copy()
    {
        var copy = new InventoryGrid(StorageId, Columns, Cells);
        foreach (var entry in _entries)
            copy._entries.Add(entry.Key, entry.Value);
        return copy;
    }

    public bool Contains(Guid id) => _entries.ContainsKey(id);
    public InventoryPlacement? Find(Guid id) => _entries.GetValueOrDefault(id);

    private bool Fits(InventoryPlacement p, int cells)
    {
        var (x, y, rotated) = p.Position;
        return (!rotated || p.Footprint.CanRotate) &&
            x >= 0 && y >= 0 && x <= Columns - p.Width &&
            ((long)y + p.Height - 1) * Columns + x + p.Width <= cells;
    }

    private void Mark(InventoryPlacement p, HashSet<int> occupied)
    {
        for (int y = 0; y < p.Height; y++)
            for (int x = 0; x < p.Width; x++)
                occupied.Add((p.Position.Y + y) * Columns + p.Position.X + x);
    }

    private HashSet<int> Occupied()
    {
        if (_occupied == null)
        {
            _occupied = [];
            foreach (var entry in Placements)
                Mark(entry, _occupied);
        }
        return _occupied;
    }

    private bool Free(InventoryPlacement p)
    {
        if (!Fits(p, Cells))
            return false;

        var occupied = Occupied();
        for (int y = 0; y < p.Height; y++)
            for (int x = 0; x < p.Width; x++)
                if (occupied.Contains((p.Position.Y + y) * Columns + p.Position.X + x))
                    return false;
        return true;
    }

    public bool TryResize(int cells)
    {
        if (cells < 1 || (cells < Cells && Placements.Any(p => !Fits(p, cells))))
            return false;
        Cells = cells;
        return true;
    }

    public bool Remove(Guid id)
    {
        if (!_entries.Remove(id))
            return false;
        _occupied = null;
        _firstFree = 0;
        return true;
    }

    public bool TryAdd(Guid id, CatalogV2Grid footprint, InventoryPosition? position = null) =>
        TryPlace(id, footprint, position, preferRotated: false);

    private bool TryPlace(Guid id, CatalogV2Grid footprint, InventoryPosition? position, bool preferRotated)
    {
        if (id == Guid.Empty || Contains(id) || footprint is not
            { Width: >= 1 and <= CatalogV2GridRules.MaximumDimension,
              Height: >= 1 and <= CatalogV2GridRules.MaximumDimension })
            return false;

        var entry = new InventoryPlacement(id, StorageId, position ?? default, footprint);
        if (Math.Min(footprint.Width, footprint.Height) > Columns ||
            (position.HasValue ? !Free(entry) : !FindSpace(ref entry, preferRotated)))
            return false;

        _entries.Add(id, entry);
        Mark(entry, Occupied());
        return true;
    }

    private bool FindSpace(ref InventoryPlacement entry, bool preferRotated)
    {
        // Keep the current orientation when repacking if it fits at the same origin.
        var occupied = Occupied();
        while (_firstFree < Cells && occupied.Contains(_firstFree))
            _firstFree++;

        for (int index = _firstFree; index < Cells; index++)
        {
            if (occupied.Contains(index))
                continue;

            var pos = new InventoryPosition(index % Columns, index / Columns, preferRotated);
            entry = entry with { Position = pos };
            if (Free(entry))
                return true;
            if (entry.Footprint.CanRotate && entry.Width != entry.Height)
            {
                entry = entry with { Position = pos with { Rotated = !preferRotated } };
                if (Free(entry))
                    return true;
            }
        }
        return false;
    }

    public bool TryMove(Guid id, InventoryPosition target, Guid? swapId = null)
    {
        if (Find(id) is not { } source || swapId == id)
            return false;
        var other = swapId is Guid key ? Find(key) : null;
        if (swapId.HasValue && (other == null || target.X != other.Position.X ||
            target.Y != other.Position.Y))
            return false;

        var plan = Copy();
        plan.Remove(id);
        if (other != null)
            plan.Remove(other.InstanceId);

        if (!plan.TryAdd(id, source.Footprint, target) ||
            (other != null && !plan.TryAdd(other.InstanceId, other.Footprint,
                source.Position with { Rotated = other.Position.Rotated })))
            return false;

        _entries[id] = plan._entries[id];
        if (other != null)
            _entries[other.InstanceId] = plan._entries[other.InstanceId];
        _occupied = plan._occupied;
        _firstFree = plan._firstFree;
        return true;
    }

    public InventoryGrid? Sorted()
    {
        var plan = new InventoryGrid(StorageId, Columns, Cells);
        foreach (var p in Placements.OrderByDescending(p => p.Width * p.Height)
                     .ThenBy(p => p.Position.Y).ThenBy(p => p.Position.X))
            if (!plan.TryPlace(p.InstanceId, p.Footprint, null, p.Position.Rotated))
                return null;
        return plan;
    }
}
