using System.Numerics;
using System.Text.Json.Serialization;

namespace ZoneReborn.World.Actors
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ActorKind
    {
        PlayerSpawn,
        NpcSpawn,
        MobSpawn,
        LootSpawn,
        LootContainer,
        LootCrate,
        LootCorpse,
        Gatherable
    }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum LootRarity
    {
        Common,
        Uncommon,
        Rare,
        Epic,
        Legendary
    }

    [Flags]
    public enum NpcCapabilities
    {
        None = 0,
        CanTalk = 1,
        QuestGiver = 2,
        NightHighlight = 4,
        CanTrade = 8
    }

    public sealed class LootSpawnEntry
    {
        public string Category { get; set; } = "";
        public int TypeId { get; set; }

        public decimal Chance { get; set; } = 100;
        public LootRarity Rarity { get; set; } = LootRarity.Common;

        public int MinCount { get; set; } = 1;
        public int MaxCount { get; set; } = 1;
    }

    public sealed class LevelActor
    {
        public Guid Id { get; init; } = Guid.NewGuid();

        public ActorKind Kind { get; init; }

        public string Name { get; set; } = "";
        public bool Enabled { get; set; } = true;

        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }

        public float Yaw { get; set; }

        public string TemplateId { get; set; } = "";

        public int NpcId { get; set; }

        public NpcCapabilities NpcFlags { get; set; } = NpcCapabilities.CanTalk;

        public string NpcHeadPreset { get; set; } = "";

        public NpcAppearancePreset NpcAppearance { get; set; } = NpcAppearancePreset.Civilian;

        public string NpcBarterList { get; set; } = "";

        public int NpcFactionId { get; set; }

        public float Radius { get; set; } = 0.65f;
        public int Count { get; set; } = 1;
        public int RespawnSeconds { get; set; } = 60;

        public float SearchSeconds { get; set; } = 3f;

        public string InteractionModel { get; set; } = "";

        [JsonIgnore]
        public bool IsSearchable =>
            Kind is ActorKind.LootContainer
                or ActorKind.LootCrate
                or ActorKind.LootCorpse;

        [JsonIgnore]
        public bool IsGatherable =>
            Kind == ActorKind.Gatherable;

        [JsonIgnore]
        public bool IsLootSource =>
            Kind == ActorKind.LootSpawn ||
            IsSearchable ||
            IsGatherable;

        public string LootCategory { get; set; } = "LOOT";

        public List<LootSpawnLocation> LootLocations { get; set; } = [];

        public List<LootSpawnEntry> Loot { get; set; } = [];

        [JsonIgnore]
        public Vector3 Position
        {
            get => new(X, Y, Z);

            set
            {
                X = value.X;
                Y = value.Y;
                Z = value.Z;
            }
        }

        public static LevelActor Create(
            ActorKind kind,
            Vector3 position,
            float yaw)
        {
            return new LevelActor
            {
                Kind = kind,
                Position = position,
                Yaw = MathF.IEEERemainder(yaw, MathF.Tau),

                Name = kind switch
                {
                    ActorKind.PlayerSpawn => "Player Spawn",
                    ActorKind.NpcSpawn => "NPC Spawn",
                    ActorKind.MobSpawn => "Mob Spawn",
                    ActorKind.LootSpawn => "Loot Spawn",
                    ActorKind.LootContainer => "Loot Container",
                    ActorKind.LootCrate => "Loot Crate",
                    ActorKind.LootCorpse => "Loot Corpse",
                    ActorKind.Gatherable => "Gatherable",
                    _ => "Actor"
                },

                Radius = kind switch
                {
                    ActorKind.MobSpawn => 5f,
                    ActorKind.Gatherable => 0.35f,
                    _ => 0.65f
                },

                RespawnSeconds = kind switch
                {
                    ActorKind.MobSpawn => 300,
                    ActorKind.LootSpawn => 600,
                    ActorKind.LootContainer => 600,
                    ActorKind.LootCrate => 600,
                    ActorKind.LootCorpse => 0,
                    ActorKind.Gatherable => 900,
                    _ => 60
                },

                SearchSeconds = kind switch
                {
                    ActorKind.LootContainer => 5f,
                    ActorKind.LootCrate => 3f,
                    ActorKind.LootCorpse => 4f,
                    ActorKind.Gatherable => 2f,
                    _ => 0f
                }
            };
        }
    }
}
