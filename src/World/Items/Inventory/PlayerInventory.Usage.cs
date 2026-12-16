using ZoneReborn.World.Items.Usage;

namespace ZoneReborn.World.Items.Inventory
{
    public sealed partial class PlayerInventory
    {
        public bool TryFillFlask(Guid id)
        {
            if (!_grid.Contains(id) || Find(id) is not { Quantity: 1 } item ||
                item.Condition is <= 0 || _database.Get(item.TypeId) is not
                    { IsEnabled: true, FlaskCapacity: int capacity } ||
                item.UsesRemaining is not int remaining || remaining >= capacity)
                return false;

            _items[id] = item.FillFlask(capacity);
            NotifyChanged();
            return true;
        }

        public bool CanConsume(
            ItemInstance item)
        {
            if (!_grid.Contains(item.InstanceId) ||
                !_items.TryGetValue(item.InstanceId, out var current) ||
                current != item ||
                item.Quantity <= 0 ||
                item.UsesRemaining is <= 0 ||
                item.Condition is <= 0)
            {
                return false;
            }

            if (item.Quantity > 1 &&
                item.UsesRemaining is > 1)
            {
                return false;
            }

            ItemDefinition definition =
                _database.Get(item.TypeId);

            return ItemUseDefinition.Read(definition) != null;
        }

        public bool TryConsume(
            ItemInstance expected)
        {
            if (!CanConsume(expected))
            {
                return false;
            }

            ItemInstance? remaining =
                _database.Get(expected.TypeId).FlaskCapacity.HasValue
                    ? expected.ConsumeUse()
                    : expected.ConsumeOne();

            if (remaining != null)
            {
                _items[expected.InstanceId] = remaining;
            }
            else
            {
                _items.Remove(expected.InstanceId);

                _grid.Remove(expected.InstanceId);

                Guid? replacement = _grid.Ids
                    .Select(id => _items[id])
                    .FirstOrDefault(item =>
                        item.TypeId == expected.TypeId &&
                        CanConsume(item))
                    ?.InstanceId;

                ReplaceQuickSlotReferences(
                    expected.InstanceId,
                    replacement);
            }

            NotifyChanged();

            return true;
        }
    }
}
