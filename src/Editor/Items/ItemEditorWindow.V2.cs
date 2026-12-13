using Avalonia.Controls;
using Avalonia.Layout;
using ZoneReborn.World.Items;

namespace Editor.Items;

public sealed partial class ItemEditorWindow
{
    private readonly string? _v2Directory;

    private bool IsV2Mode => _v2Directory != null;

    private readonly TreeView _v2CategoryTree = new()
    {
        MaxHeight = 240,
        HorizontalAlignment = HorizontalAlignment.Stretch,
        IsVisible = false
    };

    private readonly Dictionary<int, CatalogV2Category>
        _v2CategoriesById = new();

    private readonly Dictionary<int, TreeViewItem>
        _v2CategoryNodes = new();

    private bool _refreshingV2Tree;

    private Control BuildV2CategoryTree()
    {
        _v2CategoryTree.IsVisible = IsV2Mode;

        _v2CategoryTree.SelectionChanged += (_, _) =>
        {
            if (!_refreshingV2Tree && IsV2Mode)
            {
                Filter();
            }
        };

        return _v2CategoryTree;
    }

    private void RefreshV2CategoryTree()
    {
        if (!IsV2Mode || _database == null)
        {
            return;
        }

        int? selectedId = GetSelectedV2CategoryId();

        _refreshingV2Tree = true;

        try
        {
            _v2CategoryTree.Items.Clear();
            _v2CategoriesById.Clear();
            _v2CategoryNodes.Clear();

            var root = new TreeViewItem
            {
                Header = "Все предметы",
                IsExpanded = true
            };

            _v2CategoryTree.Items.Add(root);

            CatalogV2Category[] categories =
                _database.CatalogV2Categories
                    .OrderBy(category => category.SortOrder)
                    .ThenBy(
                        category => category.NameRu,
                        StringComparer.CurrentCultureIgnoreCase)
                    .ToArray();

            foreach (CatalogV2Category category in categories)
            {
                _v2CategoriesById.Add(
                    category.Id,
                    category);

                var node = new TreeViewItem
                {
                    Header = category.VisibleInEditor
                        ? category.NameRu
                        : $"{category.NameRu} [Hidden]",

                    Tag = category.Id,

                    IsExpanded = false
                };

                ToolTip.SetTip(
                    node,
                    $"ID: {category.Id}\n" +
                    $"Key: {category.Key}\n" +
                    $"EN: {category.NameEn}\n" +
                    $"RU: {category.NameRu}\n" +
                    $"Порядок: {category.SortOrder}\n" +
                    $"Классы: {string.Join(", ", category.AllowedClasses)}\n" +
                    $"Icon: {category.Icon ?? "Не назначена"}\n" +
                    $"Inventory: {category.VisibleInInventory}\n" +
                    $"Editor: {category.VisibleInEditor}\n" +
                    $"Shop: {category.VisibleInShop}\n\n" +
                    category.DescriptionRu);

                _v2CategoryNodes.Add(
                    category.Id,
                    node);
            }

            foreach (CatalogV2Category category in categories)
            {
                TreeViewItem node =
                    _v2CategoryNodes[category.Id];

                if (category.ParentId is int parentId)
                {
                    _v2CategoryNodes[parentId]
                        .Items.Add(node);
                }
                else
                {
                    root.Items.Add(node);
                }
            }

            TreeViewItem selected = root;

            if (selectedId is int id &&
                _v2CategoryNodes.TryGetValue(
                    id,
                    out var existing))
            {
                selected = existing;

                ExpandV2Parents(id);
            }

            _v2CategoryTree.SelectedItem = selected;
        }
        finally
        {
            _refreshingV2Tree = false;
        }
    }

    private void ExpandV2Parents(int categoryId)
    {
        while (_v2CategoriesById.TryGetValue(
                   categoryId,
                   out var category) &&
               category.ParentId is int parentId)
        {
            _v2CategoryNodes[parentId].IsExpanded = true;

            categoryId = parentId;
        }
    }

    private int? GetSelectedV2CategoryId()
    {
        return _v2CategoryTree.SelectedItem
                   is TreeViewItem { Tag: int id }
            ? id
            : null;
    }

    private bool MatchesV2Category(ItemDefinition item)
    {
        if (_database == null)
        {
            return false;
        }

        int? selectedId = GetSelectedV2CategoryId();

        if (selectedId == null)
        {
            return true;
        }

        int itemCategoryId =
            _database.GetCatalogCategoryId(item.TypeId);

        if (itemCategoryId == selectedId)
        {
            return true;
        }

        while (_v2CategoriesById.TryGetValue(
                   itemCategoryId,
                   out var category) &&
               category.ParentId is int parentId)
        {
            if (parentId == selectedId)
            {
                return true;
            }

            itemCategoryId = parentId;
        }

        return false;
    }

    private bool MatchesV2Search(
        ItemDefinition item,
        string query)
    {
        if (!IsV2Mode ||
            _database == null ||
            !_database.CatalogV2Items.TryGetValue(
                item.TypeId,
                out var info))
        {
            return false;
        }

        return info.Key.Contains(
                   query,
                   StringComparison.OrdinalIgnoreCase) ||
               info.RelativePath.Contains(
                   query,
                   StringComparison.OrdinalIgnoreCase) ||
               _database.GetCatalogCategoryName(
                       item.TypeId,
                       "ru")
                   .Contains(
                       query,
                       StringComparison.OrdinalIgnoreCase) ||
               _database.GetCatalogCategoryName(
                       item.TypeId,
                       "en")
                   .Contains(
                       query,
                       StringComparison.OrdinalIgnoreCase);
    }

    private string BuildV2ItemIdentity(ItemDefinition item)
    {
        if (!IsV2Mode ||
            _database == null ||
            !_database.CatalogV2Items.TryGetValue(
                item.TypeId,
                out var info))
        {
            return "";
        }

        string categoryName =
            _database.GetCatalogCategoryName(
                item.TypeId,
                "ru");

        string grid = info.Grid is { } size
            ? $"{size.Width} × {size.Height}"
            : "Не назначен";

        return
            $"\n\nCatalog: V2\n" +
            $"Категория V2: {categoryName}\n" +
            $"Category ID: {info.CategoryId}\n" +
            $"Legacy Category: {item.CategoryId}\n" +
            $"Gameplay Category: {item.GameplayCategoryId}\n" +
            $"Key: {info.Key}\n" +
            $"File: {info.RelativePath}\n" +
            $"Grid: {grid}";
    }
}
