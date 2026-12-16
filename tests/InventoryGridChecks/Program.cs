using ZoneReborn.World.Items.Weapons;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using ZoneReborn.World.Characters;
using ZoneReborn.World.Characters.Customization;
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
        var assets = new AssetPaths(Path.Combine(root ?? Environment.CurrentDirectory, "bin", "packs"));
        var database = ItemDatabase.Read(assets);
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
        var flasks = database.Items.Where(d => d.FlaskCapacity.HasValue).ToArray();
        Check(flasks.Length > 0, "flask catalog entries");
        foreach (var definition in flasks)
        {
            var bottle = ItemInstance.Create(database, definition.TypeId);
            var holder = new PlayerInventory(database, 1);
            Guid id = bottle.InstanceId;
            Check(holder.TryAdd(bottle) && holder.TryAssignQuickSlot(0, id) && !holder.CanConsume(bottle) &&
                holder.TryFillFlask(id) && !holder.TryFillFlask(id), "fill flask");
            for (int sip = 0; sip < definition.FlaskCapacity; sip++)
                Check(holder.TryConsume(holder.Find(id)!), "drink from flask");
            Check(holder.GetQuickSlot(0)?.UsesRemaining == 0 && holder.UsedSlots == 1 &&
                !holder.TryConsume(holder.Find(id)!) && holder.TryFillFlask(id), "keep empty flask");
        }
        Console.WriteLine($"Flask refill and use passed for {flasks.Length} types.");
        CheckNestedItems(database);
        CheckHood(assets, database.SourceDirectory);
        Console.WriteLine($"V2 inventory passed. Types {pack.TypeId}, {large.TypeId}, {stack.TypeId}.");
        return 0;
    }

    private static void CheckNestedItems(ItemDatabase database)
    {
        var holder = new PlayerInventory(database, 8, 4);
        var parent = ItemInstance.Create(database, 5280);
        var nested = parent.GetWeaponModule(WeaponModuleKind.Magazine)!;
        Check(holder.TryAdd(parent) && !holder.TryAdd(nested) && holder.TryAutoEquip(parent.InstanceId) &&
            holder.UsedSlots == 0, "nested ownership");
        var replacement = ItemInstance.Create(database, nested.TypeId);
        var type = database.Get(nested.TypeId);
        var stack = database.Items.First(d => d.Class == ItemClass.Ammo &&
            WeaponMagazineRules.CanLoadAmmo(type, d) && WeaponMagazineRules.GetCapacity(type, d) > 0);
        var unit = ItemInstance.Create(database, stack.TypeId);
        Check(holder.TryAdd(replacement) && holder.TryAdd(unit), "replacement and stack");
        double weight = holder.TotalWeight;
        Check(holder.TryLoadMagazine(unit.InstanceId, replacement.InstanceId, 1) && holder.UsedSlots == 1 &&
            holder.GetPlacement(unit.InstanceId) == null, "consumed stack releases cells");
        var plan = holder.CreateEquipmentPreview();
        Check(plan.TryReloadWeapon(parent.InstanceId) &&
            holder.TryCommitEquipmentPreview(plan, holder.Revision) &&
            holder.GetPlacement(replacement.InstanceId) == null && holder.GetPlacement(nested.InstanceId) != null &&
            holder.Find(parent.InstanceId)?.GetWeaponModule(WeaponModuleKind.Magazine)?.LoadedAmmoCount == 1 &&
            Math.Abs(weight - holder.TotalWeight) < 0.00001, "swap preserves nested state and weight");
        var blocker = ItemInstance.Create(database, 46020);
        Check(holder.TryAdd(blocker), "blocker");
        while (holder.FreeSlots > 0)
            Check(holder.TryCreate(308), "fill remaining cells");
        var revision = holder.Revision;
        Check(!holder.TryUnloadMagazine(parent.InstanceId) && holder.Revision == revision &&
            !holder.TryDetachWeaponModule(parent.InstanceId, replacement.InstanceId, WeaponModuleKind.Magazine) &&
            holder.Revision == revision, "no room rollback");
        Check(holder.TryRemove(blocker.InstanceId, out _) && holder.TryUnloadMagazine(parent.InstanceId) &&
            holder.TryDetachWeaponModule(parent.InstanceId, replacement.InstanceId, WeaponModuleKind.Magazine) &&
            holder.Find(replacement.InstanceId)?.LoadedAmmoCount == 0 &&
            holder.Backpack.Count(x => x.TypeId == stack.TypeId) == 1, "return nested items to grid");
        Console.WriteLine("Nested state, occupied cells and failed operations passed.");
    }

    private static void CheckHood(AssetPaths assets, string source)
    {
        // The production jackets have protection and are intentionally not cosmetic skins.
        // Give a private test catalog one cosmetic jacket without changing the game catalog.
        var temp = Directory.CreateTempSubdirectory("ZoneReborn-inventory-");
        ItemDatabase database;
        try
        {
            foreach (string path in Directory.EnumerateFiles(source, "*.json", SearchOption.AllDirectories))
            {
                string destination = Path.Combine(temp.FullName, Path.GetRelativePath(source, path));
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                if (Path.GetFileName(path) == "jacket_outdoor_31010.json")
                {
                    var jacketData = JsonNode.Parse(File.ReadAllText(path))!;
                    jacketData["source"]!.AsObject().Remove("Defence");
                    File.WriteAllText(destination, jacketData.ToJsonString());
                }
                else File.Copy(path, destination);
            }
            string manifestPath = Path.Combine(temp.FullName, "manifest.json");
            var manifest = JsonNode.Parse(File.ReadAllText(manifestPath))!;
            var files = manifest["files"]!.AsArray().OfType<JsonObject>().ToArray();
            var changed = files.Single(f => f["path"]!.ToString().EndsWith("/jacket_outdoor_31010.json"));
            var bytes = File.ReadAllBytes(Path.Combine(temp.FullName, changed["path"]!.ToString()));
            changed["sha256"] = Convert.ToHexStringLower(SHA256.HashData(bytes));
            string index = string.Join("\n", files.OrderBy(f => f["path"]!.ToString(), StringComparer.Ordinal)
                .Select(f => $"{f["path"]}:{f["sha256"]}"));
            manifest["catalogVersion"] = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(index)));
            File.WriteAllText(manifestPath, manifest.ToJsonString());
            database = ItemDatabase.ReadV2Catalog(assets, temp.FullName, "ru");
        }
        finally
        {
            temp.Delete(recursive: true);
        }

        var outfits = CharacterEquipmentCatalog.Read(assets, database: database);
        var skins = SkinCatalog.Read(database, outfits, assets.Root);
        var wardrobe = new PlayerInventory(database, 40);
        var jacket = skins.Skins.Single(skin => skin.ModelTypeId == 31010);
        Check(!wardrobe.TryToggleHood(jacket.ModelTypeId), "unowned hood");
        wardrobe.ConfigureSkins(new AccountSkinCollection(skins, [jacket.Id], [jacket.Id]));
        var before = outfits.ComposeInventory(wardrobe.AppearanceTypes,
            new Dictionary<EquipmentSlot, int>(), null);
        var outfitPreview = wardrobe.CreateEquipmentPreview();
        Check(outfitPreview.TryToggleHood(jacket.ModelTypeId) &&
            wardrobe.RaisedHoodType == null &&
            wardrobe.TryCommitEquipmentPreview(outfitPreview, wardrobe.Revision), "hood preview");
        var after = outfits.ComposeInventory(wardrobe.AppearanceTypes,
            new Dictionary<EquipmentSlot, int>(), null, raisedHoodType: wardrobe.RaisedHoodType);
        Check(!before.Select(x => x.Model).SequenceEqual(after.Select(x => x.Model)) &&
            wardrobe.TryToggleHood(jacket.ModelTypeId) && wardrobe.RaisedHoodType == null,
            "hood mesh change");
        Console.WriteLine("Hood selection and mesh change passed in a temporary cosmetic catalog.");
    }
}
