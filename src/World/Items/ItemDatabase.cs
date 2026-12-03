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

        public IReadOnlyList<ItemDefinition> AllItems { get; }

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

            AllItems = Array.AsReadOnly(
                items.Values
                    .Where(item => item.TypeId > 0)
                    .OrderBy(item => item.Class)
                    .ThenBy(item => item.Name)
                    .ThenBy(item => item.TypeId)
                    .ToArray());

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

            var originals = new Dictionary<
                int,
                (ItemClass Class, Dictionary<object, object?> Data)>();

            var warnings = new List<string>();

            ItemLocalization localization = ItemLocalization.Read(
                assets,
                warnings,
                cancellationToken);

            string effectPath = Path.Combine(directory, "effects.pyson");
            var carryWeightEffects = new Dictionary<long, float>();
            if (File.Exists(effectPath))
            {
                carryWeightEffects = CarryWeightEffects.Read(effectPath, cancellationToken);
            }
            else
            {
                warnings.Add($"Effects catalog missing, using item WeightModifyer values: {effectPath}");
            }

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

                    if (!originals.TryAdd(
                            typeId,
                            (itemClass, data)))
                    {
                        throw new InvalidDataException(
                            $"Повторный оригинальный TypeID: {typeId}");
                    }

                    overrides.TryGetValue(
                        typeId,
                        out ItemOverride? itemOverride);

                    if (itemOverride?.CustomClass != null)
                    {
                        throw new InvalidDataException(
                            $"Собственный предмет конфликтует с ID оригинала: {typeId}");
                    }

                    Dictionary<object, object?> effectiveData =
                        ItemPropertyFields.Apply(
                            data,
                            itemClass,
                            false,
                            itemOverride?.Properties,
                            assets);

                    var definition = new ItemDefinition(
                        typeId,
                        itemClass,
                        effectiveData,
                        itemOverride,
                        localization,
                        carryWeightEffects);

                    if (!items.TryAdd(typeId, definition))
                    {
                        throw new InvalidDataException(
                            $"Duplicate item TypeID: {typeId}");
                    }
                }
            }

            foreach (var pair in overrides
                         .Where(pair => pair.Value.CustomClass != null)
                         .OrderBy(pair => pair.Key))
            {
                cancellationToken.ThrowIfCancellationRequested();

                int typeId = pair.Key;

                ItemOverride itemOverride = pair.Value;

                ItemClass itemClass = itemOverride.CustomClass!.Value;

                if (typeId < 1_000_000 ||
                    !Enum.IsDefined(typeof(ItemClass), itemClass))
                {
                    throw new InvalidDataException(
                        $"Некорректный собственный предмет: {typeId}");
                }

                Dictionary<object, object?> source;

                if (itemOverride.TemplateTypeId is int templateId)
                {
                    if (!originals.TryGetValue(
                            templateId,
                            out var template) ||
                        template.Class != itemClass)
                    {
                        throw new InvalidDataException(
                            $"Не найден шаблон {templateId} для предмета {typeId}.");
                    }

                    source = ItemPropertyFields.Copy(
                        template.Data);
                }
                else
                {
                    source = CreateBlankSource(itemClass);
                }

                source["TypeID"] = (long)typeId;

                source["_script_name_"] = $"CUSTOM_{typeId}";

                source["isOldItem"] = false;

                Dictionary<object, object?> effectiveData =
                    ItemPropertyFields.Apply(
                        source,
                        itemClass,
                        true,
                        itemOverride.Properties,
                        assets);

                var definition = new ItemDefinition(
                    typeId,
                    itemClass,
                    effectiveData,
                    itemOverride,
                    localization,
                    carryWeightEffects);

                if (!items.TryAdd(typeId, definition))
                {
                    throw new InvalidDataException(
                        $"Повторный TypeID: {typeId}");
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

        private static Dictionary<object, object?> CreateBlankSource(
            ItemClass itemClass)
        {
            if (itemClass is ItemClass.Weapon or ItemClass.Cloth)
            {
                throw new InvalidDataException(
                    "Для оружия и одежды необходимо выбрать шаблон.");
            }

            var source = new Dictionary<object, object?>
            {
                ["Category"] = itemClass switch
                {
                    ItemClass.Ammo => 8L,
                    ItemClass.Artifact => 37L,
                    ItemClass.Buff => 35L,
                    ItemClass.Explosion => 33L,
                    _ => 42L
                },

                ["Weight"] = 0d,
                ["Cost"] = 0L,
                ["MaxCondition"] = 0L,
                ["IconName"] = "",
                ["ModelPath"] = "",
                ["OnFlorModel"] = "",

                ["ModelNames"] =
                    new Dictionary<object, object?>()
            };

            if (itemClass == ItemClass.Buff)
            {
                source["CanUse"] = true;

                source["PackageSize"] = 1L;

                source["InconstantProperties"] =
                    new Dictionary<object, object?>
                    {
                        [0L] = 1L
                    };

                source["Action_use_time"] = 0d;

                source["Effect"] = new Dictionary<object, object?>
                {
                    [0L] = 0L
                };

                source["SubEffects"] = new List<object?>();
            }

            if (itemClass is ItemClass.Ammo or ItemClass.Explosion)
            {
                long damageType =
                    itemClass == ItemClass.Ammo ? 1L : 2L;

                source["Penetration"] = 0d;

                source["DamageMain"] =
                    new Dictionary<object, object?>
                    {
                        [damageType] = new List<object?>
                        {
                            0d,
                            0d
                        }
                    };
            }

            return source;
        }

        public int CreateCustom(
            ItemClass itemClass,
            ItemDefinition? template,
            bool copy)
        {
            if (!Enum.IsDefined(typeof(ItemClass), itemClass))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(itemClass));
            }

            bool equipment =
                itemClass is ItemClass.Weapon or ItemClass.Cloth;

            if (copy && template == null)
            {
                throw new InvalidOperationException(
                    "Выберите предмет для копирования.");
            }

            if (equipment && template == null)
            {
                throw new InvalidOperationException(
                    "Выберите шаблон оружия или одежды.");
            }

            if (template != null &&
                (template.Class != itemClass ||
                 template.TypeId <= 0 ||
                 template.IsProtected))
            {
                throw new InvalidOperationException(
                    "Выбранный предмет нельзя использовать как шаблон.");
            }

            Dictionary<int, ItemOverride> overrides =
                ReadOverrides(SourceDirectory);

            int maximum = _byId.Keys
                .Concat(overrides.Keys)
                .Where(id => id >= 1_000_000)
                .DefaultIfEmpty(999_999)
                .Max();

            int typeId = checked(maximum + 1);

            int? templateTypeId = template == null
                ? null
                : template.IsCustom
                    ? template.TemplateTypeId
                    : template.TypeId;

            if (equipment && templateTypeId == null)
            {
                throw new InvalidOperationException(
                    "У экипировки отсутствует оригинальный шаблон.");
            }

            ItemOverride? templateOverride = null;

            if (template != null)
            {
                overrides.TryGetValue(
                    template.TypeId,
                    out templateOverride);
            }

            var itemOverride = new ItemOverride
            {
                CustomClass = itemClass,

                TemplateTypeId = templateTypeId,

                Enabled = false,

                Name = copy
                    ? $"{template!.Name} (копия)"
                    : $"Новый предмет {typeId}",

                Description = copy
                    ? template!.Description
                    : null,

                DropOnDeath = template?.DropOnDeath ?? true,

                MaxStack = template?.MaxStack ??
                    (itemClass is ItemClass.Ammo or
                        ItemClass.Explosion or
                        ItemClass.Loot
                        ? 1000
                        : 1),

                Properties =
                    templateOverride?.Properties == null
                        ? null
                        : new Dictionary<string, string>(
                            templateOverride.Properties,
                            StringComparer.Ordinal)
            };

            SaveOverride(
                SourceDirectory,
                typeId,
                itemOverride);

            return typeId;
        }

        public void SaveChanges(
            AssetPaths assets,
            int typeId,
            ItemOverride itemOverride)
        {
            ArgumentNullException.ThrowIfNull(assets);
            ArgumentNullException.ThrowIfNull(itemOverride);

            ItemDefinition item = Get(typeId);

            if (itemOverride.CustomClass !=
                (item.IsCustom ? item.Class : (ItemClass?)null) ||
                itemOverride.TemplateTypeId != item.TemplateTypeId)
            {
                throw new InvalidOperationException(
                    "Нельзя изменить тип или шаблон существующего предмета.");
            }

            if (item.IsProtected && itemOverride.Enabled == false)
            {
                throw new InvalidOperationException(
                    "Системный предмет нельзя отключить.");
            }

            if (item.IsCustom &&
                string.IsNullOrWhiteSpace(itemOverride.Name))
            {
                throw new InvalidDataException(
                    "Введите название собственного предмета.");
            }

            Dictionary<object, object?> effectiveData =
                ItemPropertyFields.Apply(
                    item.Source,
                    item.Class,
                    item.IsCustom,
                    itemOverride.Properties,
                    assets);

            if (item.IsCustom &&
                itemOverride.Enabled == true)
            {
                string iconPath =
                    effectiveData.TryGetValue(
                        "IconName",
                        out object? iconValue)
                        ? iconValue as string ?? ""
                        : "";

                if (string.IsNullOrWhiteSpace(iconPath) ||
                    !File.Exists(
                        AssetPathResolver.Resolve(
                            assets.Root,
                            iconPath.Replace('\\', '/'))))
                {
                    throw new InvalidDataException(
                        "Перед включением предмета укажите существующую DDS-иконку.");
                }
            }

            SaveOverride(
                SourceDirectory,
                typeId,
                itemOverride);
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
