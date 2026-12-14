using ZoneReborn.World.Assets;
using ZoneReborn.World.Items;

namespace ZoneReborn.World.Actors
{
    public sealed record ActorItemDefinition(
        int TypeId,
        int CategoryId,
        string Category,
        string Name)
    {
        public string ModelPath { get; init; } = "";

        public ItemDefinition? Definition { get; init; }

        public ItemIntegrationStatus? Integration => Definition?.Integration;

        public override string ToString()
        {
            return $"[{TypeId}] {Name}";
        }
    }

    public sealed class ActorItemCatalog
    {
        public static readonly string[] Categories =
        [
            "AMMO",
            "ARTIFACT",
            "BUFF",
            "CLOTH",
            "EXPLOSION",
            "GADGET",
            "LOOT",
            "PART",
            "WEAPON"
        ];

        public ItemDatabase Database { get; }

        public IReadOnlyList<ActorItemDefinition> Items { get; }

        public IReadOnlyList<string> Warnings =>
            Database.Warnings;

        private ActorItemCatalog(
            ItemDatabase database,
            IReadOnlyList<ActorItemDefinition> items)
        {
            Database = database;
            Items = items;
        }

        public static ActorItemCatalog Read(
            AssetPaths assets,
            CancellationToken cancellationToken = default)
        {
            ItemDatabase database = ItemDatabase.Read(
                assets,
                cancellationToken);

            var items = new List<ActorItemDefinition>();

            foreach (ItemDefinition item in database.AllItems)
            {
                cancellationToken.ThrowIfCancellationRequested();

                items.Add(new ActorItemDefinition(
                    item.TypeId,
                    item.CatalogCategoryId,
                    item.Category,
                    item.Name)
                {
                    ModelPath = item.ResolveWorldModel(assets),
                    Definition = item
                });
            }

            ActorItemDefinition[] result = items
                .OrderBy(item => item.Category)
                .ThenBy(item => item.Name)
                .ThenBy(item => item.TypeId)
                .ToArray();

            return new ActorItemCatalog(
                database,
                Array.AsReadOnly(result));
        }

        public ActorItemDefinition[] FindCategory(string category)
        {
            return Items
                .Where(item => item.Category == category)
                .ToArray();
        }
    }
}
