using System.Security.Cryptography;
using System.Text.Json;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Data;

namespace ZoneReborn.World.Items;

public sealed partial class ItemDatabase
{
    private static readonly object SyncRoot = new();
    private static readonly Dictionary<string, ItemDatabase> Cache = new(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
    private readonly Dictionary<int, ItemDefinition> _byId;
    private readonly AssetPaths _assets;
    private readonly ItemLocalization _localization;
    private readonly IReadOnlyDictionary<long, float> _bonuses;
    private readonly string _fingerprint;
    public string SourceDirectory { get; }
    public IReadOnlyList<ItemDefinition> Items { get; }
    public IReadOnlyList<ItemDefinition> AllItems { get; }
    public IReadOnlyList<string> Warnings { get; }
    public ItemCategoryCatalog Categories { get; }
    public int Count => Items.Count;

    private ItemDatabase(
        AssetPaths assets,
        ItemCatalogStorage storage,
        CancellationToken cancellationToken,
        AssetPaths? localizationAssets = null,
        string? language = null)
    {
        _assets = assets;
        SourceDirectory = storage.Directory;

        IsV2Catalog = storage.IsV2;
        CatalogV2Categories = storage.V2Categories;
        CatalogV2Items = storage.V2Items;

        var warnings = new List<string>();

        _localization = ItemLocalization.Read(
            localizationAssets ?? assets,
            warnings,
            cancellationToken,
            language ?? "ru");

        Categories = language is null
            ? storage.Categories
            : new ItemCategoryCatalog(
                storage.Categories.Categories.Select(category =>
                    category with
                    {
                        Name = _localization.GetCategoryName(
                            category.LocalizationKey,
                            category.Name)
                    }));

        _bonuses = CarryWeightEffects.Read(storage.Effects);
        _byId = new();
        foreach (var pair in storage.Records)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var item = Define(storage, pair.Key);
            warnings.AddRange(item.ReferenceIssues.Select(issue => $"TypeID {item.TypeId}: {issue}"));
            _byId.Add(item.TypeId, item);
        }
        AllItems = Array.AsReadOnly(_byId.Values.OrderBy(item => item.Class).ThenBy(item => item.Name).ThenBy(item => item.TypeId).ToArray());
        Items = Array.AsReadOnly(AllItems.Where(item => item.IsSpawnable).ToArray());
        string legacyPath = Path.Combine(SourceDirectory, "overrides.json");
        if (File.Exists(legacyPath) && ReadLegacyOverrides(SourceDirectory).Count != 0)
            warnings.Add($"Legacy overrides require explicit migration: {legacyPath}");
        Warnings = Array.AsReadOnly(warnings.ToArray());
        _fingerprint = storage.Fingerprint();
    }

    private ItemDefinition Define(ItemCatalogStorage storage, int id)
    {
            var entry = storage.Records[id];
            var metadata = ItemCatalogStorage.Metadata(entry.Data);
            if (metadata.CustomClass is ItemClass customClass && customClass != entry.Class)
                throw new InvalidDataException($"{SourceDirectory}, TypeID {id}: _editor class conflicts with catalog class.");
            storage.V2Items.TryGetValue(id, out var catalogInfo);
            var catalogCategory = storage.V2Categories.FirstOrDefault(category => category.Id == catalogInfo?.CategoryId);
            string legacyCategoryName = Categories.GetCategoryName((int)(long)entry.Data["Category"]!);
            var item = new ItemDefinition(id, entry.Class, entry.Data, metadata, _localization, _bonuses)
            {
                CategoryName = legacyCategoryName,
                CatalogCategoryId = catalogInfo?.CategoryId ?? (int)(long)entry.Data["Category"]!,
                CatalogCategoryName = catalogCategory == null ? legacyCategoryName
                    : _localization.Language == "ru" ? catalogCategory.NameRu : catalogCategory.NameEn,
                Grid = catalogInfo?.Grid
            };
            item.ReferenceIssues = Array.AsReadOnly(ReferenceIssues(storage, item).ToArray());
            var integration = storage.PublishedIntegration?.GetValueOrDefault(id) ?? ItemIntegrationAudit.Inspect(item, _assets);
            item.Integration = integration with { Issues = Array.AsReadOnly(integration.Issues.ToArray()), Slots = Array.AsReadOnly(integration.Slots.ToArray()) };
            return item;
    }

    public static ItemDatabase Read(AssetPaths assets, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assets);
        lock (SyncRoot)
        {
            cancellationToken.ThrowIfCancellationRequested();
            // Validate even a cached snapshot against disk, so external edits/corruption
            // are observed at the next session boundary. Existing holders keep theirs.
            if (!Cache.TryGetValue(assets.Root, out var database) || database._fingerprint != ItemCatalogStorage.ReadFingerprint(Path.Combine(assets.Root, "items")))
                Cache[assets.Root] = database = Load(assets, cancellationToken);
            return database;
        }
    }

    private static ItemDatabase Load(AssetPaths assets, CancellationToken cancellationToken = default) =>
        new(assets, ItemCatalogStorage.Read(Path.Combine(assets.Root, "items"), cancellationToken), cancellationToken);

    public static ItemDatabase ReadForClient(
        AssetPaths assets,
        string language,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assets);

        lock (SyncRoot)
        {
            cancellationToken.ThrowIfCancellationRequested();

            ItemCatalogStorage storage =
                ItemCatalogStorage.Read(
                    Path.Combine(assets.Root, "items"),
                    cancellationToken);

            return new ItemDatabase(
                assets,
                storage,
                cancellationToken,
                language: language == "ru" ? "ru" : "en");
        }
    }

    public static ItemDatabase ReadForServer(
        AssetPaths assets,
        AssetPaths localizationAssets,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assets);
        ArgumentNullException.ThrowIfNull(localizationAssets);

        lock (SyncRoot)
        {
            cancellationToken.ThrowIfCancellationRequested();

            ItemCatalogStorage storage = ItemCatalogStorage.Read(
                Path.Combine(assets.Root, "items"),
                cancellationToken);

            return new ItemDatabase(
                assets,
                storage,
                cancellationToken,
                localizationAssets);
        }
    }

    public static ItemDatabase ReadForEditor(AssetPaths assets, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assets);
        lock (SyncRoot)
        {
            var storage = ItemCatalogStorage.Read(Path.Combine(assets.Root, "items"), cancellationToken);
            storage.RequireWritableV2();
            return new(assets, storage, cancellationToken);
        }
    }

    public static ItemDatabase ReloadForSession(AssetPaths assets, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assets);
        lock (SyncRoot) return Cache[assets.Root] = Load(assets, cancellationToken);
    }

    public static void Invalidate(AssetPaths assets)
    {
        ArgumentNullException.ThrowIfNull(assets);
        lock (SyncRoot)
        {
            Cache.Remove(assets.Root);
            ItemResourceAudit.Invalidate(assets);
        }
    }

    public ItemDefinition Get(int typeId) => _byId.TryGetValue(typeId, out var item) ? item : throw new KeyNotFoundException($"Unknown item TypeID: {typeId}");
    public bool TryGet(int typeId, out ItemDefinition? item) => _byId.TryGetValue(typeId, out item);
    public IReadOnlyList<ItemDefinition> FindClass(ItemClass itemClass) => Array.AsReadOnly(Items.Where(item => item.Class == itemClass).ToArray());
    public ItemDefinition[] FindCategory(int categoryId) => Items.Where(item => item.CategoryId == categoryId).ToArray();
    public string GetCategoryName(int categoryId) => Categories.GetCategoryName(categoryId);
    public ItemDefinition[] Search(string text) => string.IsNullOrWhiteSpace(text) ? Items.ToArray() : Items.Where(item =>
        item.Name.Contains(text.Trim(), StringComparison.OrdinalIgnoreCase) || item.ScriptName.Contains(text.Trim(), StringComparison.OrdinalIgnoreCase) || item.TypeId.ToString() == text.Trim()).ToArray();
    internal IEnumerable<Dictionary<object, object?>> GetSourceEntries(ItemClass itemClass) => _byId.Values.Where(item => item.Class == itemClass).Select(item => item.Source);

    private static IEnumerable<string> ReferenceIssues(ItemCatalogStorage storage, ItemDefinition item)
    {
        if (item.TemplateTypeId is int template && (!storage.Records.TryGetValue(template, out var entry) || entry.Class != item.Class))
            yield return $"Missing or incompatible template TypeID {template}.";
        foreach (string root in new[] { "SubEffects", "EquipEffect", "PickupEffect", "RandomEffect", "EffectCleanByChance", "EffectDirty", "CookingPotIngredientResultEffect", "DamageEffects", "ExplodeEffects", "ExplodeEffectsShelter" })
            foreach (var reference in EffectReferences(item.Source.GetValueOrDefault(root), root))
                if (reference.Id != 0 && !storage.EffectIds.Contains(reference.Id)) yield return $"{reference.Path}: missing EffectID {reference.Id}.";
        if (item.ReadInt("BuiltinMagazine") is int magazineId && magazineId > 0)
        {
            if (!storage.Records.TryGetValue(magazineId, out var magazine) || magazine.Class != ItemClass.Part ||
                !Equals(magazine.Data.GetValueOrDefault("GameplayCategory") ?? magazine.Data.GetValueOrDefault("Category"), 9L) || magazine.Data.GetValueOrDefault("PartType") is not (2L or 12L))
                yield return $"BuiltinMagazine: missing/incompatible magazine TypeID {magazineId}.";
        }
        if (item.Source.GetValueOrDefault("MagazineClassList") is List<object?> magazineClasses)
            foreach (string magazineClass in magazineClasses.OfType<string>().Where(name => name.Length != 0))
                if (!storage.Records.Values.Any(entry => entry.Class == ItemClass.Part && Equals(entry.Data.GetValueOrDefault("MagazineClass"), magazineClass)))
                    yield return $"MagazineClassList: no magazine definition for class '{magazineClass}'.";
        if (item.Class == ItemClass.Part && item.ReadInt("PartType") is (2 or 12) && item.ReadInt("AmmoClass") is int ammoClass &&
            !storage.Records.Values.Any(entry => entry.Class == ItemClass.Ammo && Equals(entry.Data.GetValueOrDefault("AmmoClass"), (long)ammoClass)))
            yield return $"AmmoClass: no ammunition definitions for class {ammoClass}.";
        string profileName = item.ReadText("AttachShopBB");
        if (profileName.Length != 0)
        {
            if (!storage.AttachmentProfiles.TryGetValue(profileName, out var components)) yield return $"AttachShopBB: unknown profile '{profileName}'.";
            else foreach (int id in components.Distinct())
                if (!storage.Records.TryGetValue(id, out var component) || component.Class != ItemClass.Part)
                    yield return $"AttachShopBB/{profileName}: missing/incompatible component TypeID {id}.";
        }
        if (item.Source.GetValueOrDefault("IncompatibleItemsOnFireGrenade") is List<object?> incompatible)
            foreach (long id in incompatible.OfType<long>())
                if (id is < 0 or > int.MaxValue || !storage.Records.ContainsKey((int)id)) yield return $"IncompatibleItemsOnFireGrenade: missing TypeID {id}.";
    }

    private static IEnumerable<(long Id, string Path)> EffectReferences(object? value, string path)
    {
        if (value is Dictionary<object, object?> map)
        {
            foreach (var pair in map)
            {
                if (pair.Key is string key && (key is "Effect" or "id") && pair.Value is long id) yield return (id, path + "/" + key);
                else foreach (var reference in EffectReferences(pair.Value, path + "/" + pair.Key)) yield return reference;
            }
        }
        else if (value is List<object?> list)
            for (int index = 0; index < list.Count; index++)
                foreach (var reference in EffectReferences(list[index], path + "/" + index)) yield return reference;
    }

    private void VerifyAssets(AssetPaths assets)
    {
        ArgumentNullException.ThrowIfNull(assets);
        if (!assets.Root.Equals(_assets.Root, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
            throw new InvalidOperationException("The asset root does not match this catalog.");
    }

    public int CreateCustom(ItemClass itemClass, ItemDefinition? template, bool copy)
    {
        if (!Enum.IsDefined(itemClass)) throw new ArgumentOutOfRangeException(nameof(itemClass));
        if (copy && template == null) throw new InvalidOperationException("Select an item to copy.");
        if (IsV2Catalog) throw new InvalidOperationException("Use CreateV2Item with an explicit catalog category.");
        if (template != null && (template.Class != itemClass || template.IsProtected)) throw new InvalidOperationException("Incompatible template.");
        lock (SyncRoot)
        {
            var storage = ItemCatalogStorage.Read(SourceDirectory);
            int id = checked(storage.Records.Keys.Where(value => value >= 1_000_000).DefaultIfEmpty(999_999).Max() + 1);
            var source = template == null ? CreateBlankSource(itemClass) : ItemPropertyFields.Copy(storage.Records[template.TypeId].Data);
            source["TypeID"] = (long)id; source["_script_name_"] = $"CUSTOM_{id}"; source["isOldItem"] = false;
            ItemCatalogStorage.SetMetadata(source, new ItemOverride
            {
                CustomClass = itemClass, TemplateTypeId = template?.IsCustom == true ? template.TemplateTypeId : template?.TypeId,
                Enabled = false, Name = copy ? $"{template!.Name} (copy)" : $"New item {id}", Description = copy ? template!.Description : null,
                DropOnDeath = template?.DropOnDeath ?? true,
                MaxStack = template?.MaxStack ?? (itemClass is ItemClass.Ammo or ItemClass.Explosion or ItemClass.Loot ? 1000 : 1)
            });
            storage.Put(itemClass, source);
            Save(storage);
            return id;
        }
    }

    public void SaveChanges(AssetPaths assets, int typeId, ItemOverride itemOverride)
    {
        if (IsV2Catalog)
        {
            _ = SaveV2Item(assets, typeId, itemOverride);
            return;
        }
        ArgumentNullException.ThrowIfNull(itemOverride);
        VerifyAssets(assets);
        lock (SyncRoot)
        {
            var storage = ItemCatalogStorage.Read(SourceDirectory);
            ApplyChanges(storage, assets, typeId, itemOverride);
            Save(storage);
        }
    }

    private void ApplyChanges(ItemCatalogStorage storage, AssetPaths assets, int typeId, ItemOverride metadata)
    {
        var current = Define(storage, typeId);
        if (metadata.CustomClass != (current.IsCustom ? current.Class : (ItemClass?)null) || metadata.TemplateTypeId != current.TemplateTypeId)
            throw new InvalidOperationException("Cannot change an existing item's class or template.");
        if (current.IsProtected && metadata.Enabled == false) throw new InvalidOperationException("Cannot disable a system item.");
        if (metadata.MaxStack is < 1) throw new InvalidDataException("MaxStack must be positive.");
        if (current.IsCustom && string.IsNullOrWhiteSpace(metadata.Name)) throw new InvalidDataException("Enter an item name.");
        var data = ItemPropertyFields.Copy(ItemPropertyFields.Apply(current.Source, current.Class, current.IsCustom, metadata.Properties, assets, metadata.Enabled == false));
        ValidateCategory(storage, data, current.Class, typeId);
        ItemCatalogStorage.SetMetadata(data, metadata);
        storage.Put(current.Class, data);
        var candidate = Define(storage, typeId);
        if (candidate.IsEnabled && (candidate.IsCustom || !current.IsEnabled)) RequireReady(candidate);
        if (candidate.IsEnabled && candidate.Integration!.Issues.Except(current.Integration!.Issues).Any()) RequireReady(candidate);
        if (candidate.ReferenceIssues.Except(current.ReferenceIssues).Any()) throw new InvalidDataException(string.Join("\n", candidate.ReferenceIssues));
    }

    private static void ValidateCategory(ItemCatalogStorage storage, Dictionary<object, object?> data, ItemClass itemClass, int id)
    {
        if (data.GetValueOrDefault("Category") is not long category || category < 0 || category > int.MaxValue || !storage.Categories.Accepts((int)category, itemClass))
            throw new InvalidDataException($"TypeID {id}: unknown or incompatible category.");
        if (data.TryGetValue("GameplayCategory", out object? rawGameplay) &&
            (rawGameplay is not long gameplay || gameplay < 0 || gameplay > int.MaxValue || !storage.Categories.Accepts((int)gameplay, itemClass)))
            throw new InvalidDataException($"TypeID {id}: unknown or incompatible gameplay category.");
    }

    private static void RequireReady(ItemDefinition item)
    {
        if (item.ReferenceIssues.Count != 0 || item.Integration?.IsReady == false)
            throw new InvalidDataException($"TypeID {item.TypeId} is incomplete: " + string.Join("; ", item.ReferenceIssues.Concat(item.Integration?.Issues ?? Array.Empty<string>())));
    }

    private void Save(ItemCatalogStorage storage)
    {
        foreach (var record in storage.Records) ValidateCategory(storage, record.Value.Data, record.Value.Class, record.Key);
        storage.Save();
        Cache.Remove(_assets.Root);
    }

    public void SaveCategory(ItemCategoryDefinition category)
    {
        ArgumentNullException.ThrowIfNull(category);
        lock (SyncRoot)
        {
            var storage = ItemCatalogStorage.Read(SourceDirectory);
            storage.Categories = new ItemCategoryCatalog(storage.Categories.Categories.Where(value => value.Id != category.Id).Append(category));
            foreach (var record in storage.Records) ValidateCategory(storage, record.Value.Data, record.Value.Class, record.Key);
            Save(storage);
        }
    }

    public void ApplyResourceMappings(AssetPaths assets, IReadOnlyDictionary<int, Dictionary<string, string>> mappings)
    {
        VerifyAssets(assets);
        lock (SyncRoot)
        {
            var storage = ItemCatalogStorage.Read(SourceDirectory);
            foreach (var mapping in mappings)
            {
                var item = Define(storage, mapping.Key);
                var paths = item.GetEditableFields().Where(field => field.Path is "IconName" or "IconShopItem" or "ModelPath" or "OnFlorModel" || field.Path.StartsWith("ModelNames/", StringComparison.Ordinal)).Select(field => field.Path).ToHashSet();
                if (mapping.Value.Keys.Any(path => !paths.Contains(path))) throw new InvalidDataException($"TypeID {mapping.Key}: resource mapping contains a non-resource property.");
                ApplyChanges(storage, assets, mapping.Key, item.EditorMetadata with { Properties = mapping.Value });
            }
            Save(storage);
        }
    }

    public void ImportDefinitions(AssetPaths assets, ItemClass itemClass, string sourcePath)
    {
        VerifyAssets(assets);
        if (!Enum.IsDefined(itemClass)) throw new ArgumentOutOfRangeException(nameof(itemClass));
        if (TypedJson.Read(sourcePath) is not List<object?> imported) throw new InvalidDataException($"{sourcePath}: expected an array of definitions.");
        lock (SyncRoot)
        {
            var storage = ItemCatalogStorage.Read(SourceDirectory);
            var ids = new HashSet<int>();
            var previous = new Dictionary<int, ItemDefinition>();
            foreach (object? value in imported)
            {
                if (value is not Dictionary<object, object?> data || data.GetValueOrDefault("TypeID") is not long id || id < 0 || id > int.MaxValue || !ids.Add((int)id))
                    throw new InvalidDataException($"{sourcePath}: invalid or duplicate TypeID.");
                if (storage.Records.TryGetValue((int)id, out var existing))
                {
                    previous[(int)id] = Define(storage, (int)id);
                    if (!data.ContainsKey("GameplayCategory") && data.GetValueOrDefault("Category") is long importedCategory &&
                        !Equals(existing.Data.GetValueOrDefault("Category"), importedCategory))
                        data["GameplayCategory"] = (long)previous[(int)id].GameplayCategoryId;
                    data = Merge(existing.Data, data);
                }
                var metadata = ItemCatalogStorage.Metadata(data);
                if (!previous.TryGetValue((int)id, out var original))
                {
                    if (id < 1_000_000) throw new InvalidDataException($"New TypeID {id} must be >= 1000000.");
                    metadata = metadata with { CustomClass = itemClass, Enabled = metadata.Enabled ?? false };
                    ItemCatalogStorage.SetMetadata(data, metadata);
                }
                else
                {
                    if (metadata.CustomClass != (original.IsCustom ? original.Class : (ItemClass?)null) || metadata.TemplateTypeId != original.TemplateTypeId)
                        throw new InvalidDataException($"Cannot change class/template metadata for {id}.");
                    if (original.IsProtected && metadata.Enabled == false) throw new InvalidDataException($"Cannot disable system item {id}.");
                }
                ValidateCategory(storage, data, itemClass, (int)id);
                storage.Put(itemClass, data);
            }
            foreach (int id in ids)
            {
                var item = Define(storage, id);
                if (item.IsEnabled && (item.IsCustom || !previous.TryGetValue(id, out var old) || !old.IsEnabled || item.Integration!.Issues.Except(old.Integration!.Issues).Any())) RequireReady(item);
                if (previous.TryGetValue(id, out var original) && item.ReferenceIssues.Except(original.ReferenceIssues).Any()) throw new InvalidDataException($"TypeID {id}: newly unresolved references.");
            }
            Save(storage);
        }
    }

    private static Dictionary<object, object?> Merge(Dictionary<object, object?> previous, Dictionary<object, object?> imported)
    {
        var result = ItemPropertyFields.Copy(previous);
        foreach (var pair in imported)
            result[pair.Key] = pair.Value is Dictionary<object, object?> child && result.GetValueOrDefault(pair.Key) is Dictionary<object, object?> old
                ? Merge(old, child) : pair.Value;
        return result;
    }

    public static void SaveOverride(string directory, int typeId, ItemOverride itemOverride)
    {
        var assets = new AssetPaths(Path.GetDirectoryName(Path.GetFullPath(directory))!);
        ReadForEditor(assets).SaveChanges(assets, typeId, itemOverride);
    }

    // Compatibility API reads record metadata; legacy files are explicit migration input.
    public static Dictionary<int, ItemOverride> ReadOverrides(string directory) => ItemCatalogStorage.Read(directory).Records.ToDictionary(pair => pair.Key, pair => ItemCatalogStorage.Metadata(pair.Value.Data));

    private static Dictionary<int, ItemOverride> ReadLegacyOverrides(string directory)
    {
        string path = Path.Combine(directory, "overrides.json");
        return File.Exists(path) ? JsonSerializer.Deserialize<Dictionary<int, ItemOverride>>(File.ReadAllBytes(path), ItemCatalogStorage.JsonOptions)
            ?? throw new InvalidDataException($"{path}: invalid overrides.") : new();
    }

    public static void MigrateLegacyOverrides(AssetPaths assets)
    {
        lock (SyncRoot)
        {
            string directory = Path.Combine(assets.Root, "items");
            var overrides = ReadLegacyOverrides(directory);
            if (overrides.Count == 0) return;
            string legacyPath = Path.Combine(directory, "overrides.json");
            byte[] original = File.ReadAllBytes(legacyPath);
            string backup = legacyPath + "." + Convert.ToHexString(SHA256.HashData(original)).ToLowerInvariant() + ".bak";
            if (!File.Exists(backup)) File.WriteAllBytes(backup, original);
            else if (!File.ReadAllBytes(backup).AsSpan().SequenceEqual(original)) throw new InvalidDataException($"Backup differs: {backup}");
            var storage = ItemCatalogStorage.Read(directory);
            var database = new ItemDatabase(assets, storage, default);
            foreach (var pair in overrides.OrderBy(pair => pair.Key))
            {
                if (!storage.Records.ContainsKey(pair.Key))
                {
                    if (pair.Key < 1_000_000 || pair.Value.CustomClass is not ItemClass itemClass || !Enum.IsDefined(itemClass))
                        throw new InvalidDataException($"Legacy override {pair.Key}: unknown item/class.");
                    Dictionary<object, object?> source;
                    if (pair.Value.TemplateTypeId is int template)
                    {
                        if (!storage.Records.TryGetValue(template, out var templateEntry) || templateEntry.Class != itemClass)
                            throw new InvalidDataException($"Legacy override {pair.Key}: missing/incompatible template {template}.");
                        source = ItemPropertyFields.Copy(templateEntry.Data);
                    }
                    else source = CreateBlankSource(itemClass);
                    source["TypeID"] = (long)pair.Key; source["_script_name_"] = $"CUSTOM_{pair.Key}";
                    ItemCatalogStorage.SetMetadata(source, pair.Value with { Enabled = false, Properties = null });
                    storage.Put(itemClass, source);
                }
                database.ApplyChanges(storage, assets, pair.Key, pair.Value);
            }
            database.Save(storage);
            TypedJson.WriteAtomic(legacyPath, JsonSerializer.SerializeToUtf8Bytes(new Dictionary<int, ItemOverride>()));
        }
    }
}
