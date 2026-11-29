using System.Text.Json;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Characters;

namespace ZoneReborn.World.Items
{
    public sealed class ItemDatabase
    {
        private static readonly object SyncRoot = new();

        private static readonly Dictionary<string, ItemDatabase> Cache =
            new(OperatingSystem.IsWindows()
                ? StringComparer.OrdinalIgnoreCase
                : StringComparer.Ordinal);

        private static readonly ItemClass[] Classes =
        [
            ItemClass.Ammo,
            ItemClass.Artifact,
            ItemClass.Buff,
            ItemClass.Cloth,
            ItemClass.Explosion,
            ItemClass.Gadget,
            ItemClass.Loot,
            ItemClass.Part,
            ItemClass.Weapon
        ];

        private readonly Dictionary<int, ItemDefinition> _byId;

        private readonly Dictionary<ItemClass, ItemDefinition[]> _byClass;

        public string SourceDirectory { get; }

        public IReadOnlyList<ItemDefinition> Items { get; }

        public IReadOnlyList<string> Warnings { get; }

        public int Count => Items.Count;

        private ItemDatabase(
            string sourceDirectory,
            Dictionary<int, ItemDefinition> items,
            List<string> warnings)
        {
            SourceDirectory = sourceDirectory;

            _byId = items;

            ItemDefinition[] visible = items.Values
                .Where(item => item.IsSpawnable)
                .OrderBy(item => item.Class)
                .ThenBy(item => item.Name)
                .ThenBy(item => item.TypeId)
                .ToArray();

            Items = Array.AsReadOnly(visible);

            Warnings = Array.AsReadOnly(warnings.ToArray());

            _byClass = visible
                .GroupBy(item => item.Class)
                .ToDictionary(
                    group => group.Key,
                    group => group.ToArray());
        }

        public static ItemDatabase Read(
            AssetPaths assets,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(assets);

            cancellationToken.ThrowIfCancellationRequested();

            lock (SyncRoot)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (Cache.TryGetValue(
                        assets.Root,
                        out ItemDatabase? database))
                {
                    return database;
                }

                database = Load(
                    assets,
                    cancellationToken);

                Cache.Add(assets.Root, database);

                return database;
            }
        }

        private static ItemDatabase Load(
            AssetPaths assets,
            CancellationToken cancellationToken)
        {
            string directory = Path.Combine(
                assets.Root,
                "items");

            Dictionary<int, ItemOverride> overrides =
                ReadOverrides(directory);

            var items = new Dictionary<int, ItemDefinition>();

            var warnings = new List<string>();

            ItemLocalization localization = ItemLocalization.Read(
                assets,
                warnings,
                cancellationToken);

            foreach (ItemClass itemClass in Classes)
            {
                cancellationToken.ThrowIfCancellationRequested();

                string category =
                    itemClass.ToString().ToUpperInvariant();

                string path = Path.Combine(
                    directory,
                    $"{category}.pyson");

                object? root = PysonLiteralReader.Read(
                    path,
                    cancellationToken);

                if (root is not List<object?> entries)
                {
                    throw new InvalidDataException(
                        $"Invalid item catalog: {path}");
                }

                foreach (object? entry in entries)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    if (entry is not Dictionary<object, object?> data ||
                        !data.TryGetValue("TypeID", out object? rawId) ||
                        rawId is not long id ||
                        id < 0 ||
                        id > int.MaxValue)
                    {
                        throw new InvalidDataException(
                            $"Invalid TypeID in {path}");
                    }

                    if (id == 0 && itemClass != ItemClass.Weapon)
                    {
                        throw new InvalidDataException(
                            $"Unexpected TypeID 0 in {path}");
                    }

                    int typeId = (int)id;

                    overrides.TryGetValue(
                        typeId,
                        out ItemOverride? itemOverride);

                    var definition = new ItemDefinition(
                        typeId,
                        itemClass,
                        data,
                        itemOverride,
                        localization);

                    if (!items.TryAdd(typeId, definition))
                    {
                        throw new InvalidDataException(
                            $"Duplicate item TypeID: {typeId}");
                    }
                }
            }

            foreach (int typeId in overrides.Keys)
            {
                if (!items.ContainsKey(typeId))
                {
                    warnings.Add(
                        $"Override references unknown item {typeId}.");
                }
            }

            int missingDescriptions = items.Values.Count(
                item => item.IsSpawnable &&
                        string.IsNullOrWhiteSpace(item.Description));

            if (missingDescriptions > 0)
            {
                warnings.Add(
                    $"Items without descriptions: {missingDescriptions}");
            }

            return new ItemDatabase(
                directory,
                items,
                warnings);
        }

        public ItemDefinition Get(int typeId)
        {
            if (!_byId.TryGetValue(
                    typeId,
                    out ItemDefinition? item))
            {
                throw new KeyNotFoundException(
                    $"Unknown item TypeID: {typeId}");
            }

            return item;
        }

        public bool TryGet(
            int typeId,
            out ItemDefinition? item)
        {
            return _byId.TryGetValue(typeId, out item);
        }

        public IReadOnlyList<ItemDefinition> FindClass(
            ItemClass itemClass)
        {
            return _byClass.TryGetValue(
                itemClass,
                out ItemDefinition[]? items)
                ? Array.AsReadOnly(items)
                : Array.Empty<ItemDefinition>();
        }

        public ItemDefinition[] FindCategory(int categoryId)
        {
            return Items
                .Where(item => item.CategoryId == categoryId)
                .ToArray();
        }

        public ItemDefinition[] Search(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return Items.ToArray();
            }

            text = text.Trim();

            return Items.Where(item =>
                    item.Name.Contains(
                        text,
                        StringComparison.OrdinalIgnoreCase) ||
                    item.ScriptName.Contains(
                        text,
                        StringComparison.OrdinalIgnoreCase) ||
                    item.TypeId.ToString() == text)
                .ToArray();
        }

        internal IEnumerable<Dictionary<object, object?>>
            GetSourceEntries(ItemClass itemClass)
        {
            return _byId.Values
                .Where(item => item.Class == itemClass)
                .Select(item => item.Source);
        }

        public static ItemDatabase ReadForEditor(
            AssetPaths assets,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(assets);

            return Load(assets, cancellationToken);
        }

        public static void SaveOverride(
            string directory,
            int typeId,
            ItemOverride itemOverride)
        {
            ArgumentNullException.ThrowIfNull(itemOverride);

            if (typeId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(typeId));
            }

            if (itemOverride.MaxStack is < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(itemOverride.MaxStack));
            }

            Directory.CreateDirectory(directory);

            Dictionary<int, ItemOverride> overrides =
                ReadOverrides(directory);

            overrides[typeId] = itemOverride;

            string path = Path.Combine(
                directory,
                "overrides.json");

            string temporaryPath = path + ".tmp";

            string json = JsonSerializer.Serialize(
                overrides,
                new JsonSerializerOptions
                {
                    WriteIndented = true,
                    DefaultIgnoreCondition =
                        System.Text.Json.Serialization
                            .JsonIgnoreCondition.WhenWritingNull
                });

            try
            {
                File.WriteAllText(temporaryPath, json);

                File.Move(
                    temporaryPath,
                    path,
                    overwrite: true);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
        }

        public static Dictionary<int, ItemOverride> ReadOverrides(
            string directory)
        {
            string path = Path.Combine(
                directory,
                "overrides.json");

            if (!File.Exists(path))
            {
                return new Dictionary<int, ItemOverride>();
            }

            return JsonSerializer.Deserialize<
                Dictionary<int, ItemOverride>>(
                    File.ReadAllText(path),
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    })
                ?? new Dictionary<int, ItemOverride>();
        }
    }
}
