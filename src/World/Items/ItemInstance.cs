using System.Collections.ObjectModel;
using ZoneReborn.World.Items.Inventory;
using ZoneReborn.World.Items.Weapons;

namespace ZoneReborn.World.Items
{
    public sealed record ItemInstance
    {
        public Guid InstanceId { get; private init; }

        public int TypeId { get; private init; }

        public int Quantity { get; private init; }

        public double? Condition { get; private init; }

        public int? UsesRemaining { get; private init; }

        public WeaponMagazineState? MagazineState { get; private init; }
        public int LoadedAmmoCount => MagazineState?.Count ?? 0;
        public int? LoadedAmmoTypeId => MagazineState?.AmmoTypeId;

        internal ItemInstance WithMagazineState(
            WeaponMagazineState? state)
        {
            if (Quantity != 1)
            {
                throw new InvalidOperationException(
                    "Magazine state requires a single item.");
            }

            if (state != null &&
                (state.AmmoTypeId <= 0 || state.Count <= 0))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(state));
            }

            return this with
            {
                MagazineState = state
            };
        }

        public IReadOnlyDictionary<WeaponModuleKind, ItemInstance> WeaponModules
        {
            get;
            private init;
        } = new ReadOnlyDictionary<WeaponModuleKind, ItemInstance>(
            new Dictionary<WeaponModuleKind, ItemInstance>());

        private ItemInstance()
        {
        }

        internal ItemInstance WithWeaponModules(
            IReadOnlyDictionary<WeaponModuleKind, ItemInstance> modules)
        {
            return this with
            {
                WeaponModules =
                new ReadOnlyDictionary<WeaponModuleKind, ItemInstance>(
                    modules.ToDictionary(
                        pair => pair.Key,
                        pair => pair.Value))
            };
        }

        public ItemInstance? GetWeaponModule(WeaponModuleKind kind)
        {
            return WeaponModules.TryGetValue(kind, out ItemInstance? module)
                ? module
                : null;
        }

        public static ItemInstance Create(
            ItemDatabase database,
            int typeId,
            int quantity = 1)
        {
            ItemDefinition definition =
                database.Get(typeId);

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

            if ((definition.Class == ItemClass.Weapon ||
                 WeaponModuleRules.IsMagazine(definition)) &&
                quantity != 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(quantity));
            }

            var instance = new ItemInstance
            {
                InstanceId = Guid.NewGuid(),
                TypeId = typeId,
                Quantity = quantity,
                Condition = definition.MaxCondition,
                UsesRemaining = definition.FlaskCapacity.HasValue ? 0 : definition.InitialUses
            };

            if (definition.Class == ItemClass.Weapon)
            {
                instance = WeaponDefaultComponents.Initialize(
                    database,
                    instance);
            }

            return instance;
        }

        public double? GetWeight(ItemDatabase database)
        {
            double? total =
                database.Get(TypeId).Weight * Quantity;

            if (MagazineState is { } magazine)
            {
                double? ammoWeight =
                    database.Get(magazine.AmmoTypeId).Weight;

                if (ammoWeight.HasValue)
                {
                    total = (total ?? 0d) +
                            ammoWeight.Value * magazine.Count;
                }
            }

            foreach (ItemInstance module in WeaponModules.Values)
            {
                double? weight = module.GetWeight(database);

                if (weight.HasValue)
                {
                    total = (total ?? 0d) + weight.Value;
                }
            }

            return total;
        }

        public int GetUnknownWeightCount(
            ItemDatabase database)
        {
            int count =
                database.Get(TypeId).Weight.HasValue ? 0 : 1;

            if (MagazineState is { } magazine &&
                !database.Get(magazine.AmmoTypeId).Weight.HasValue)
            {
                count++;
            }

            return count + WeaponModules.Values.Sum(
                module => module.GetUnknownWeightCount(database));
        }

        public decimal? GetCost(ItemDatabase database)
        {
            decimal? total =
                database.Get(TypeId).Cost * Quantity;

            if (MagazineState is { } magazine)
            {
                decimal? ammoCost =
                    database.Get(magazine.AmmoTypeId).Cost;

                if (ammoCost.HasValue)
                {
                    total = (total ?? 0m) +
                            ammoCost.Value * magazine.Count;
                }
            }

            foreach (ItemInstance module in WeaponModules.Values)
            {
                decimal? cost = module.GetCost(database);

                if (cost.HasValue)
                {
                    total = (total ?? 0m) + cost.Value;
                }
            }

            return total;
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

        internal ItemInstance FillFlask(int capacity) => this with { UsesRemaining = capacity };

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

            ItemDefinition definition =
                database.Get(TypeId);

            return InstanceId != other.InstanceId &&
                   TypeId == other.TypeId &&
                   definition.Class != ItemClass.Weapon &&
                   !WeaponModuleRules.IsMagazine(definition) &&
                   MagazineState == null &&
                   other.MagazineState == null &&
                   WeaponModules.Count == 0 &&
                   other.WeaponModules.Count == 0 &&
                   Condition == other.Condition &&
                   UsesRemaining == other.UsesRemaining &&
                   definition.FlaskCapacity == null && definition.IsStackable;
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
