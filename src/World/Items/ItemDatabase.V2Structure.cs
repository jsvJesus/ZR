using System.Globalization;
using System.Text.RegularExpressions;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Items.Inventory;

namespace ZoneReborn.World.Items;

public sealed partial class ItemDatabase
{
    private static readonly Regex V2KeyPattern = new(
        "^[a-z0-9_]{1,60}$",
        RegexOptions.CultureInvariant);

    public int CreateV2Item(
        AssetPaths assets,
        int categoryId,
        ItemClass itemClass,
        int legacyCategoryId,
        string name,
        string key,
        int? templateTypeId = null)
    {
        VerifyAssets(assets);

        name = name.Trim();
        key = key.Trim();

        if (string.IsNullOrWhiteSpace(name) ||
            !V2KeyPattern.IsMatch(key) ||
            !Enum.IsDefined(itemClass))
        {
            throw new InvalidDataException(
                "Invalid item name, key or class.");
        }

        lock (SyncRoot)
        {
            ItemCatalogStorage storage =
                OpenV2StructureStorage();

            CatalogV2Category category =
                RequireV2Category(
                    storage,
                    categoryId,
                    itemClass);

            ItemDefinition? template = null;

            CatalogV2Grid? grid = null;

            if (templateTypeId is int templateId)
            {
                template = Define(
                    storage,
                    templateId);

                if (template.IsProtected ||
                    template.Class != itemClass ||
                    template.CategoryId != legacyCategoryId)
                {
                    throw new InvalidOperationException(
                        "Incompatible item template.");
                }

                grid = storage.V2Items[templateId].Grid;
            }

            int id = checked(
                storage.Records.Keys
                    .Where(value => value >= 1_000_000)
                    .DefaultIfEmpty(999_999)
                    .Max() + 1);

            Dictionary<object, object?> source =
                template == null
                    ? CreateBlankSource(itemClass)
                    : ItemPropertyFields.Copy(
                        storage.Records[template.TypeId].Data);

            source["TypeID"] = (long)id;
            source["_script_name_"] = $"CUSTOM_{id}";
            source["isOldItem"] = false;

            if (template == null)
            {
                source["Category"] = (long)legacyCategoryId;
            }

            ItemCatalogStorage.SetMetadata(
                source,
                new ItemOverride
                {
                    CustomClass = itemClass,

                    TemplateTypeId =
                        template?.IsCustom == true
                            ? template.TemplateTypeId
                            : template?.TypeId,

                    Enabled = false,

                    Name = name,

                    Description = template?.Description,
                    BackpackCapacity = template?.BackpackCapacity,
                    DropOnDeath = template?.DropOnDeath ?? true,

                    MaxStack = template?.MaxStack ??
                        (itemClass is ItemClass.Ammo
                            or ItemClass.Explosion
                            or ItemClass.Loot
                            ? 1000
                            : 1)
                });

            ValidateCategory(
                storage,
                source,
                itemClass,
                id);

            storage.Put(
                itemClass,
                source);

            ItemDefinition candidate = Define(
                storage,
                id);

            if (!candidate.IsCustom ||
                candidate.IsEnabled ||
                candidate.IsProtected ||
                candidate.IsSpawnable)
            {
                throw new InvalidDataException(
                    "Invalid initial custom item state.");
            }

            string itemKey =
                $"{key}_{id.ToString(CultureInfo.InvariantCulture)}";

            var info = new CatalogV2ItemInfo(
                id,
                itemKey,
                itemClass,
                categoryId,
                BuildV2ItemPath(
                    category,
                    itemKey),
                grid)
            {
                IconSettings = templateTypeId is int copiedTypeId ? storage.V2Items[copiedTypeId].IconSettings : null
            };

            storage.SaveV2Structure(info);

            return id;
        }
    }

    public void MoveV2Item(
        AssetPaths assets,
        int typeId,
        int categoryId)
    {
        VerifyAssets(assets);

        lock (SyncRoot)
        {
            ItemCatalogStorage storage =
                OpenV2StructureStorage();

            if (!storage.V2Items.TryGetValue(
                    typeId,
                    out var info))
            {
                throw new KeyNotFoundException(
                    $"Unknown V2 TypeID: {typeId}");
            }

            ItemDefinition item = Define(
                storage,
                typeId);

            if (item.IsProtected)
            {
                throw new InvalidOperationException(
                    "Cannot move a protected system item.");
            }

            CatalogV2Category category =
                RequireV2Category(
                    storage,
                    categoryId,
                    item.Class);

            if (info.CategoryId == categoryId)
            {
                return;
            }

            CatalogV2ItemInfo target = info with
            {
                CategoryId = categoryId,

                RelativePath = BuildV2ItemPath(
                    category,
                    info.Key)
            };

            storage.SaveV2Structure(target);
        }
    }

    private ItemCatalogStorage OpenV2StructureStorage()
    {
        if (!IsV2Catalog)
        {
            throw new InvalidOperationException(
                "Expected a V2 catalog snapshot.");
        }

        ItemCatalogStorage storage =
            ItemCatalogStorage.ReadV2(SourceDirectory);
        storage.RequireWritableV2();

        if (storage.Fingerprint() != _fingerprint)
        {
            throw new InvalidOperationException(
                "The V2 catalog changed on disk. Reload it before saving.");
        }

        return storage;
    }

    private static CatalogV2Category RequireV2Category(
        ItemCatalogStorage storage,
        int categoryId,
        ItemClass itemClass)
    {
        CatalogV2Category category =
            storage.V2Categories.FirstOrDefault(
                value => value.Id == categoryId)
            ?? throw new InvalidDataException(
                $"Unknown V2 category: {categoryId}");

        if (!category.AllowedClasses.Contains(itemClass))
        {
            throw new InvalidDataException(
                "The selected category does not accept this item class.");
        }

        return category;
    }

    private static string BuildV2ItemPath(
        CatalogV2Category category,
        string key)
    {
        return
            $"definitions/{category.Key.Replace('.', '/')}/" +
            $"{key}.json";
    }
}
