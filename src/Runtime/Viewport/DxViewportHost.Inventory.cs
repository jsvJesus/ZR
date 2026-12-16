using ZoneReborn.World.Assets;
using ZoneReborn.World.Characters;
using ZoneReborn.World.Items;
using ZoneReborn.World.Items.Inventory;
using ZoneReborn.World.Items.Usage;
using ZoneReborn.World.Characters.Customization;

namespace Runtime.Viewport
{
    public sealed partial class DxViewportHost
    {
        private PlayerInventory? _inventory;

        public PlayerInventory? CurrentInventory =>
            _inventory;

        public event Action? InventoryChanged;

        private void InitializeInventory(
            ItemDatabase database,
            CharacterOutfit outfit,
            AccountSkinCollection skins)
        {
            ReleaseInventory();

            var inventory = new PlayerInventory(
                database,
                maxSlots: 80,
                columns: 10,
                autoSort: true);

            inventory.ConfigureSkins(skins);

            foreach (int typeId in outfit.ItemTypes)
            {
                AddInitialEquipment(
                    inventory,
                    typeId);
            }

            if (outfit.WeaponType is int weaponType)
            {
                AddInitialEquipment(
                    inventory,
                    weaponType);
            }

            if (_assets != null)
            {
                SeedTestInventory(
                    inventory,
                    database,
                    _assets);

                SeedWeaponModuleTest(
                    inventory,
                    database,
                    _assets);

                if (_characterCatalog != null)
                {
                    SeedAdditionalEquipment(
                        inventory,
                        database,
                        _characterCatalog,
                        _assets);
                }
            }

            _inventory = inventory;

            _activeInventoryWeaponId =
                ReadInventoryAppearance(
                    inventory,
                    null,
                    null).ActiveWeapon?.InstanceId;
            _displayedInventoryAppearance = ReadInventoryAppearance(inventory, _activeInventoryWeaponId, null);
            _inventoryAppearanceRefreshRequested = false;
            _inventoryAppearanceRetryAt = 0;

            _inventory = inventory;

            if (_assets != null)
            {
                SeedItemUsageTest(
                    inventory,
                    database,
                    _assets);
            }

            _inventory.Changed +=
                OnInventoryChanged;

            OnInventoryChanged();
        }

        private static void AddInitialEquipment(
            PlayerInventory inventory,
            int typeId)
        {
            ItemDefinition definition =
                inventory.GetDefinition(typeId);

            if (inventory.AppearanceTypes.Contains(typeId) ||
                PlayerInventory.IsAppearanceOnly(definition))
            {
                return;
            }

            EquipmentSlot[] slots =
                EquipmentRules.GetAllowedSlots(definition);

            if (slots.Length == 0)
            {
                return;
            }

            ItemInstance item = ItemInstance.Create(inventory.Database, typeId);
            if (!inventory.TryAdd(item))
            {
                throw new InvalidOperationException(
                    $"Не удалось создать предмет {typeId}.");
            }

            if (!inventory.TryEquip(
                    item.InstanceId,
                    slots[0]))
            {
                throw new InvalidOperationException(
                    $"Не удалось экипировать предмет {typeId}.");
            }
        }

        private static void SeedTestInventory(
            PlayerInventory inventory,
            ItemDatabase database,
            AssetPaths assets)
        {
            string marker = Path.Combine(
                assets.Root,
                "config",
                "inventory-test.enabled");

            if (!File.Exists(marker))
            {
                return;
            }

            ItemClass[] classes =
            [
                ItemClass.Weapon,
                ItemClass.Cloth,
                ItemClass.Ammo,
                ItemClass.Buff,
                ItemClass.Artifact,
                ItemClass.Gadget,
                ItemClass.Loot,
                ItemClass.Part
            ];

            foreach (ItemClass itemClass in classes)
            {
                ItemDefinition? definition =
                    database.Items.OrderByDescending(item => item.Grid != null)
                        .FirstOrDefault(item =>
                        item.Class == itemClass &&
                        item.IsSpawnable &&
                        !item.IsProtected &&
                        item.Weight is > 0 &&
                        !string.IsNullOrWhiteSpace(
                            item.IconPath) &&
                        File.Exists(
                            item.ResolveIconPath(assets)) &&
                        (itemClass != ItemClass.Ammo ||
                         item.MaxStack > 1));

                if (definition == null)
                {
                    continue;
                }

                int quantity =
                    definition.IsStackable
                        ? Math.Min(
                            definition.MaxStack,
                            itemClass == ItemClass.Ammo
                                ? 30
                                : 5)
                        : 1;

                if (!inventory.TryCreate(
                        definition.TypeId,
                        quantity))
                {
                    continue;
                }

                ItemInstance created = inventory.Backpack.First(value =>
                    value.TypeId == definition.TypeId);

                if (itemClass == ItemClass.Ammo)
                {
                    inventory.TryCreate(
                        definition.TypeId,
                        Math.Min(
                            15,
                            definition.MaxStack));
                }

                if (itemClass == ItemClass.Buff &&
                    definition.CanUse)
                {
                    inventory.TryAssignQuickSlot(
                        0,
                        created.InstanceId);
                }
            }
        }

        private static void SeedAdditionalEquipment(
            PlayerInventory inventory,
            ItemDatabase database,
            CharacterEquipmentCatalog catalog,
            AssetPaths assets)
        {
            string marker = Path.Combine(
                assets.Root,
                "config",
                "inventory-test.enabled");

            if (!File.Exists(marker))
            {
                return;
            }

            EquipmentSlot[] slots =
            [
                EquipmentSlot.Helmet,
                EquipmentSlot.Gloves,
                EquipmentSlot.Shoes,
                EquipmentSlot.Armor,
                EquipmentSlot.Backpack,
                EquipmentSlot.PrimaryWeapon,
                EquipmentSlot.SecondaryPrimaryWeapon,
                EquipmentSlot.SecondaryWeapon
            ];

            var existing = inventory.Backpack
                .Concat(inventory.Equipment.Values)

                .Select(item => item.TypeId)

                .ToHashSet();

            foreach (EquipmentSlot slot in slots)
            {
                ItemDefinition? definition =
                    catalog.Items

                        .Select(item =>
                            database.Get(item.TypeId))

                        .Where(item =>
                            item.IsSpawnable &&

                            item.IsEnabled &&

                            !item.IsProtected &&

                            !existing.Contains(
                                item.TypeId) &&

                            item.Weight is > 0 &&

                            EquipmentRules.CanEquip(
                                item,
                                slot) &&

                            !string.IsNullOrWhiteSpace(
                                item.IconPath) &&

                            File.Exists(
                                item.ResolveIconPath(assets)))

                        .OrderByDescending(item => slot == EquipmentSlot.Backpack && item.Grid != null)
                        .ThenBy(item => item.TypeId)

                        .FirstOrDefault();

                if (definition == null)
                {
                    continue;
                }

                if (inventory.TryCreate(
                        definition.TypeId))
                {
                    existing.Add(
                        definition.TypeId);
                }
            }
        }

        private static void SeedWeaponModuleTest(
            PlayerInventory inventory,
            ItemDatabase database,
            AssetPaths assets)
        {
            string marker = Path.Combine(
                assets.Root,
                "config",
                "inventory-test.enabled");

            if (!File.Exists(marker))
            {
                return;
            }

            int[] testItems =
            [
                5190,
                502,
                506,
                531
            ];

            foreach (int typeId in testItems)
            {
                if (!database.TryGet(
                        typeId,
                        out ItemDefinition? definition) ||
                    definition == null ||
                    !definition.IsSpawnable)
                {
                    continue;
                }

                bool exists = inventory.Backpack
                    .Concat(inventory.Equipment.Values)
                    .Any(item => item.TypeId == typeId);

                if (!exists)
                {
                    inventory.TryCreate(typeId);
                }
            }

            int[] testAmmoTypes =
            [
                632,
                633
            ];

            foreach (int typeId in testAmmoTypes)
            {
                if (!database.TryGet(
                        typeId,
                        out ItemDefinition? definition) ||
                    definition == null ||
                    !definition.IsSpawnable ||
                    definition.Class != ItemClass.Ammo)
                {
                    continue;
                }

                bool exists = inventory.Backpack.Any(
                    item => item.TypeId == typeId);

                if (!exists)
                {
                    inventory.TryCreate(
                        typeId,
                        Math.Min(
                            120,
                            definition.MaxStack));
                }
            }
        }

        private void SeedItemUsageTest(
            PlayerInventory inventory,
            ItemDatabase database,
            AssetPaths assets)
        {
            string marker = Path.Combine(
                assets.Root,
                "config",
                "item-use-test.enabled");

            if (!File.Exists(marker) ||
                _playerStats == null)
            {
                return;
            }

            int[] testItems =
            [
                5190,
                502,
                506,
                531,
                510099,

                2050,
                4030,
                4031,
                4651,
                5070,
                5100
            ];

            for (int index = 0;
                 index < testItems.Length;
                 index++)
            {
                int typeId = testItems[index];

                if (!database.TryGet(
                        typeId,
                        out ItemDefinition? definition) ||
                    definition == null ||
                    !definition.IsSpawnable ||
                    ItemUseDefinition.Read(definition) == null)
                {
                    continue;
                }

                ItemInstance? item = inventory.Backpack
                    .FirstOrDefault(value =>
                        value.TypeId == typeId &&
                        inventory.CanConsume(value));

                if (item == null)
                {
                    if (!inventory.TryCreate(typeId))
                    {
                        continue;
                    }

                    item = inventory.Backpack.FirstOrDefault(value =>
                        value.TypeId == typeId && inventory.CanConsume(value));
                    if (item == null)
                        continue;
                }

                inventory.TryAssignQuickSlot(
                    index,
                    item.InstanceId);
            }

            _playerStats.ApplyDamage(
                _playerStats.MaxHitPoints * 0.5f);

            _playerStats.ConsumeStamina(
                _playerStats.MaxStamina * 0.5f);

            _playerStats.ConsumeSatiety(0.65f);

            _playerStats.ConsumeHydration(0.65f);

            _playerStats.SetBleedingStacks(4);

            _playerStats.SetRadiationStacks(20);

            int[] scriptedWeaponTypes =
            [
                2050,
                4030,
                4031,
                4651,
                5070,
                5100
            ];

            foreach (int typeId in scriptedWeaponTypes)
            {
                if (!database.TryGet(
                        typeId,
                        out ItemDefinition? weaponDefinition) ||
                    weaponDefinition == null)
                {
                    continue;
                }

                int? magazineId =
                    weaponDefinition.ReadInt(
                        "BuiltinMagazine");

                if (magazineId is not > 0 ||
                    !database.TryGet(
                        magazineId.Value,
                        out ItemDefinition? magazine) ||
                    magazine == null)
                {
                    continue;
                }

                ItemDefinition? ammo =
                    database.FindClass(ItemClass.Ammo)
                        .Where(definition =>
                            definition.IsSpawnable &&
                            magazine.ReadInt("AmmoClass") != null &&
                            magazine.ReadInt("AmmoClass") ==
                            definition.ReadInt("AmmoClass"))
                        .OrderBy(definition =>
                            definition.TypeId)
                        .FirstOrDefault();

                if (ammo == null)
                {
                    continue;
                }

                if (inventory.Backpack.Any(
                        item => item.TypeId == ammo.TypeId))
                {
                    continue;
                }

                inventory.TryCreate(
                    ammo.TypeId,
                    Math.Min(
                        30,
                        ammo.MaxStack));
            }
        }

        private void OnInventoryChanged()
        {
            if (_inventory != null && _displayedInventoryAppearance != null)
                _inventoryAppearanceRefreshRequested = !SameAppearance(_displayedInventoryAppearance,
                    ReadInventoryAppearance(_inventory, _activeInventoryWeaponId, null));
            if (_inventory != null &&
                _playerStats != null)
            {
                _playerStats.SetCarryWeight(
                    (float)_inventory.TotalWeight,
                    _inventory.BackpackWeightBonus);
            }

            InventoryChanged?.Invoke();
        }

        private void ReleaseInventory()
        {
            ReleaseInventoryWindow();
            ReleaseItemUsage();
            _activeInventoryWeaponId = null;
            _displayedInventoryAppearance = null;
            _inventoryAppearanceRefreshRequested = false;

            if (_inventory == null)
            {
                return;
            }

            _inventory.Changed -=
                OnInventoryChanged;

            _inventory = null;

            InventoryChanged?.Invoke();
        }
    }
}
