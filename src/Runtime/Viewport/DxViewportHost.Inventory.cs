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
