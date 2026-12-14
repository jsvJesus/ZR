using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using ZoneReborn.World.Items;

namespace Editor.Items;

public sealed partial class ItemEditorWindow
{
    private async Task EditV2CategoryAsync(bool edit)
    {
        if (_busy || _database == null || !UsesV2Catalog)
        {
            return;
        }

        ItemDatabase database = _database;

        int? selectedId = GetSelectedV2CategoryId();

        CatalogV2Category? original = edit
            ? database.CatalogV2Categories.FirstOrDefault(
                category => category.Id == selectedId)
            : null;

        if (edit && original == null)
        {
            _status.Text =
                "Выберите категорию в дереве.";

            return;
        }

        CatalogV2Category[] categories =
            database.CatalogV2Categories.ToArray();

        var parentSelector = new ComboBox
        {
            HorizontalAlignment =
                HorizontalAlignment.Stretch
        };

        CatalogChoice<int?>[] parents =
            new[]
            {
                new CatalogChoice<int?>(
                    null,
                    "Без родительской категории")
            }
            .Concat(
                categories
                    .Where(category =>
                        original == null ||
                        category.Id != original.Id &&
                        !category.Key.StartsWith(
                            original.Key + ".",
                            StringComparison.Ordinal))
                    .OrderBy(
                        category => category.Key,
                        StringComparer.Ordinal)
                    .Select(category =>
                        new CatalogChoice<int?>(
                            category.Id,
                            $"{category.NameRu} / {category.Key}")))
            .ToArray();

        parentSelector.ItemsSource = parents;

        int? initialParent = edit
            ? original!.ParentId
            : selectedId;

        parentSelector.SelectedItem =
            parents.FirstOrDefault(
                parent => parent.Value == initialParent)
            ?? parents[0];

        var key = new TextBox
        {
            Text = original == null
                ? ""
                : original.Key.Split('.').Last(),

            PlaceholderText = "category_name",
            MaxLength = 60
        };

        var nameEn = new TextBox
        {
            Text = original?.NameEn,
            PlaceholderText = "English name"
        };

        var nameRu = new TextBox
        {
            Text = original?.NameRu,
            PlaceholderText = "Русское название"
        };

        var descriptionEn = new TextBox
        {
            Text = original?.DescriptionEn,
            AcceptsReturn = true,
            MinHeight = 70,
            TextWrapping =
                Avalonia.Media.TextWrapping.Wrap
        };

        var descriptionRu = new TextBox
        {
            Text = original?.DescriptionRu,
            AcceptsReturn = true,
            MinHeight = 70,
            TextWrapping =
                Avalonia.Media.TextWrapping.Wrap
        };

        var icon = new TextBox
        {
            Text = original?.Icon,

            PlaceholderText =
                "Путь к PNG или DDS от bin/packs"
        };

        var iconPicker = new Button
        {
            Content = "Обзор..."
        };

        var clearIcon = new Button
        {
            Content = "Очистить"
        };

        iconPicker.Click += async (_, _) =>
        {
            try
            {
                var files = await StorageProvider.OpenFilePickerAsync(
                    new FilePickerOpenOptions
                    {
                        Title = "Выберите иконку категории",
                        AllowMultiple = false,

                        FileTypeFilter =
                        [
                            new FilePickerFileType(
                                "Category Icons")
                            {
                                Patterns =
                                [
                                    "*.png",
                                    "*.dds"
                                ]
                            }
                        ]
                    });

                string? path =
                    files.FirstOrDefault()
                        ?.TryGetLocalPath();

                if (string.IsNullOrWhiteSpace(path))
                {
                    return;
                }

                string relative = Path.GetRelativePath(
                        _assets.Root,
                        path)
                    .Replace('\\', '/');

                if (Path.IsPathRooted(relative) ||
                    relative.Split('/').Any(
                        part => part is "" or "." or ".."))
                {
                    throw new InvalidDataException(
                        "Иконка должна находиться внутри bin/packs.");
                }

                icon.Text = relative;
            }
            catch (Exception exception)
            {
                _status.Text =
                    $"Иконка категории: {exception.Message}";
            }
        };

        clearIcon.Click += (_, _) =>
            icon.Text = "";

        var iconActions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 5
        };

        iconActions.Children.Add(iconPicker);
        iconActions.Children.Add(clearIcon);

        var sortOrder = new NumericUpDown
        {
            Minimum = 0,
            Maximum = int.MaxValue,
            Increment = 1,
            FormatString = "0",
            Value = original?.SortOrder ?? 0
        };

        var visibleInventory = new CheckBox
        {
            Content = "Visible in Inventory",
            IsChecked =
                original?.VisibleInInventory ?? true
        };

        var visibleEditor = new CheckBox
        {
            Content = "Visible in Editor",
            IsChecked =
                original?.VisibleInEditor ?? true
        };

        var visibleShop = new CheckBox
        {
            Content = "Visible in Shop",
            IsChecked =
                original?.VisibleInShop ?? true
        };

        var classControls = Enum.GetValues<ItemClass>()
            .Select(itemClass =>
                (
                    Class: itemClass,

                    Control: new CheckBox
                    {
                        Content = itemClass.ToString(),

                        IsChecked =
                            original?.AllowedClasses
                                .Contains(itemClass) ?? false
                    }
                ))
            .ToArray();

        IReadOnlyList<ItemClass> GetParentClasses()
        {
            int? parentId =
                (parentSelector.SelectedItem
                    as CatalogChoice<int?>)?.Value;

            return parentId is int id
                ? categories.Single(
                    category => category.Id == id)
                    .AllowedClasses
                : Enum.GetValues<ItemClass>();
        }

        void RefreshAllowedClasses(bool selectDefaults)
        {
            IReadOnlyList<ItemClass> allowed =
                GetParentClasses();

            foreach (var entry in classControls)
            {
                bool available =
                    allowed.Contains(entry.Class);

                entry.Control.IsEnabled = available;

                if (!available)
                {
                    entry.Control.IsChecked = false;
                }
                else if (selectDefaults)
                {
                    entry.Control.IsChecked =
                        initialParent != null;
                }
            }
        }

        var pathPreview = new TextBlock
        {
            TextWrapping =
                Avalonia.Media.TextWrapping.Wrap
        };

        string GetFullCategoryKey()
        {
            string leaf = key.Text?.Trim() ?? "";

            int? parentId =
                (parentSelector.SelectedItem
                    as CatalogChoice<int?>)?.Value;

            if (parentId is not int id)
            {
                return leaf;
            }

            CatalogV2Category parent =
                categories.Single(
                    category => category.Id == id);

            return $"{parent.Key}.{leaf}";
        }

        void RefreshPathPreview()
        {
            pathPreview.Text =
                $"definitions/{GetFullCategoryKey().Replace('.', '/')}/category.json";
        }

        parentSelector.SelectionChanged += (_, _) =>
        {
            RefreshAllowedClasses(false);
            RefreshPathPreview();
        };

        key.TextChanged += (_, _) =>
            RefreshPathPreview();

        RefreshAllowedClasses(!edit);
        RefreshPathPreview();

        var panel = new StackPanel
        {
            Spacing = 8
        };

        panel.Children.Add(Text(
            edit
                ? $"Category ID: {original!.Id}"
                : "Category ID назначается автоматически"));

        panel.Children.Add(Text("Родительская категория"));
        panel.Children.Add(parentSelector);

        panel.Children.Add(Text("Системное имя папки"));
        panel.Children.Add(key);
        panel.Children.Add(pathPreview);

        panel.Children.Add(Text("Название EN"));
        panel.Children.Add(nameEn);

        panel.Children.Add(Text("Название RU"));
        panel.Children.Add(nameRu);

        panel.Children.Add(Text("Описание EN"));
        panel.Children.Add(descriptionEn);

        panel.Children.Add(Text("Описание RU"));
        panel.Children.Add(descriptionRu);

        panel.Children.Add(Text("Иконка категории"));
        panel.Children.Add(icon);
        panel.Children.Add(iconActions);

        panel.Children.Add(Text("Порядок отображения"));
        panel.Children.Add(sortOrder);

        panel.Children.Add(Text("Допустимые игровые классы"));

        var classesPanel = new WrapPanel
        {
            Orientation = Orientation.Horizontal
        };

        foreach (var entry in classControls)
        {
            entry.Control.Margin =
                new Avalonia.Thickness(0, 0, 12, 4);

            classesPanel.Children.Add(entry.Control);
        }

        panel.Children.Add(classesPanel);

        panel.Children.Add(Text("Видимость категории"));
        panel.Children.Add(visibleInventory);
        panel.Children.Add(visibleEditor);
        panel.Children.Add(visibleShop);

        if (edit)
        {
            panel.Children.Add(Text(
                "Изменение системного имени или родителя " +
                "перемещает все вложенные определения. " +
                "ID категории и TypeID предметов сохраняются."));
        }

        CatalogV2Category? definition = null;

        bool accepted = await ShowCatalogDialogAsync(
            edit
                ? "Редактирование категории V2"
                : "Новая категория V2",
            panel,
            "Сохранить",
            () =>
            {
                string leaf = key.Text?.Trim() ?? "";

                if (leaf.Length == 0 ||
                    leaf.Any(character =>
                        character is not (
                            >= 'a' and <= 'z' or
                            >= '0' and <= '9' or '_')))
                {
                    throw new InvalidDataException(
                        "Системное имя должно содержать " +
                        "строчные английские буквы, цифры " +
                        "или символ подчёркивания.");
                }

                string english =
                    nameEn.Text?.Trim() ?? "";

                string russian =
                    nameRu.Text?.Trim() ?? "";

                if (english.Length == 0 ||
                    russian.Length == 0)
                {
                    throw new InvalidDataException(
                        "Заполните названия EN и RU.");
                }

                if (sortOrder.Value is not decimal order ||
                    order < 0 ||
                    order > int.MaxValue ||
                    order != decimal.Truncate(order))
                {
                    throw new InvalidDataException(
                        "Порядок отображения должен быть " +
                        "целым неотрицательным числом.");
                }

                ItemClass[] classes = classControls
                    .Where(entry =>
                        entry.Control.IsEnabled &&
                        entry.Control.IsChecked == true)
                    .Select(entry => entry.Class)
                    .ToArray();

                if (classes.Length == 0)
                {
                    throw new InvalidDataException(
                        "Выберите хотя бы один игровой класс.");
                }

                int? parentId =
                    (parentSelector.SelectedItem
                        as CatalogChoice<int?>)?.Value;

                definition = new CatalogV2Category(
                    original?.Id ?? 0,

                    parentId,

                    GetFullCategoryKey(),

                    english,
                    russian,

                    descriptionEn.Text?.Trim() ?? "",
                    descriptionRu.Text?.Trim() ?? "",

                    icon.Text?.Trim(),

                    (int)order,

                    classes,

                    visibleInventory.IsChecked == true,
                    visibleEditor.IsChecked == true,
                    visibleShop.IsChecked == true);
            });

        if (!accepted ||
            definition == null ||
            _closed)
        {
            return;
        }

        CatalogV2Category request = definition;

        SetBusy(true);

        try
        {
            int id = await Task.Run(() =>
                database.SaveV2Category(
                    _assets,
                    request));

            if (_closed)
            {
                return;
            }

            if (!await ReloadAsync())
            {
                return;
            }

            if (_closed)
            {
                return;
            }

            PrepareV2ItemSelection(id);

            Filter();

            _status.Text = edit
                ? $"Категория {id} сохранена."
                : $"Категория {id} создана.";
        }
        catch (Exception exception)
        {
            _status.Text =
                $"Ошибка категории V2: {exception.Message}";
        }
        finally
        {
            if (!_closed)
            {
                SetBusy(false);
            }
        }
    }
}
