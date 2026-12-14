using Avalonia.Controls;
using Avalonia.Layout;
using ZoneReborn.World.Items;

namespace Editor.Items;

public sealed partial class ItemEditorWindow
{
    private async Task CreateV2ItemAsync(bool copy)
    {
        if (_busy || _database == null || !UsesV2Catalog)
        {
            return;
        }

        ItemDatabase database = _database;

        ItemDefinition? template = copy
            ? _items.SelectedItem as ItemDefinition
            : null;

        if (copy &&
            (template == null || template.IsProtected))
        {
            _status.Text =
                "Выберите доступный предмет для копирования.";

            return;
        }

        int? categoryId = copy
            ? database.GetCatalogCategoryId(template!.TypeId)
            : GetSelectedV2CategoryId();

        if (categoryId == null ||
            !_v2CategoriesById.TryGetValue(
                categoryId.Value,
                out var category))
        {
            _status.Text =
                "Выберите категорию в дереве предметов.";

            return;
        }

        var name = new TextBox
        {
            Text = copy
                ? $"{template!.Name} (copy)"
                : "",

            PlaceholderText = "Название предмета"
        };

        string initialKey = "new_item";

        if (template != null)
        {
            CatalogV2ItemInfo info =
                database.CatalogV2Items[template.TypeId];

            int separator = info.Key.LastIndexOf('_');

            if (separator > 0)
            {
                initialKey = info.Key[..separator] + "_copy";
            }

            if (initialKey.Length > 60)
            {
                initialKey = initialKey[..60];
            }
        }

        var key = new TextBox
        {
            Text = initialKey,
            PlaceholderText = "english_item_name",
            MaxLength = 60
        };

        ItemClass[] classes = category.AllowedClasses
            .OrderBy(value => value.ToString())
            .ToArray();

        var classSelector = new ComboBox
        {
            ItemsSource = classes,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsEnabled = !copy
        };

        classSelector.SelectedItem =
            template?.Class ?? classes[0];

        var legacySelector = new ComboBox
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsEnabled = !copy
        };

        void RefreshLegacyCategories()
        {
            if (classSelector.SelectedItem is not ItemClass itemClass)
            {
                return;
            }

            int? selectedId =
                (legacySelector.SelectedItem as CatalogChoice<int>)
                ?.Value;

            CatalogChoice<int>[] choices =
                database.Categories.Categories
                    .Where(value =>
                        value.Classes.Contains(itemClass))
                    .Select(value =>
                        new CatalogChoice<int>(
                            value.Id,
                            $"[{value.Id}] {value.Name}"))
                    .ToArray();

            legacySelector.ItemsSource = choices;

            int? preferred =
                template?.CategoryId ?? selectedId;

            legacySelector.SelectedItem =
                choices.FirstOrDefault(
                    value => value.Value == preferred);
        }

        classSelector.SelectionChanged += (_, _) =>
            RefreshLegacyCategories();

        RefreshLegacyCategories();

        var panel = new StackPanel
        {
            Spacing = 8
        };

        panel.Children.Add(
            Text($"Категория V2: {category.NameRu}"));

        panel.Children.Add(
            Text($"Папка: {category.Key.Replace('.', '/')}"));

        panel.Children.Add(Text("Название"));
        panel.Children.Add(name);

        panel.Children.Add(
            Text("Системное имя файла без TypeID"));

        panel.Children.Add(key);

        panel.Children.Add(Text("Игровой класс"));
        panel.Children.Add(classSelector);

        panel.Children.Add(Text("Исходная игровая категория SO"));
        panel.Children.Add(legacySelector);

        panel.Children.Add(Text(
            "TypeID назначается автоматически. " +
            "Новый предмет будет отключён до завершения настройки."));

        string selectedName = "";
        string selectedKey = "";
        ItemClass selectedClass = default;
        int selectedLegacyCategory = -1;

        bool accepted = await ShowCatalogDialogAsync(
            copy ? "Копирование предмета V2" : "Создание предмета V2",
            panel,
            copy ? "Копировать" : "Создать",
            () =>
            {
                selectedName = name.Text?.Trim() ?? "";
                selectedKey = key.Text?.Trim() ?? "";

                if (selectedName.Length == 0 ||
                    selectedKey.Length == 0 ||
                    selectedKey.Any(character =>
                        character is not (
                            >= 'a' and <= 'z' or
                            >= '0' and <= '9' or '_')))
                {
                    throw new InvalidDataException(
                        "Введите название и корректное " +
                        "английское имя файла.");
                }

                if (classSelector.SelectedItem is not ItemClass itemClass ||
                    legacySelector.SelectedItem
                        is not CatalogChoice<int> legacy)
                {
                    throw new InvalidDataException(
                        "Выберите игровой класс и категорию SO.");
                }

                selectedClass = itemClass;
                selectedLegacyCategory = legacy.Value;
            });

        if (!accepted || _closed)
        {
            return;
        }

        SetBusy(true);

        try
        {
            int id = await Task.Run(() =>
                database.CreateV2Item(
                    _assets,
                    category.Id,
                    selectedClass,
                    selectedLegacyCategory,
                    selectedName,
                    selectedKey,
                    template?.TypeId));

            if (_closed)
            {
                return;
            }

            PrepareV2ItemSelection(category.Id);

            bool loaded = await ReloadAsync(id);

            if (loaded && !_closed)
            {
                _status.Text =
                    $"Предмет {id} создан. " +
                    "Настройте характеристики и включите его.";
            }
        }
        catch (Exception exception)
        {
            _status.Text =
                $"Ошибка создания V2: {exception.Message}";
        }
        finally
        {
            if (!_closed)
            {
                SetBusy(false);
            }
        }
    }

    private async Task MoveV2ItemAsync()
    {
        if (_busy ||
            _database == null ||
            !UsesV2Catalog ||
            _items.SelectedItem is not ItemDefinition item)
        {
            return;
        }

        if (item.IsProtected)
        {
            _status.Text =
                "Перенос системного предмета запрещён.";

            return;
        }

        ItemDatabase database = _database;

        int originalCategoryId =
            database.GetCatalogCategoryId(item.TypeId);

        CatalogChoice<int>[] choices =
            database.CatalogV2Categories
                .Where(category =>
                    category.AllowedClasses.Contains(item.Class) &&
                    category.Id != originalCategoryId)
                .OrderBy(
                    category => category.Key,
                    StringComparer.Ordinal)
                .Select(category =>
                    new CatalogChoice<int>(
                        category.Id,
                        $"{category.NameRu} / {category.Key}"))
                .ToArray();

        if (choices.Length == 0)
        {
            _status.Text =
                "Нет совместимых категорий для переноса.";

            return;
        }

        var selector = new ComboBox
        {
            ItemsSource = choices,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        var panel = new StackPanel
        {
            Spacing = 10
        };

        panel.Children.Add(
            Text($"[{item.TypeId}] {item.Name}"));

        panel.Children.Add(Text(
            "Текущая категория: " +
            database.GetCatalogCategoryName(
                item.TypeId,
                "ru")));

        panel.Children.Add(Text("Новая категория"));
        panel.Children.Add(selector);

        panel.Children.Add(Text(
            "TypeID, класс и игровые характеристики " +
            "останутся неизменными."));

        int targetCategoryId = -1;

        bool accepted = await ShowCatalogDialogAsync(
            "Перенос предмета V2",
            panel,
            "Перенести",
            () =>
            {
                if (selector.SelectedItem
                    is not CatalogChoice<int> choice)
                {
                    throw new InvalidOperationException(
                        "Выберите новую категорию.");
                }

                targetCategoryId = choice.Value;
            });

        if (!accepted || _closed)
        {
            return;
        }

        SetBusy(true);

        try
        {
            await Task.Run(() =>
                database.MoveV2Item(
                    _assets,
                    item.TypeId,
                    targetCategoryId));

            if (_closed)
            {
                return;
            }

            PrepareV2ItemSelection(targetCategoryId);

            bool loaded = await ReloadAsync(item.TypeId);

            if (loaded && !_closed)
            {
                _status.Text =
                    $"Предмет {item.TypeId} перенесён. " +
                    "Игровые параметры сохранены.";
            }
        }
        catch (Exception exception)
        {
            _status.Text =
                $"Ошибка переноса: {exception.Message}";
        }
        finally
        {
            if (!_closed)
            {
                SetBusy(false);
            }
        }
    }

    private void PrepareV2ItemSelection(int categoryId)
    {
        _category.SelectedIndex = 0;
        _search.Text = "";

        _slotFilter.SelectedIndex = 0;
        _appearanceFilter.SelectedIndex = 0;
        _readinessFilter.SelectedIndex = 0;

        if (_v2CategoryNodes.TryGetValue(
                categoryId,
                out var node))
        {
            ExpandV2Parents(categoryId);

            _v2CategoryTree.SelectedItem = node;
        }
    }
}
