using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Items;

namespace Editor.Items
{
    public sealed partial class ItemEditorWindow : Window
    {
        private readonly AssetPaths _assets;

        private ItemDatabase? _database;

        private WriteableBitmap? _bitmap;

        private bool _busy;

        private bool _closed;

        private readonly ComboBox _category = new()
        {
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        private readonly TextBox _search = new()
        {
            PlaceholderText = "Название или TypeID..."
        };

        private readonly ListBox _items = new();

        private readonly Image _icon = new()
        {
            Width = 96,
            Height = 96,
            Stretch = Stretch.Uniform
        };

        private readonly TextBlock _title = new()
        {
            FontSize = 22,
            FontWeight = FontWeight.SemiBold,
            TextWrapping = TextWrapping.Wrap
        };

        private readonly TextBlock _identity = Text("");

        private readonly TextBlock _iconStatus = Text("");

        private readonly TextBlock _description = Text("");

        private readonly TextBlock _details = Text("");

        private readonly TextBlock _resources = Text("");

        private readonly TextBlock _status = Text("");

        private readonly TextBox _name = new();

        private readonly TextBox _descriptionOverride = new()
        {
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            MinHeight = 100
        };

        private readonly NumericUpDown _maxStack = new()
        {
            Minimum = 1,
            Maximum = int.MaxValue,
            Increment = 1,
            FormatString = "0"
        };

        private readonly CheckBox _dropOnDeath = new()
        {
            Content = "Выпадает при смерти"
        };

        private readonly Button _save = new()
        {
            Content = "Save Changes",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsEnabled = false
        };

        public ItemEditorWindow(
            AssetPaths assets,
            string? v2Directory = null)
        {
            _assets = assets;

            _v2Directory = v2Directory == null
                ? null
                : Path.GetFullPath(v2Directory);

            Title = IsV2Mode
                ? $"Item Editor — V2 — {_v2Directory}"
                : "Item Editor — V1";

            Width = 1150;
            Height = 780;

            MinWidth = 850;
            MinHeight = 600;

            WindowStartupLocation =
                WindowStartupLocation.CenterOwner;

            BuildInterface();

            _category.ItemsSource = new[] { "ALL ITEMS" }
                .Concat(
                    Enum.GetValues<ItemClass>()
                        .Select(value =>
                            value.ToString().ToUpperInvariant()))
                .ToArray();

            _category.SelectedIndex = 0;

            _category.SelectionChanged += (_, _) => Filter();

            _search.TextChanged += (_, _) => Filter();

            _items.SelectionChanged += (_, _) =>
                ShowSelected();

            _save.Click += async (_, _) =>
                await SaveAsync();

            Opened += async (_, _) =>
            {
                await ReloadAsync();
            };

            Closed += (_, _) =>
            {
                _closed = true;
                _disposeV2Icon?.Invoke();
                _disposeV2Icon = null;
                _renderV2Icon = null;
                _readV2IconSettings = null;
                _modelImportCancellation?.Cancel();

                ClearIcon();
            };
        }

        private void BuildInterface()
        {
            var root = new Grid
            {
                RowDefinitions = new RowDefinitions("*,Auto"),
                Margin = new Thickness(14)
            };

            var content = new Grid
            {
                ColumnDefinitions =
                    new ColumnDefinitions("340,*")
            };

            var browser = new Grid
            {
                RowDefinitions =
                    new RowDefinitions("Auto,Auto,Auto,Auto,*"),

                Margin = new Thickness(0, 0, 14, 0)
            };

            var browserTitle = Header("ITEM DATABASE");

            browserTitle.Margin =
                new Thickness(0, 0, 0, 10);

            var browserHeader = new StackPanel
            {
                Spacing = 4
            };

            browserHeader.Children.Add(browserTitle);

            browserHeader.Children.Add(
                BuildCatalogToolbar());

            browser.Children.Add(browserHeader);

            Grid.SetRow(_category, 1);

            _category.Margin =
                new Thickness(0, 0, 0, 8);

            browser.Children.Add(_category);

            Grid.SetRow(_search, 2);

            _search.Margin =
                new Thickness(0, 0, 0, 8);

            browser.Children.Add(_search);

            Control filters = BuildCatalogFilters();
            Grid.SetRow(filters, 3);
            browser.Children.Add(filters);

            Grid.SetRow(_items, 4);

            browser.Children.Add(_items);

            content.Children.Add(browser);

            var properties = new StackPanel
            {
                Spacing = 10,
                Margin = new Thickness(14, 0, 8, 14)
            };

            var preview = new Grid
            {
                ColumnDefinitions =
                    new ColumnDefinitions("112,*")
            };

            preview.Children.Add(_icon);

            var identity = new StackPanel
            {
                Spacing = 5,
                VerticalAlignment = VerticalAlignment.Center
            };

            identity.Children.Add(_title);
            identity.Children.Add(_identity);
            identity.Children.Add(_iconStatus);

            Grid.SetColumn(identity, 1);

            preview.Children.Add(identity);

            properties.Children.Add(preview);

            properties.Children.Add(new Separator());

            properties.Children.Add(
                Header("DESCRIPTION"));

            properties.Children.Add(_description);

            properties.Children.Add(new Separator());

            properties.Children.Add(
                Header("GENERAL PROPERTIES"));

            properties.Children.Add(_details);

            properties.Children.Add(
                Header("РЕДАКТИРОВАНИЕ ХАРАКТЕРИСТИК"));

            properties.Children.Add(_propertyPanel);

            properties.Children.Add(new Separator());

            properties.Children.Add(
                Header("RESOURCES"));

            properties.Children.Add(_resources);

            properties.Children.Add(BuildModelImportControls());

            properties.Children.Add(new Separator());

            properties.Children.Add(
                Header("НАСТРОЙКИ ПРЕДМЕТА"));

            properties.Children.Add(
                Text("Пустое текстовое поле использует оригинальную локализацию."));

            properties.Children.Add(
                Text("Название"));

            properties.Children.Add(_name);

            properties.Children.Add(
                Text("Описание"));

            properties.Children.Add(_descriptionOverride);

            properties.Children.Add(
                Text("Максимальный размер стака"));

            properties.Children.Add(_maxStack);

            properties.Children.Add(_enabled);

            properties.Children.Add(_dropOnDeath);

            var scroll = new ScrollViewer
            {
                Content = properties
            };

            Grid.SetColumn(scroll, 1);

            content.Children.Add(scroll);

            root.Children.Add(content);

            _status.Margin =
                new Thickness(0, 10, 0, 0);

            var footer = new Grid
            {
                ColumnDefinitions =
                    new ColumnDefinitions("*,220"),

                Margin =
                    new Thickness(0, 10, 0, 0)
            };

            _status.VerticalAlignment =
                VerticalAlignment.Center;

            footer.Children.Add(_status);

            Grid.SetColumn(_save, 1);

            footer.Children.Add(_save);

            Grid.SetRow(footer, 1);

            root.Children.Add(footer);

            Content = root;
        }

        private async Task<bool> ReloadAsync(
            int? selectedTypeId = null)
        {
            SetBusy(true);

            _status.Text =
                "Загрузка каталога предметов...";

            try
            {
                ItemDatabase database = await Task.Run(
                    () => IsV2Mode
                        ? ItemDatabase.ReadV2Preview(
                            _assets,
                            _v2Directory!,
                            "ru")
                        : ItemDatabase.ReadForEditor(_assets));

                if (_closed)
                {
                    return false;
                }

                LoadV2PropertyGroups(database);
                _database = database;
                RefreshCatalogFilters();
                Filter(selectedTypeId);

                _status.Text =
                    $"Всего: {database.AllItems.Count} | " +
                    $"Активные: {database.Count} | " +
                    $"Собственные: {database.AllItems.Count(item => item.IsCustom)} | " +
                    $"Предупреждения: {database.Warnings.Count}";

                return true;
            }
            catch (Exception exception)
            {
                _status.Text =
                    $"Ошибка загрузки: {exception.Message}";

                return false;
            }
            finally
            {
                if (!_closed)
                {
                    SetBusy(false);
                }
            }
        }

        private void Filter(
            int? selectedTypeId = null)
        {
            if (_database == null)
            {
                return;
            }

            selectedTypeId ??=
                (_items.SelectedItem as ItemDefinition)?.TypeId;

            string category =
                _category.SelectedItem as string ??
                "ALL ITEMS";

            string query = _search.Text?.Trim() ?? "";

            ItemDefinition[] result = _database.AllItems
                .Where(item =>
                    category == "ALL ITEMS" ||
                    item.Category == category)
                .Where(MatchesCatalogFilters)
                .Where(item =>
                    query.Length == 0 ||
                    item.Name.Contains(
                        query,
                        StringComparison.OrdinalIgnoreCase) ||
                    item.ShortName.Contains(
                        query,
                        StringComparison.OrdinalIgnoreCase) ||
                    item.ScriptName.Contains(
                        query,
                        StringComparison.OrdinalIgnoreCase) ||
                    item.TypeId.ToString().Contains(
                        query,
                        StringComparison.Ordinal) ||
                    MatchesV2Search(item, query))
                .OrderBy(item => item.Name)
                .ThenBy(item => item.TypeId)
                .ToArray();

            _items.ItemsSource = result;

            _items.SelectedItem =
                result.FirstOrDefault(
                    item => item.TypeId == selectedTypeId) ??
                result.FirstOrDefault();

            if (_items.SelectedItem == null)
            {
                ShowSelected();
            }

            _status.Text =
                $"Найдено: {result.Length} из {_database.AllItems.Count}";
        }

        private void ShowSelected()
        {
            _disposeV2Icon?.Invoke();

            _disposeV2Icon = null;
            _renderV2Icon = null;
            _readV2IconSettings = null;

            ClearIcon();

            _modelImportInfo.Text = "";

            _propertyPanel.Children.Clear();

            _propertyInputs.Clear();
            _readV2GridEdit = null;
            _readV2BackpackCapacity = null;

            _enabled.IsChecked = false;

            _iconStatus.Text = "";

            if (_items.SelectedItem is not ItemDefinition item)
            {
                _title.Text = "Предмет не выбран";

                _identity.Text = "";
                _description.Text = "";
                _details.Text = "";
                _resources.Text = "";
                _name.Text = "";
                _descriptionOverride.Text = "";

                _save.IsEnabled = false;

                UpdateCatalogControls();

                return;
            }

            _title.Text = item.Name;

            _identity.Text =
                $"TypeID: {item.TypeId}\n" +
                $"{item.Category} / Category ID: {item.CategoryId}\n" +
                $"Подкатегория: {_database?.GetCategoryName(item.CategoryId)}\n" +
                $"Script: {item.ScriptName}\n" +
                $"Источник: {(item.IsCustom ? "Собственный" : "Stalker Online")}\n" +
                $"Состояние: {(item.IsEnabled ? "Включён" : "Отключён")}";

            _description.Text =
                string.IsNullOrWhiteSpace(item.Description)
                    ? "Описание отсутствует."
                    : item.Description;

            _identity.Text += BuildV2ItemIdentity(item);

            _details.Text = BuildDetails(item);

            _enabled.IsChecked = item.IsEnabled;

            BuildPropertyEditor(item);

            _resources.Text =
                $"Icon: {item.IconPath}\n\n" +
                $"Model: {item.ModelPath}\n\n" +
                $"Floor Model: {item.FloorModelPath}\n\n" +
                $"Models:\n{string.Join("\n", item.ModelNames)}\n\n" +
                $"Готовность: {item.Integration.Status}\n" +
                $"Слоты: {string.Join(", ", item.Integration.Slots)}\n" +
                $"Кастомизация: {item.Integration.CustomizationGroup ?? "—"}\n" +
                string.Join("\n", item.Integration.Issues);

            ItemOverride itemOverride = item.EditorMetadata;

            _name.Text = itemOverride?.Name ?? "";

            _name.PlaceholderText = item.Name;

            _descriptionOverride.Text =
                itemOverride?.Description ?? "";

            _descriptionOverride.PlaceholderText =
                "Оригинальное описание";

            _maxStack.Value = item.MaxStack;

            _dropOnDeath.IsChecked = item.DropOnDeath;

            try
            {
                _bitmap = ItemIconLoader.Load(
                    _assets,
                    item);

                _icon.Source = _bitmap;

                if (_bitmap == null)
                {
                    _iconStatus.Text = "DDS-иконка отсутствует.";
                }
            }
            catch (Exception exception)
            {
                _iconStatus.Text =
                    $"DDS: {exception.Message}";
            }

            _save.IsEnabled = !_busy;
            UpdateCatalogControls();
        }

        private static string BuildDetails(
            ItemDefinition item)
        {
            var text = new StringBuilder();

            text.AppendLine(
                $"Класс: {item.Category}");

            text.AppendLine(
                $"Подкатегория: {item.CategoryId}");

            text.AppendLine(
                $"Тип: {(item.IsCustom ? "Собственный" : "Оригинальный")}");

            text.AppendLine(
                $"Стакается: {(item.IsStackable ? "Да" : "Нет")}");

            text.AppendLine(
                $"Выпадает при смерти: {(item.DropOnDeath ? "Да" : "Нет")}");

            if (item.OriginalDropPercent is double drop)
            {
                text.AppendLine(
                    $"Оригинальный шанс выпадения SO: {drop:P1}");
            }

            if (item.TemplateTypeId is int templateId)
            {
                text.AppendLine(
                    $"TypeID шаблона: {templateId}");
            }

            if (item.IsProtected)
            {
                text.AppendLine(
                    "Системный предмет — отключение запрещено.");
            }

            return text.ToString().TrimEnd();
        }

        private async Task SaveAsync()
        {
            if (_busy ||
                _database == null ||
                _items.SelectedItem is not ItemDefinition item)
            {
                return;
            }

            if (_maxStack.Value is not decimal stack ||
                stack < 1 ||
                stack > int.MaxValue ||
                stack != decimal.Truncate(stack))
            {
                _status.Text =
                    "Некорректный размер стака.";

                return;
            }

            string name = _name.Text?.Trim() ?? "";

            string description =
                _descriptionOverride.Text?.Trim() ?? "";

            ItemOverride previous = item.EditorMetadata;

            SetBusy(true);
            try
            {
                var itemOverride = previous with
                {
                    Name = name.Length > 0
                        ? name
                        : null,

                    Description = description.Length > 0
                        ? description
                        : null,

                    MaxStack = (int)stack,

                    Enabled = _enabled.IsChecked == true,

                    DropOnDeath =
                    _dropOnDeath.IsChecked == true,

                    BackpackCapacity = ReadV2BackpackCapacity(previous),
                    Properties = ReadPropertyChanges(previous)
                };

                ItemDatabase database = _database;

                CatalogV2GridEdit? gridEdit =
                    ReadV2GridEdit();

                CatalogV2IconSettings? iconSettings =
                    IsV2Mode
                        ? _readV2IconSettings?.Invoke()
                        : null;

                await Task.Run(() =>
                {
                    if (IsV2Mode)
                    {
                        _ = database.SaveV2Item(
                            _assets,
                            item.TypeId,
                            itemOverride,
                            gridEdit: gridEdit,
                            iconSettings: iconSettings);
                    }
                    else
                    {
                        database.SaveChanges(
                            _assets,
                            item.TypeId,
                            itemOverride);
                    }
                });

                bool loaded = await ReloadAsync(item.TypeId);

                if (!_closed && loaded)
                {
                    _status.Text = IsV2Mode
                        ? $"Предмет {item.TypeId} сохранён в каталоге V2. " +
                          "Рабочий игровой каталог пока не изменён."
                        : $"Предмет {item.TypeId} сохранён. " +
                          "Изменения применятся при следующем запуске Play Mode.";
                }
            }
            catch (Exception exception)
            {
                _status.Text =
                    $"Ошибка сохранения: {exception.Message}";
            }
            finally
            {
                if (!_closed) SetBusy(false);
            }
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;

            _category.IsEnabled = !busy;

            _search.IsEnabled = !busy;

            _items.IsEnabled = !busy;

            _name.IsEnabled = !busy;

            _descriptionOverride.IsEnabled = !busy;

            _maxStack.IsEnabled = !busy;

            _dropOnDeath.IsEnabled = !busy;

            _save.IsEnabled =
                !busy &&
                _items.SelectedItem is ItemDefinition;

            SetCatalogFiltersBusy(busy);
            UpdateCatalogControls();
        }

        private void ClearIcon()
        {
            _icon.Source = null;

            _bitmap?.Dispose();

            _bitmap = null;
        }

        private static TextBlock Text(string value)
        {
            return new TextBlock
            {
                Text = value,
                TextWrapping = TextWrapping.Wrap,
                FontSize = 13
            };
        }

        private static TextBlock Header(string value)
        {
            return new TextBlock
            {
                Text = value,
                FontWeight = FontWeight.Bold,
                FontSize = 13
            };
        }
    }
}
