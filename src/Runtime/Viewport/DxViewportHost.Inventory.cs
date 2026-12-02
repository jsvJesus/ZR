using ZoneReborn.World.Assets;
using ZoneReborn.World.Characters;
using ZoneReborn.World.Items;
using ZoneReborn.World.Items.Inventory;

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
            CharacterOutfit outfit)
        {
            ReleaseInventory();

            var inventory = new PlayerInventory(
                database,
                maxSlots: 80);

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

            _inventory = inventory;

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

            EquipmentSlot[] slots =
                EquipmentRules.GetAllowedSlots(
                    definition);

            if (slots.Length == 0)
            {
                throw new InvalidDataException(
                    $"Не найдены слоты экипировки для {typeId}.");
            }

            if (!inventory.TryCreate(typeId))
            {
                throw new InvalidOperationException(
                    $"Не удалось создать предмет {typeId}.");
            }

            ItemInstance item =
                inventory.Backpack.Last();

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
                    database.Items.FirstOrDefault(item =>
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

                ItemInstance created =
                    inventory.Backpack.Last();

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
                EquipmentSlot.Jacket,
                EquipmentSlot.Pants,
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

                        .OrderBy(item => item.TypeId)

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

        private void OnInventoryChanged()
        {
            if (_inventory != null &&
                _playerStats != null)
            {
                _playerStats.SetCarryWeight(
                    (float)_inventory.TotalWeight);
            }

            InventoryChanged?.Invoke();
        }

        private void ReleaseInventory()
        {
            ReleaseInventoryWindow();
            _activeInventoryWeaponId = null;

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
