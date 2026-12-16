using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ZoneReborn.World.Items;

namespace Editor.Items
{
    public sealed partial class ItemEditorWindow
    {
        private readonly StackPanel _propertyPanel = new()
        {
            Spacing = 6
        };

        private readonly Dictionary<
            string,
            (ItemPropertyField Field, TextBox Input)> _propertyInputs =
                new(StringComparer.Ordinal);

        private readonly CheckBox _enabled = new()
        {
            Content = "Предмет включён"
        };

        private readonly Button _createItem = new()
        {
            Content = "Создать",
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        private readonly Button _copyItem = new()
        {
            Content = "Копировать",
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        private Control BuildCatalogToolbar()
        {
            var toolbar = new Grid
            {
                ColumnDefinitions =
                    new ColumnDefinitions("*,*"),

                Margin = new Thickness(0, 0, 0, 8)
            };

            _createItem.Margin =
                new Thickness(0, 0, 4, 0);

            _copyItem.Margin =
                new Thickness(4, 0, 0, 0);

            toolbar.Children.Add(_createItem);

            Grid.SetColumn(_copyItem, 1);

            toolbar.Children.Add(_copyItem);

            _createItem.Click += async (_, _) =>
            {
                await CreateItemAsync(false);
            };

            _copyItem.Click += async (_, _) =>
            {
                await CreateItemAsync(true);
            };

            var controls = new StackPanel { Spacing = 5 };
            controls.Children.Add(toolbar);
            controls.Children.Add(BuildCatalogActions());
            return controls;
        }

        private void BuildPropertyEditor(
            ItemDefinition item)
        {
            _propertyPanel.Children.Clear();
            _propertyInputs.Clear();

            _readV2GridEdit = null;
            _readV2BackpackCapacity = null;

            if (UsesV2Catalog)
            {
                _propertyPanel.Children.Add(
                    BuildV2GridEditor(item));

                if (item.IsBackpack)
                {
                    _propertyPanel.Children.Add(
                        BuildV2BackpackEditor(item));
                }
            }

            string? currentGroup = null;

            StackPanel target = _propertyPanel;

            foreach (ItemPropertyField field in
                     GetOrderedV2PropertyFields(item))
            {
                if (UsesV2Catalog)
                {
                    string group = GetV2PropertyGroup(field);

                    if (group != currentGroup)
                    {
                        currentGroup = group;

                        target = new StackPanel
                        {
                            Spacing = 6,

                            Margin =
                                new Thickness(4, 8, 4, 8)
                        };

                        var section = new Expander
                        {
                            Header =
                                V2PropertyGroupNames[group],

                            Content = target,

                            IsExpanded = group != "source",

                            HorizontalAlignment =
                                HorizontalAlignment.Stretch,

                            Margin =
                                new Thickness(0, 4, 0, 4)
                        };

                        _propertyPanel.Children.Add(section);
                    }
                }

                var row = new Grid
                {
                    ColumnDefinitions =
                        new ColumnDefinitions("*,220")
                };

                var label = new TextBlock
                {
                    Text = field.Label,

                    TextWrapping = TextWrapping.Wrap,

                    VerticalAlignment =
                        VerticalAlignment.Center,

                    Margin =
                        new Thickness(0, 0, 10, 0),

                    FontSize = 12
                };

                var input = new TextBox
                {
                    Text = field.Value,

                    PlaceholderText = "Не задано",

                    HorizontalAlignment =
                        HorizontalAlignment.Stretch
                };

                if (UsesV2Catalog &&
                    field.Path is
                        ("TypeID" or
                         "Category" or
                         "GameplayCategory"))
                {
                    input.IsReadOnly = true;
                }

                ToolTip.SetTip(
                    input,
                    $"{field.Path}\nТип: {field.ValueType}");

                row.Children.Add(label);

                Grid.SetColumn(input, 1);

                row.Children.Add(input);

                _propertyInputs.Add(
                    field.Path,
                    (field, input));

                if (field.Path == "IconName")
                {
                    input.TextChanged += (_, _) =>
                    {
                        if (ReferenceEquals(_items.SelectedItem, item) && !_closed)
                            RefreshItemIcon(input.Text?.Trim() ?? "", item.IconPath);
                    };
                }

                target.Children.Add(row);
            }
        }

        private Dictionary<string, string> ReadPropertyChanges(
            ItemOverride? previous)
        {
            var result = previous?.Properties == null
                ? new Dictionary<string, string>(
                    StringComparer.Ordinal)
                : new Dictionary<string, string>(
                    previous.Properties,
                    StringComparer.Ordinal);

            foreach (var pair in _propertyInputs)
            {
                ItemPropertyField field = pair.Value.Field;

                string current =
                    pair.Value.Input.Text?.Trim() ?? "";

                if (string.Equals(
                        current,
                        field.Value.Trim(),
                        StringComparison.Ordinal))
                {
                    continue;
                }

                if (current.Length == 0 &&
                    field.ValueType != "Text")
                {
                    throw new InvalidDataException(
                        $"Введите значение: {field.Label}");
                }

                result[field.Path] = current;
            }

            return result;
        }

        private async Task CreateItemAsync(bool copy)
        {
            if (_busy || _database == null)
            {
                return;
            }

            if (UsesV2Catalog)
            {
                await CreateV2ItemAsync(copy);

                return;
            }

            ItemDefinition? selected =
                _items.SelectedItem as ItemDefinition;

            ItemClass itemClass;

            if (copy)
            {
                if (selected == null)
                {
                    _status.Text =
                        "Выберите предмет для копирования.";

                    return;
                }

                itemClass = selected.Class;
            }
            else if (Enum.TryParse(
                         _category.SelectedItem as string,
                         true,
                         out ItemClass category))
            {
                itemClass = category;
            }
            else if (selected != null)
            {
                itemClass = selected.Class;
            }
            else
            {
                _status.Text =
                    "Выберите категорию нового предмета.";

                return;
            }

            ItemDefinition? template = null;

            if (copy)
            {
                template = selected;

                if (template == null ||
                    template.Class != itemClass)
                {
                    _status.Text =
                        "Выберите предмет-шаблон нужной категории.";

                    return;
                }
            }

            try
            {
                int typeId = _database.CreateCustom(
                    itemClass,
                    template,
                    copy);

                _category.SelectedItem =
                    itemClass.ToString().ToUpperInvariant();

                _search.Text = "";

                bool loaded = await ReloadAsync(typeId);

                if (!_closed && loaded)
                {
                    _status.Text =
                        $"Создан предмет {typeId}. " +
                        "Настройте характеристики и включите его.";
                }
            }
            catch (Exception exception)
            {
                _status.Text =
                    $"Ошибка создания: {exception.Message}";
            }
        }

        private void UpdateCatalogControls()
        {
            ItemDefinition? selected =
                _items.SelectedItem as ItemDefinition;

            _createItem.IsEnabled =
                !_busy &&
                _database != null;

            _copyItem.IsEnabled =
                !_busy &&
                _database != null &&
                selected != null &&
                !selected.IsProtected;

            _enabled.IsEnabled =
                !_busy &&
                selected != null &&
                !selected.IsProtected;

            _propertyPanel.IsEnabled =
                !_busy &&
                selected != null;

            _pickIcon.IsEnabled = _propertyPanel.IsEnabled;

            _importItemModel.IsEnabled =
                !_busy &&
                selected is { IsProtected: false };
        }
    }
}
