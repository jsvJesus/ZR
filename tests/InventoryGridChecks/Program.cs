using ZoneReborn.World.Assets;
using ZoneReborn.World.Items;
using ZoneReborn.World.Items.Inventory;
using ZoneReborn.World.Items.Inventory.Grid;

namespace InventoryGridChecks;

internal static class InventoryGridCheck
{
    private static void Check(bool ok, string scenario)
    {
        if (!ok)
            throw new InvalidOperationException($"Inventory check failed: {scenario}");
    }

    private static void Validate(InventoryGrid grid)
    {
        var occupied = new HashSet<int>();
        foreach (var p in grid.Placements)
        {
            Check(p.StorageId == grid.StorageId && p.InstanceId != Guid.Empty &&
                (!p.Position.Rotated || p.Footprint.CanRotate), "ownership / rotation");
            for (int y = 0; y < p.Height; y++)
            for (int x = 0; x < p.Width; x++)
            {
                int column = p.Position.X + x;
                int cell = (p.Position.Y + y) * grid.Columns + column;
                Check(column >= 0 && column < grid.Columns && cell >= 0 &&
                    cell < grid.Cells && occupied.Add(cell), "bounds / overlap");
            }
        }
        Check(occupied.Count == grid.UsedCells, "occupied area");
    }

    private static void CheckGeometry()
    {
        var grid = new InventoryGrid(Guid.NewGuid(), 6, 16);
        Guid a = Guid.NewGuid(), b = Guid.NewGuid();
        var rect = new CatalogV2Grid(3, 2, true);
        var unit = new CatalogV2Grid(1, 1, false);
        Check(!grid.TryAdd(Guid.Empty, unit) && !grid.TryAdd(a, new(0, 1, false)), "invalid ID / size");
        Check(grid.TryAdd(a, rect) && !grid.TryAdd(a, rect), "unique ID");
        Check(grid.TryMove(a, new(1, 0)) && grid.TryMove(a, new(2, 0, true)), "self overlap");
        Check(!grid.TryMove(a, new(3, 0, true)) && !grid.TryMove(a, new(int.MaxValue, int.MaxValue)),
            "partial row / overflow");
        Check(grid.TryAdd(b, unit, new(0, 0)) && !grid.TryMove(b, new(1, 0, true)), "rotation denied");
        Check(!grid.TryMove(a, new(0, 0)) && grid.TryMove(b, new(2, 0), a), "collision / swap");
        Validate(grid);

        var fragmented = new InventoryGrid(Guid.NewGuid(), 3, 9);
        Check(fragmented.TryAdd(a, unit, new(1, 1)) && !fragmented.TryAdd(b, new(2, 2, true)),
            "fragmented space");

        var random = new Random(7012);
        grid = new InventoryGrid(Guid.NewGuid(), 6, 43);
        for (int i = 0; i < 2500; i++)
        {
            var before = grid.Placements.ToArray();
            var source = before.Length > 0 ? before[random.Next(before.Length)] : null;
            bool success;
            switch (random.Next(5))
            {
                case 0 when source != null:
                    success = grid.Remove(source.InstanceId);
                    break;
                case 1 when source != null:
                    success = grid.TryMove(source.InstanceId,
                        new(random.Next(-1, 7), random.Next(-1, 9), random.Next(2) == 0));
                    break;
                case 2:
                    var sorted = grid.Sorted();
                    success = sorted != null;
                    if (sorted != null)
                    {
                        Check(grid.Ids.ToHashSet().SetEquals(sorted.Ids), "sort identity");
                        grid = sorted;
                    }
                    break;
                default:
                    success = grid.TryAdd(Guid.NewGuid(),
                        new(random.Next(1, 5), random.Next(1, 4), random.Next(2) == 0));
                    break;
            }
            if (!success)
                Check(before.SequenceEqual(grid.Placements), "rollback");
            Validate(grid);
        }
        Console.WriteLine("Geometry and 2500 random operations passed.");
    }

    public static int Main(string[] args)
    {
        string? root = args.FirstOrDefault();
        CheckGeometry();
        var database = ItemDatabase.Read(new AssetPaths(Path.GetFullPath(
            Path.Combine(root ?? Environment.CurrentDirectory, "bin", "packs"))));
        var inventory = new PlayerInventory(database, 40);
        var pack = database.Items.First(d => d.IsBackpack && d.Grid != null);
        var large = database.Items.First(d => d.Grid is { Width: 4, Height: 2, CanRotate: true });
        var stack = database.Items.First(d => d.Class == ItemClass.Ammo && d.MaxStack >= 5 && d.Grid == null);
        Check(inventory.TryCreate(pack.TypeId), "create backpack");
        var bag = inventory.Backpack.Single();
        Check(inventory.UsedSlots == 4 && inventory.TryAutoEquip(bag.InstanceId), "equip backpack");
        Check(inventory.MaxSlots > 40 && inventory.UsedSlots == 0 &&
            inventory.BackpackWeightBonus > 0, "backpack bonuses");
        Check(inventory.TryCreate(large.TypeId) && inventory.UsedSlots == 8, "authored footprint");
        var item = inventory.Backpack.Single();
        Check(inventory.TryMove(item.InstanceId, new(1, 6, true)), "backpack extension");
        long revision = inventory.Revision;
        Check(!inventory.TryUnequip(EquipmentSlot.Backpack) && revision == inventory.Revision &&
            inventory.IsEquipped(bag.InstanceId), "shrink rollback");
        Check(inventory.TrySort(false) && inventory.TryUnequip(EquipmentSlot.Backpack) &&
            inventory.MaxSlots == 40 && inventory.UsedSlots == 12 && inventory.BackpackWeightBonus == 0,
            "sort and shrink");
        var preview = inventory.CreateEquipmentPreview();
        Check(preview.TryAutoEquip(bag.InstanceId) && inventory.UsedSlots == 12 &&
            inventory.TryCommitEquipmentPreview(preview, inventory.Revision) && inventory.UsedSlots == 8,
            "equipment preview");
        var target = new PlayerInventory(database, 1);
        Check(!inventory.TryTransferTo(target, item.InstanceId, inventory.Revision, target.Revision)
            && inventory.Find(item.InstanceId) == item && target.ItemCount == 0, "failed transfer");
        var ammo = ItemInstance.Create(database, stack.TypeId, 4);
        Check(target.TryAdd(ammo) && target.UsedSlots == 1 && !target.TrySplit(ammo.InstanceId, 1, out _),
            "fallback and split rollback");
        Check(target.TryTransferTo(inventory, ammo.InstanceId, target.Revision, inventory.Revision)
            && inventory.Find(ammo.InstanceId) == ammo, "atomic transfer");
        Check(inventory.TrySplit(ammo.InstanceId, 2, out var split) &&
            inventory.TryAssignQuickSlot(0, split) && inventory.TryMerge(split, ammo.InstanceId) &&
            inventory.GetQuickSlot(0)?.InstanceId == ammo.InstanceId &&
            inventory.Find(ammo.InstanceId)?.Quantity == 4, "split / merge / quick reference");
        Check(target.TryCreate(stack.TypeId, stack.MaxStack - 1), "partial stack");
        revision = target.Revision;
        Check(!inventory.TryTransferTo(target, ammo.InstanceId, inventory.Revision, revision) &&
            target.Revision == revision && target.Backpack.Single().Quantity == stack.MaxStack - 1 &&
            inventory.Find(ammo.InstanceId)?.Quantity == 4, "partial merge rollback");
        Check(target.TryCreate(stack.TypeId) && target.Backpack.Single().Quantity == stack.MaxStack,
            "full storage merge");
        var loot = PlayerInventory.CreateLootStorage(database, Guid.NewGuid(),
            [ItemInstance.Create(database, pack.TypeId), ItemInstance.Create(database, stack.TypeId, 2)]);
        var contents = loot.Backpack.ToArray();
        var small = new PlayerInventory(database, 4, 2);
        var room = new PlayerInventory(database, 5, 2);
        int notifications = 0;
        loot.Changed += () =>
        {
            Check(loot.ItemCount == 0 && room.ItemCount == 2 &&
                loot.Revision == 1 && room.Revision == 1, "coherent transfer event");
            notifications++;
        };
        room.Changed += () => notifications++;
        Check(!loot.TryTransferAllTo(small, 0, 0) && small.ItemCount == 0 &&
            small.Revision == 0 && loot.Revision == 0 && loot.Backpack.SequenceEqual(contents),
            "take all rollback after first item");
        Check(!loot.TryTransferAllTo(room, 1, 0) && !loot.TryTransferAllTo(room, 0, 1) &&
            notifications == 0, "stale transfer");
        Check(loot.TryTransferAllTo(room, 0, 0) && notifications == 2 &&
            room.UsedSlots == 5 && contents.All(x => room.Find(x.InstanceId) == x),
            "atomic take all");
        Check(!loot.TryTransferAllTo(room, 1, 1) && notifications == 2, "empty loot");
        Console.WriteLine("Atomic loot transfer and revision checks passed.");
        Console.WriteLine($"V2 inventory passed. Types {pack.TypeId}, {large.TypeId}, {stack.TypeId}.");
        return 0;
    }
}
