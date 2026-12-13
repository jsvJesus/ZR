using System.Globalization;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using ZoneReborn.World.Data;
using ZoneReborn.World.Items;

namespace Editor.Items;

public sealed partial class ItemEditorWindow
{
    private sealed record CatalogChoice<T>(T Value, string Label)
    {
        public override string ToString() => Label;
    }

    private readonly ComboBox _subcategory = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly ComboBox _slotFilter = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly ComboBox _appearanceFilter = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly ComboBox _readinessFilter = new()
    {
        ItemsSource = new[] { "Любая готовность", "Готовые к выдаче", "Заблокированные", "Отключённые", "Системные / внешний вид" },
        SelectedIndex = 0,
        HorizontalAlignment = HorizontalAlignment.Stretch
    };
    private readonly List<Button> _catalogActions = new();

    private Control BuildCatalogFilters()
    {
        var panel = new StackPanel
        {
            Spacing = 5,
            Margin = new Thickness(0, 0, 0, 8)
        };

        if (IsV2Mode)
        {
            panel.Children.Add(
                BuildV2CategoryTree());
        }

        _subcategory.IsVisible = !IsV2Mode;

        foreach (ComboBox filter in new[]
                 {
                     _subcategory,
                     _slotFilter,
                     _appearanceFilter,
                     _readinessFilter
                 })
        {
            panel.Children.Add(filter);

            filter.SelectionChanged += (_, _) =>
                Filter();
        }

        return panel;
    }

    private Control BuildCatalogActions()
    {
        var panel = new WrapPanel { Orientation = Orientation.Horizontal };
        Add("Новая подкатегория", () => EditCategoryAsync(false));
        Add("Изменить подкатегорию", () => EditCategoryAsync(true));
        Add("Перенести предмет", ChangeCategoryAsync);
        Add("Импорт JSON", ImportDefinitionsAsync);
        Add("Сопоставить ресурсы", MapResourcesAsync);
        Add("Диагностика", ShowDiagnosticsAsync);
        Add("Рендер иконки", RenderSelectedItemIconAsync);
        Add("Перенести overrides", MigrateOverridesAsync);
        Add("Подготовить пакеты", PublishCatalogAsync);
        return panel;

        void Add(string title, Func<Task> action)
        {
            var button = new Button { Content = title, Margin = new Thickness(0, 0, 4, 4) };
            button.Click += async (_, _) =>
            {
                if (_busy) return;
                try { await action(); }
                catch (Exception exception) { _status.Text = $"{title}: {exception.Message}"; }
            };
            _catalogActions.Add(button);
            panel.Children.Add(button);
        }
    }

    private void SetCatalogFiltersBusy(bool busy)
    {
        foreach (ComboBox filter in new[]
                 {
                     _subcategory,
                     _slotFilter,
                     _appearanceFilter,
                     _readinessFilter
                 })
        {
            filter.IsEnabled = !busy;
        }

        _v2CategoryTree.IsEnabled = !busy;

        foreach (Button button in _catalogActions)
        {
            bool supported = IsV2Mode
                ? Equals(button.Content, "Диагностика") ||
                  Equals(button.Content, "Перенести предмет") ||
                  Equals(button.Content, "Новая подкатегория") ||
                  Equals(button.Content, "Изменить подкатегорию") ||
                  Equals(button.Content, "Рендер иконки")
                : !Equals(button.Content, "Рендер иконки");

            button.IsEnabled =
                !busy &&
                _database != null &&
                supported;
        }
    }

    private void RefreshCatalogFilters()
    {
        if (_database == null) return;

        if (IsV2Mode)
        {
            RefreshV2CategoryTree();
        }

        int? category = (_subcategory.SelectedItem as CatalogChoice<int?>)?.Value;
        string? slot = (_slotFilter.SelectedItem as CatalogChoice<string?>)?.Value;
        string? appearance = (_appearanceFilter.SelectedItem as CatalogChoice<string?>)?.Value;
        var categories = new[] { new CatalogChoice<int?>(null, "Все подкатегории") }
            .Concat(_database.Categories.Categories.Select(value =>
                new CatalogChoice<int?>(value.Id, $"[{value.Id}] {_database.GetCategoryName(value.Id)}")))
            .ToArray();
        _subcategory.ItemsSource = categories;
        _subcategory.SelectedItem = categories.FirstOrDefault(value => value.Value == category) ?? categories[0];
        Fill(_slotFilter, _database.AllItems.SelectMany(item => item.Integration.Slots), "Любой слот", slot);
        Fill(_appearanceFilter, _database.AllItems.Select(item => item.Integration.CustomizationGroup).OfType<string>(),
            "Любая кастомизация", appearance);

        static void Fill(ComboBox control, IEnumerable<string> values, string all, string? selected)
        {
            var choices = new[] { new CatalogChoice<string?>(null, all) }
                .Concat(values.Distinct(StringComparer.Ordinal).OrderBy(value => value)
                    .Select(value => new CatalogChoice<string?>(value, value))).ToArray();
            control.ItemsSource = choices;
            control.SelectedItem = choices.FirstOrDefault(value => value.Value == selected) ?? choices[0];
        }
    }

    private bool MatchesCatalogFilters(
        ItemDefinition item)
    {
        int? category =
            (_subcategory.SelectedItem as CatalogChoice<int?>)
            ?.Value;

        string? slot =
            (_slotFilter.SelectedItem as CatalogChoice<string?>)
            ?.Value;

        string? appearance =
            (_appearanceFilter.SelectedItem as CatalogChoice<string?>)
            ?.Value;

        bool categoryMatches = IsV2Mode
            ? MatchesV2Category(item)
            : category == null ||
              item.CategoryId == category;

        return categoryMatches &&
               (slot == null ||
                item.Integration.Slots.Contains(slot)) &&
               (appearance == null ||
                item.Integration.CustomizationGroup == appearance) &&
               (_readinessFilter.SelectedIndex switch
               {
                   1 => item.IsSpawnable,

                   2 => item.IsEnabled &&
                        !item.Integration.IsReady,

                   3 => !item.IsEnabled,

                   4 => item.IsProtected ||
                        item.Integration.CustomizationGroup != null,

                   _ => true
               });
    }

    private async Task EditCategoryAsync(bool edit)
    {
        if (_database == null)
        {
            return;
        }

        if (IsV2Mode)
        {
            await EditV2CategoryAsync(edit);

            return;
        }
        int? selectedId = (_subcategory.SelectedItem as CatalogChoice<int?>)?.Value;
        selectedId ??= (_items.SelectedItem as ItemDefinition)?.CategoryId;
        ItemCategoryDefinition? original = edit
            ? _database.Categories.Categories.FirstOrDefault(value => value.Id == selectedId)
            : null;
        if (edit && original == null) throw new InvalidOperationException("Выберите подкатегорию.");
        var id = new NumericUpDown
        {
            Minimum = 0, Maximum = int.MaxValue, Increment = 1, FormatString = "0",
            Value = original?.Id ?? checked(_database.Categories.Categories.Max(value => value.Id) + 1),
            IsEnabled = !edit
        };
        var name = new TextBox { Text = original?.Name, PlaceholderText = "Название" };
        var localization = new TextBox { Text = original?.LocalizationKey, PlaceholderText = "Ключ локализации" };
        var parent = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        var parents = new[] { new CatalogChoice<int?>(null, "Без родительской категории") }
            .Concat(_database.Categories.Categories.Where(value => value.Id != original?.Id)
                .Select(value => new CatalogChoice<int?>(value.Id, $"[{value.Id}] {value.Name}"))).ToArray();
        parent.ItemsSource = parents;
        parent.SelectedItem = parents.FirstOrDefault(value => value.Value == original?.ParentId) ?? parents[0];
        var panel = new StackPanel { Spacing = 8 };
        panel.Children.Add(Text("ID / название / ключ локализации / родитель"));
        panel.Children.Add(id);
        panel.Children.Add(name);
        panel.Children.Add(localization);
        panel.Children.Add(parent);
        panel.Children.Add(Text("Совместимые игровые классы"));
        var classes = Enum.GetValues<ItemClass>().Select(value => (Value: value,
            Control: new CheckBox { Content = value.ToString(), IsChecked = original?.Classes.Contains(value) ?? false })).ToArray();
        foreach (var entry in classes) panel.Children.Add(entry.Control);
        if (await ShowCatalogDialogAsync(edit ? "Подкатегория" : "Новая подкатегория", panel, "Сохранить", () =>
        {
            if (id.Value is not decimal number || number != decimal.Truncate(number))
                throw new InvalidDataException("ID должен быть целым числом.");
            var definition = (original ?? new ItemCategoryDefinition()) with
            {
                Id = (int)number,
                ParentId = (parent.SelectedItem as CatalogChoice<int?>)?.Value,
                Name = name.Text?.Trim() ?? "",
                LocalizationKey = localization.Text?.Trim() ?? "",
                Classes = classes.Where(entry => entry.Control.IsChecked == true).Select(entry => entry.Value).ToArray()
            };
            _database.SaveCategory(definition);
        })) await ReloadAsync((_items.SelectedItem as ItemDefinition)?.TypeId);
    }

    private async Task ChangeCategoryAsync()
    {
        if (IsV2Mode)
        {
            await MoveV2ItemAsync();

            return;
        }

        if (_database == null || _items.SelectedItem is not ItemDefinition item) return;
        var choices = _database.Categories.Categories.Where(value => value.Classes.Contains(item.Class))
            .Select(value => new CatalogChoice<int>(value.Id, $"[{value.Id}] {_database.GetCategoryName(value.Id)}")).ToArray();
        var selector = new ComboBox { ItemsSource = choices, HorizontalAlignment = HorizontalAlignment.Stretch };
        selector.SelectedItem = choices.FirstOrDefault(value => value.Value == item.CategoryId) ?? choices.FirstOrDefault();
        var panel = new StackPanel { Spacing = 10 };
        panel.Children.Add(Text(item.Name));
        panel.Children.Add(selector);
        if (await ShowCatalogDialogAsync("Перенос в подкатегорию", panel, "Перенести", () =>
        {
            if (selector.SelectedItem is not CatalogChoice<int> selected) throw new InvalidOperationException("Выберите подкатегорию.");
            ItemOverride metadata = item.EditorMetadata;
            var properties = metadata.Properties == null ? new Dictionary<string, string>() : new Dictionary<string, string>(metadata.Properties);
            properties["Category"] = selected.Value.ToString(CultureInfo.InvariantCulture);
            _database.SaveChanges(_assets, item.TypeId, metadata with { Properties = properties });
        })) await ReloadAsync(item.TypeId);
    }

    private async Task ImportDefinitionsAsync()
    {
        if (_database == null) return;
        ItemClass itemClass = _items.SelectedItem is ItemDefinition selected ? selected.Class :
            Enum.TryParse(_category.SelectedItem as string, true, out ItemClass value) ? value :
            throw new InvalidOperationException("Выберите игровой класс или предмет для импорта.");
        string? path = await PickJsonAsync($"Импорт {itemClass}: записи JSON этого класса");
        if (path == null) return;
        SetBusy(true);
        try
        {
            ItemDatabase database = _database;
            await Task.Run(() => database.ImportDefinitions(_assets, itemClass, path));
            if (await ReloadAsync()) _status.Text = $"Импорт {itemClass} завершён. Изменения применятся в следующей сессии.";
        }
        finally { if (!_closed) SetBusy(false); }
    }

    private async Task MigrateOverridesAsync()
    {
        if (_database == null) return;
        string legacyPath = Path.Combine(_database.SourceDirectory, "overrides.json");
        if (!File.Exists(legacyPath)) { _status.Text = "Legacy overrides отсутствуют."; return; }
        using (JsonDocument legacy = JsonDocument.Parse(await File.ReadAllTextAsync(legacyPath)))
        {
            if (legacy.RootElement.ValueKind == JsonValueKind.Object && !legacy.RootElement.EnumerateObject().Any())
            { _status.Text = "В overrides.json нет данных для переноса."; return; }
        }
        SetBusy(true);
        try
        {
            await Task.Run(() => ItemDatabase.MigrateLegacyOverrides(_assets));
            if (await ReloadAsync()) _status.Text = "Overrides перенесены в JSON классов; резервная копия сохранена.";
        }
        finally { if (!_closed) SetBusy(false); }
    }

    private async Task MapResourcesAsync()
    {
        if (_database == null) return;
        string? path = await PickJsonAsync("Ресурсы: {\"TypeID\": {\"IconName\": \"path.dds\", \"ModelPath\": \"path.model\"}}");
        if (path == null) return;
        using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(path));
        if (document.RootElement.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Ожидается объект: TypeID → свойства ресурсов.");
        var mappings = new Dictionary<int, Dictionary<string, string>>();
        foreach (JsonProperty record in document.RootElement.EnumerateObject())
        {
            if (!int.TryParse(record.Name, NumberStyles.None, CultureInfo.InvariantCulture, out int typeId) ||
                record.Value.ValueKind != JsonValueKind.Object)
                throw new InvalidDataException($"Некорректная запись: {record.Name}");
            ItemDefinition item = _database.Get(typeId);
            var resourceFields = item.GetEditableFields().Where(field =>
                field.ValueType == "Text" &&
                (field.Path == "IconName" || field.Path == "ModelPath" || field.Path == "OnFlorModel" ||
                 field.Path.StartsWith("ModelNames[", StringComparison.Ordinal) ||
                 field.Path.StartsWith("ModelNames/", StringComparison.Ordinal)))
                .Select(field => field.Path).ToHashSet(StringComparer.Ordinal);
            var properties = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (JsonProperty field in record.Value.EnumerateObject())
            {
                if (!resourceFields.Contains(field.Name) || field.Value.ValueKind != JsonValueKind.String ||
                    !properties.TryAdd(field.Name, field.Value.GetString()!))
                    throw new InvalidDataException($"[{typeId}] Неизвестное или повторное свойство ресурса: {field.Name}");
            }
            if (properties.Count == 0 || !mappings.TryAdd(typeId, properties))
                throw new InvalidDataException($"Пустая или повторная запись: {typeId}");
        }
        if (mappings.Count == 0) throw new InvalidDataException("Нет сопоставлений ресурсов.");
        var preview = new TextBox
        {
            Text = string.Join("\n", mappings.SelectMany(pair => pair.Value.Select(value =>
                $"[{pair.Key}] {value.Key} → {value.Value}"))),
            IsReadOnly = true, AcceptsReturn = true, MinHeight = 280,
            TextWrapping = Avalonia.Media.TextWrapping.Wrap
        };
        if (await ShowCatalogDialogAsync("Сопоставление ресурсов", preview, "Применить", () =>
            _database.ApplyResourceMappings(_assets, mappings)))
        {
            if (await ReloadAsync()) _status.Text = $"Сопоставлены ресурсы {mappings.Count} предметов.";
        }
    }

    private async Task PublishCatalogAsync()
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        { Title = "Папка для клиентского и серверного пакетов", AllowMultiple = false });
        if (folders.FirstOrDefault()?.TryGetLocalPath() is not string directory) return;
        SetBusy(true);
        try
        {
            var result = await Task.Run(() => CatalogPublication.Publish(_assets, directory));
            _status.Text = $"Пакеты {result.Version}: {result.PublicDirectory}; {result.ServerDirectory}";
        }
        finally { if (!_closed) SetBusy(false); }
    }

    private async Task ShowDiagnosticsAsync()
    {
        if (_database == null) return;
        var text = new TextBox
        {
            Text = string.Join("\n", _database.Warnings.Concat(_database.AllItems
                .Where(item => !item.Integration.IsReady)
                .Select(item => $"[{item.TypeId}] {item.Name}: {item.Integration.Status}\n  " +
                    string.Join("\n  ", item.Integration.Issues)))),
            IsReadOnly = true, AcceptsReturn = true, TextWrapping = Avalonia.Media.TextWrapping.Wrap,
            MinHeight = 300
        };
        await ShowCatalogDialogAsync("Диагностика каталога", text, "Закрыть", () => { });
    }

    private async Task<string?> PickJsonAsync(string title)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title, AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("JSON") { Patterns = ["*.json"] }]
        });
        return files.FirstOrDefault()?.TryGetLocalPath();
    }

    private async Task<bool> ShowCatalogDialogAsync(string title, Control content, string action, Action save)
    {
        var error = Text("");
        var panel = new StackPanel { Spacing = 10, Margin = new Thickness(16) };
        panel.Children.Add(content);
        panel.Children.Add(error);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        var accept = new Button { Content = action };
        var cancel = new Button { Content = "Отмена" };
        buttons.Children.Add(accept);
        buttons.Children.Add(cancel);
        panel.Children.Add(buttons);
        var dialog = new Window
        {
            Title = title, Width = 620, Height = 610, MinWidth = 400, MinHeight = 250,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new ScrollViewer { Content = panel }
        };
        accept.Click += (_, _) =>
        {
            try { save(); dialog.Close(true); }
            catch (Exception exception) { error.Text = exception.Message; }
        };
        cancel.Click += (_, _) => dialog.Close(false);
        return await dialog.ShowDialog<bool>(this);
    }
}
