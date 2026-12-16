using ZoneReborn.World.Items.Inventory;
using System.Numerics;
using ZoneReborn.World.Actors;
using ZoneReborn.World.Items;

namespace Runtime.Gameplay.Loot
{
    internal sealed class LootNode
    {
        public Guid Id { get; } = Guid.NewGuid();

        public ActorKind Kind { get; init; }

        public string Name { get; init; } = "";

        public string ModelPath { get; init; } = "";

        public Vector3 Position { get; init; }

        public float Yaw { get; init; }

        public float Radius { get; init; } = 0.3f;

        public float SearchSeconds { get; init; }

        public int RespawnSeconds { get; init; }

        public bool IsDropped { get; init; }

        public bool IsSearched { get; set; }

        public double ExpiresAt { get; init; } =
            double.PositiveInfinity;

        public double RespawnAt { get; set; } =
            double.PositiveInfinity;

        public long Revision { get; private set; }

        public IReadOnlyList<LootSpawnEntry> Entries { get; init; } =
            [];

        public PlayerInventory Storage { get; set; } = null!;

        private IReadOnlyList<ItemInstance>? _items;
        private long _itemsRevision = -1;

        public IReadOnlyList<ItemInstance> Items
        {
            get
            {
                if (_items == null || _itemsRevision != Storage.Revision)
                {
                    _items = Storage.Backpack;
                    _itemsRevision = Storage.Revision;
                }
                return _items;
            }
        }

        public bool IsContainer =>
            Kind is ActorKind.LootContainer
                or ActorKind.LootCrate
                or ActorKind.LootCorpse;

        public bool IsGatherable =>
            Kind == ActorKind.Gatherable;

        public bool IsGroundItem =>
            Kind == ActorKind.LootSpawn;

        public bool CanInteract =>
            IsContainer || Items.Count > 0;

        public Vector3 InteractionCenter =>
            Position + Vector3.UnitY *
            (IsGroundItem ? 0.18f : Radius * 0.75f);

        public void Touch()
        {
            _items = null;
            Revision++;
        }
    }
}
