using ZoneReborn.World.Items.Weapons;

namespace ZoneReborn.World.Items.Inventory
{
    public sealed partial class PlayerInventory
    {
        public WeaponMagazineView? GetMagazineView(
            ItemInstance item)
        {
            ItemInstance holder = item;

            ItemDefinition? definition =
                WeaponMagazineRules.GetMagazineDefinition(
                    _database,
                    holder);

            if (definition == null)
            {
                ItemInstance? magazine =
                    item.GetWeaponModule(
                        WeaponModuleKind.Magazine);

                if (magazine == null)
                {
                    return null;
                }

                holder = magazine;

                definition =
                    WeaponMagazineRules.GetMagazineDefinition(
                        _database,
                        holder);
            }

            if (definition == null)
            {
                return null;
            }

            WeaponMagazineState? state =
                holder.MagazineState;

            ItemDefinition? ammo = state == null
                ? null
                : _database.Get(state.AmmoTypeId);

            return new WeaponMagazineView(
                WeaponMagazineRules.GetCapacity(
                    definition,
                    ammo),
                state?.Count ?? 0,
                state?.AmmoTypeId,
                ammo?.Name);
        }

        public double? GetItemWeight(ItemInstance item)
        {
            return item.GetWeight(_database);
        }

        public bool TryLoadMagazine(
            Guid ammoId,
            Guid ownerId,
            int quantity)
        {
            if (quantity <= 0 ||
                ammoId == ownerId ||
                !_grid.Contains(ammoId) ||
                !_items.TryGetValue(
                    ammoId,
                    out ItemInstance? ammo) ||
                !TryResolveMagazine(
                    ownerId,
                    out ItemInstance owner,
                    out ItemInstance magazine,
                    out ItemDefinition magazineDefinition))
            {
                return false;
            }

            ItemDefinition ammoDefinition =
                _database.Get(ammo.TypeId);

            if (!WeaponMagazineRules.CanLoadAmmo(
                    magazineDefinition,
                    ammoDefinition))
            {
                return false;
            }

            WeaponMagazineState? current =
                magazine.MagazineState;

            if (current != null &&
                current.AmmoTypeId != ammo.TypeId)
            {
                return false;
            }

            int capacity =
                WeaponMagazineRules.GetCapacity(
                    magazineDefinition,
                    ammoDefinition);

            int loaded = current?.Count ?? 0;

            int available = Math.Max(
                0,
                capacity - loaded);

            int transferred = Math.Min(
                quantity,
                Math.Min(
                    available,
                    ammo.Quantity));

            if (transferred <= 0)
            {
                return false;
            }

            ItemInstance updatedMagazine =
                magazine.WithMagazineState(
                    new WeaponMagazineState(
                        ammo.TypeId,
                        loaded + transferred));

            ItemInstance updatedOwner =
                ReplaceMagazine(
                    owner,
                    updatedMagazine);

            if (transferred == ammo.Quantity)
            {
                _items.Remove(ammoId);
                _grid.Remove(ammoId);

                ReplaceQuickSlotReferences(
                    ammoId,
                    null);
            }
            else
            {
                var (remaining, _) =
                    ammo.Split(transferred);

                _items[ammoId] = remaining;
            }

            _items[ownerId] = updatedOwner;

            NotifyChanged();

            return true;
        }

        public bool TryUnloadMagazine(Guid ownerId)
        {
            if (!TryResolveMagazine(
                    ownerId,
                    out ItemInstance owner,
                    out ItemInstance magazine,
                    out _) ||
                magazine.MagazineState is not { } state)
            {
                return false;
            }

            ItemDefinition definition =
                _database.Get(state.AmmoTypeId);

            if (!definition.IsSpawnable ||
                definition.Class != ItemClass.Ammo ||
                definition.MaxStack <= 0)
            {
                return false;
            }

            int remaining = state.Count;

            var updatedStacks =
                new Dictionary<Guid, ItemInstance>();

            var createdStacks =
                new List<ItemInstance>();

            foreach (Guid id in _grid.Ids)
            {
                if (remaining == 0)
                {
                    break;
                }

                ItemInstance target = _items[id];

                if (target.TypeId != state.AmmoTypeId)
                {
                    continue;
                }

                int available = Math.Max(
                    0,
                    definition.MaxStack - target.Quantity);

                int transferred = Math.Min(
                    available,
                    remaining);

                if (transferred <= 0)
                {
                    continue;
                }

                ItemInstance source =
                    ItemInstance.Create(
                        _database,
                        state.AmmoTypeId,
                        transferred);

                if (!target.CanStackWith(
                        _database,
                        source))
                {
                    continue;
                }

                var (merged, remainder) =
                    target.Merge(
                        _database,
                        source);

                int moved = transferred -
                            (remainder?.Quantity ?? 0);

                updatedStacks[id] = merged;

                remaining -= moved;
            }

            while (remaining > 0)
            {
                if (createdStacks.Count >= FreeSlots)
                {
                    return false;
                }

                int quantity = Math.Min(
                    remaining,
                    definition.MaxStack);

                createdStacks.Add(
                    ItemInstance.Create(
                        _database,
                        state.AmmoTypeId,
                        quantity));

                remaining -= quantity;
            }

            var plan = _grid.Copy();
            foreach (ItemInstance stack in createdStacks)
                if (!plan.TryAdd(stack.InstanceId, GetFootprint(stack)))
                    return false;

            ItemInstance updatedMagazine =
                magazine.WithMagazineState(null);

            ItemInstance updatedOwner =
                ReplaceMagazine(
                    owner,
                    updatedMagazine);

            _grid = plan;
            foreach (var pair in updatedStacks)
            {
                _items[pair.Key] = pair.Value;
            }

            foreach (ItemInstance item in createdStacks)
            {
                _items.Add(
                    item.InstanceId,
                    item);
            }

            _items[ownerId] = updatedOwner;

            NotifyChanged();

            return true;
        }

        private bool TryResolveMagazine(
            Guid ownerId,
            out ItemInstance owner,
            out ItemInstance magazine,
            out ItemDefinition definition)
        {
            owner = null!;
            magazine = null!;
            definition = null!;

            if (!_items.TryGetValue(
                    ownerId,
                    out ItemInstance? item) ||
                item.Quantity != 1)
            {
                return false;
            }

            ItemDefinition itemDefinition =
                _database.Get(item.TypeId);

            if (!itemDefinition.IsEnabled)
            {
                return false;
            }

            owner = item;

            ItemDefinition? ownMagazine =
                WeaponMagazineRules.GetMagazineDefinition(
                    _database,
                    item);

            if (ownMagazine != null &&
                ownMagazine.IsEnabled)
            {
                magazine = item;
                definition = ownMagazine;

                return true;
            }

            if (itemDefinition.Class != ItemClass.Weapon)
            {
                return false;
            }

            ItemInstance? installed =
                item.GetWeaponModule(
                    WeaponModuleKind.Magazine);

            if (installed == null ||
                installed.Quantity != 1)
            {
                return false;
            }

            ItemDefinition? installedDefinition =
                WeaponMagazineRules.GetMagazineDefinition(
                    _database,
                    installed);

            if (installedDefinition == null ||
                !installedDefinition.IsEnabled)
            {
                return false;
            }

            magazine = installed;
            definition = installedDefinition;

            return true;
        }

        private static ItemInstance ReplaceMagazine(
            ItemInstance owner,
            ItemInstance magazine)
        {
            if (owner.InstanceId == magazine.InstanceId)
            {
                return magazine;
            }

            var modules = owner.WeaponModules.ToDictionary(
                pair => pair.Key,
                pair => pair.Value);

            modules[WeaponModuleKind.Magazine] = magazine;

            return owner.WithWeaponModules(modules);
        }
    }
}
