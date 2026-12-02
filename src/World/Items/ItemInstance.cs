namespace ZoneReborn.World.Items
{
    public sealed record ItemInstance
    {
        public Guid InstanceId { get; private init; }

        public int TypeId { get; private init; }

        public int Quantity { get; private init; }

        public double? Condition { get; private init; }

        public int? UsesRemaining { get; private init; }

        private ItemInstance()
        {
        }

        public static ItemInstance Create(
            ItemDatabase database,
            int typeId,
            int quantity = 1)
        {
            ItemDefinition definition = database.Get(typeId);

            if (!definition.IsSpawnable)
            {
                throw new InvalidOperationException(
                    $"Item {typeId} cannot be spawned.");
            }

            if (quantity < 1 ||
                quantity > definition.MaxStack)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(quantity));
            }

            return new ItemInstance
            {
                InstanceId = Guid.NewGuid(),
                TypeId = typeId,
                Quantity = quantity,
                Condition = definition.MaxCondition,
                UsesRemaining = definition.InitialUses
            };
        }

        public double? GetWeight(ItemDatabase database)
        {
            return database.Get(TypeId).Weight * Quantity;
        }

        public decimal? GetCost(ItemDatabase database)
        {
            return database.Get(TypeId).Cost * Quantity;
        }

        public bool ShouldDropOnDeath(ItemDatabase database)
        {
            return database.Get(TypeId).DropOnDeath;
        }

        public double? GetConditionPercent(ItemDatabase database)
        {
            double? maximum =
                database.Get(TypeId).MaxCondition;

            if (maximum == null ||
                maximum <= 0 ||
                Condition == null)
            {
                return null;
            }

            return Math.Clamp(
                Condition.Value / maximum.Value * 100,
                0,
                100);
        }

        public ItemInstance DamageCondition(double amount)
        {
            if (!double.IsFinite(amount) || amount < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(amount));
            }

            if (Condition == null)
            {
                return this;
            }

            return this with
            {
                Condition = Math.Max(
                    0,
                    Condition.Value - amount)
            };
        }

        public ItemInstance Repair(
            ItemDatabase database,
            double amount)
        {
            if (!double.IsFinite(amount) || amount < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(amount));
            }

            double? maximum =
                database.Get(TypeId).MaxCondition;

            if (Condition == null || maximum == null)
            {
                return this;
            }

            return this with
            {
                Condition = Math.Min(
                    maximum.Value,
                    Condition.Value + amount)
            };
        }

        public ItemInstance ConsumeUse()
        {
            if (UsesRemaining is not > 0)
            {
                throw new InvalidOperationException(
                    "Item has no remaining uses.");
            }

            return this with
            {
                UsesRemaining = UsesRemaining.Value - 1
            };
        }

        public ItemInstance? ConsumeOne()
        {
            if (UsesRemaining is <= 0)
            {
                throw new InvalidOperationException(
                    "Предмет полностью израсходован.");
            }

            if (UsesRemaining is > 1)
            {
                if (Quantity != 1)
                {
                    throw new InvalidOperationException(
                        "Сначала необходимо разделить упаковки.");
                }

                return ConsumeUse();
            }

            return Quantity > 1
                ? this with
                {
                    Quantity = Quantity - 1
                }
                : null;
        }

        public bool CanStackWith(
            ItemDatabase database,
            ItemInstance other)
        {
            ArgumentNullException.ThrowIfNull(other);

            return InstanceId != other.InstanceId &&
                   TypeId == other.TypeId &&
                   Condition == other.Condition &&
                   UsesRemaining == other.UsesRemaining &&
                   database.Get(TypeId).IsStackable;
        }

        public (
            ItemInstance Remaining,
            ItemInstance Separated) Split(int quantity)
        {
            if (quantity <= 0 ||
                quantity >= Quantity)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(quantity));
            }

            ItemInstance remaining = this with
            {
                Quantity = Quantity - quantity
            };

            ItemInstance separated = this with
            {
                InstanceId = Guid.NewGuid(),
                Quantity = quantity
            };

            return (remaining, separated);
        }

        public (
            ItemInstance Target,
            ItemInstance? Remaining) Merge(
                ItemDatabase database,
                ItemInstance other)
        {
            if (!CanStackWith(database, other))
            {
                throw new InvalidOperationException(
                    "Items cannot be stacked.");
            }

            int maximum =
                database.Get(TypeId).MaxStack;

            int available = Math.Max(
                0,
                maximum - Quantity);

            int transferred = Math.Min(
                available,
                other.Quantity);

            ItemInstance target = this with
            {
                Quantity = Quantity + transferred
            };

            int remainder = other.Quantity - transferred;

            ItemInstance? remaining = remainder > 0
                ? other with
                {
                    Quantity = remainder
                }
                : null;

            return (target, remaining);
        }
    }
}
