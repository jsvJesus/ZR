namespace ZoneReborn.World.Items;

public sealed record CatalogV2Category(
    int Id,
    int? ParentId,
    string Key,
    string NameEn,
    string NameRu,
    string DescriptionEn,
    string DescriptionRu,
    string? Icon,
    int SortOrder,
    IReadOnlyList<ItemClass> AllowedClasses,
    bool VisibleInInventory,
    bool VisibleInEditor,
    bool VisibleInShop);

public sealed record CatalogV2Grid(
    int Width,
    int Height,
    bool CanRotate);

public sealed record CatalogV2GridEdit(
    CatalogV2Grid? Grid);

public sealed record CatalogV2ItemInfo(
    int TypeId,
    string Key,
    ItemClass Class,
    int CategoryId,
    string RelativePath,
    CatalogV2Grid? Grid)
{
    public CatalogV2IconSettings? IconSettings { get; init; }
}
