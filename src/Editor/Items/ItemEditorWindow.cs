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
    public sealed class ItemEditorWindow : Window
    {
        private readonly AssetPaths _assets;

        private ItemDatabase? _database;

        private Dictionary<int, ItemOverride> _overrides = new();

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

        public ItemEditorWindow(AssetPaths assets)
        {
            _assets = assets;

            Title = "Item Editor";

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
                await ReloadAsync();

            Closed += (_, _) =>
            {
                _closed = true;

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
                    new RowDefinitions("Auto,Auto,Auto,*"),

                Margin = new Thickness(0, 0, 14, 0)
            };

            var browserTitle = Header("ITEM DATABASE");

            browserTitle.Margin =
                new Thickness(0, 0, 0, 10);

            browser.Children.Add(browserTitle);

            Grid.SetRow(_category, 1);

            _category.Margin =
                new Thickness(0, 0, 0, 8);

            browser.Children.Add(_category);

            Grid.SetRow(_search, 2);

            _search.Margin =
                new Thickness(0, 0, 0, 8);

            browser.Children.Add(_search);

            Grid.SetRow(_items, 3);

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

            properties.Children.Add(new Separator());

            properties.Children.Add(
                Header("RESOURCES"));

            properties.Children.Add(_resources);

            properties.Children.Add(new Separator());

            properties.Children.Add(
                Header("ITEM OVERRIDES"));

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

            properties.Children.Add(_dropOnDeath);

            properties.Children.Add(_save);

            var scroll = new ScrollViewer
            {
                Content = properties
            };

            Grid.SetColumn(scroll, 1);

            content.Children.Add(scroll);

            root.Children.Add(content);

            _status.Margin =
                new Thickness(0, 10, 0, 0);

            Grid.SetRow(_status, 1);

            root.Children.Add(_status);

            Content = root;
        }

        private async Task ReloadAsync(
            int? selectedTypeId = null)
        {
            SetBusy(true);

            _status.Text = "Загрузка каталога предметов...";

            try
            {
                ItemDatabase database = await Task.Run(
                    () => ItemDatabase.ReadForEditor(_assets));

                if (_closed)
                {
                    return;
                }

                _database = database;

                _overrides = ItemDatabase.ReadOverrides(
                    database.SourceDirectory);

                Filter(selectedTypeId);

                _status.Text =
                    $"Загружено предметов: {database.Count}. " +
                    $"Предупреждений: {database.Warnings.Count}.";
            }
            catch (Exception exception)
            {
                _status.Text =
                    $"Ошибка загрузки: {exception.Message}";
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

            ItemDefinition[] result = _database.Items
                .Where(item =>
                    category == "ALL ITEMS" ||
                    item.Category == category)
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
                        StringComparison.Ordinal))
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
                $"Найдено: {result.Length} из {_database.Count}";
        }

        private void ShowSelected()
        {
            ClearIcon();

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

                return;
            }

            _title.Text = item.Name;

            _identity.Text =
                $"TypeID: {item.TypeId}\n" +
                $"{item.Category} / Category ID: {item.CategoryId}\n" +
                $"Script: {item.ScriptName}";

            _description.Text =
                string.IsNullOrWhiteSpace(item.Description)
                    ? "Описание отсутствует."
                    : item.Description;

            _details.Text = BuildDetails(item);

            _resources.Text =
                $"Icon: {item.IconPath}\n\n" +
                $"Model: {item.ModelPath}\n\n" +
                $"Floor Model: {item.FloorModelPath}\n\n" +
                $"Models:\n{string.Join("\n", item.ModelNames)}";

            _overrides.TryGetValue(
                item.TypeId,
                out ItemOverride? itemOverride);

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
        }

        private static string BuildDetails(
            ItemDefinition item)
        {
            var text = new StringBuilder();

            AddValue(text, "Weight (kg)", item.Weight);
            AddValue(text, "Cost", item.Cost);
            AddValue(text, "Max Condition", item.MaxCondition);
            AddValue(text, "Max Stack", item.MaxStack);
            AddValue(text, "Stackable", item.IsStackable);
            AddValue(text, "Drop On Death", item.DropOnDeath);
            AddValue(text, "SO DropPercent", item.OriginalDropPercent);
            AddValue(text, "Repair Difficulty", item.RepairDifficulty);
            AddValue(text, "Old Item", item.IsOldItem);

            switch (item.Class)
            {
                case ItemClass.Weapon:
                    AddValue(text, "Gun Type", item.GunType);
                    AddValue(text, "Weapon Slot", item.WeaponSlot);
                    AddValue(text, "Rate Of Fire (SO)", item.RateOfFire);
                    AddValue(text, "Spread", item.Spread);
                    AddValue(text, "Penetration", item.Penetration);
                    break;

                case ItemClass.Cloth:
                    AddValue(text, "Slot Type",
                        item.GetProperty("SlotType"));

                    AddValue(text, "Defence", item.Defence);

                    AddValue(text, "Equip Effect",
                        item.EquipEffect);

                    AddValue(text, "Gadget Slots",
                        item.ReadInt("GadjetSlots"));

                    break;

                case ItemClass.Buff:
                    AddValue(text, "Can Use", item.CanUse);
                    AddValue(text, "Package Size", item.PackageSize);
                    AddValue(text, "Initial Uses", item.InitialUses);
                    AddValue(text, "Use Time (sec)", item.UseTime);
                    AddValue(text, "Effect", item.Effect);
                    AddValue(text, "Sub Effects", item.SubEffects);
                    break;

                case ItemClass.Ammo:
                case ItemClass.Explosion:
                    AddValue(text, "Damage Main", item.DamageMain);

                    AddValue(text, "Damage Additional",
                        item.DamageAdditional);

                    AddValue(text, "Penetration", item.Penetration);
                    break;

                default:
                    AddValue(text, "Can Use", item.CanUse);
                    AddValue(text, "Effect", item.Effect);
                    AddValue(text, "Equip Effect", item.EquipEffect);
                    break;
            }

            return text.ToString().TrimEnd();
        }

        private static void AddValue(
            StringBuilder text,
            string name,
            object? value)
        {
            if (value != null)
            {
                text.AppendLine($"{name}: {value}");
            }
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
                _status.Text = "Некорректный размер стака.";

                return;
            }

            string name = _name.Text?.Trim() ?? "";

            string description =
                _descriptionOverride.Text?.Trim() ?? "";

            var itemOverride = new ItemOverride
            {
                Name = name.Length > 0
                    ? name
                    : null,

                Description = description.Length > 0
                    ? description
                    : null,

                MaxStack = (int)stack,

                DropOnDeath = _dropOnDeath.IsChecked == true
            };

            try
            {
                ItemDatabase.SaveOverride(
                    _database.SourceDirectory,
                    item.TypeId,
                    itemOverride);
            }
            catch (Exception exception)
            {
                _status.Text =
                    $"Ошибка сохранения: {exception.Message}";

                return;
            }

            await ReloadAsync(item.TypeId);

            if (!_closed)
            {
                _status.Text =
                    $"Предмет {item.TypeId} сохранён. " +
                    "Для применения в игровых системах " +
                    "перезапустите приложение. " +
                    _status.Text;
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
