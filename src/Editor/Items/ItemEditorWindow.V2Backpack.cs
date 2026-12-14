using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ZoneReborn.World.Items;
using ZoneReborn.World.Items.Inventory;

namespace Editor.Items;

public sealed partial class ItemEditorWindow
{
    private Func<BackpackCapacity?>? _readV2BackpackCapacity;

    private Control BuildV2BackpackEditor(
        ItemDefinition item)
    {
        BackpackCapacity? original =
            item.BackpackCapacity;

        var configured = new CheckBox
        {
            Content = "Вместимость настроена",
            IsChecked = original != null
        };

        var additionalCells = new NumericUpDown
        {
            Minimum = 0,

            Maximum =
                BackpackCapacityRules.MaximumAdditionalCells,

            Increment = 1,
            FormatString = "0",

            Value =
                original?.AdditionalCells ?? 0,

            HorizontalAlignment =
                HorizontalAlignment.Stretch
        };

        var carryWeight = new NumericUpDown
        {
            Minimum = 0,

            Maximum = (decimal)
                BackpackCapacityRules.MaximumCarryWeightBonusKg,

            Increment = 0.5m,
            FormatString = "0.##",

            Value = original == null
                ? 0m
                : (decimal)original.CarryWeightBonusKg,

            HorizontalAlignment =
                HorizontalAlignment.Stretch
        };

        var originalValues = new TextBlock
        {
            Text =
                "Исходные параметры SO:\n" +
                $"Дополнительные слоты: " +
                $"{item.AdditionalInventorySlots}\n" +
                $"Бонус веса: " +
                $"{item.CarryWeightBonus:0.##} кг",

            Foreground = new SolidColorBrush(
                Color.Parse("#A1A7AC")),

            TextWrapping = TextWrapping.Wrap
        };

        var preview = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,

            FontWeight = FontWeight.Medium
        };

        BackpackCapacity ReadCapacity()
        {
            if (additionalCells.Value is not decimal cells ||
                cells != decimal.Truncate(cells) ||
                cells < 0 ||
                cells >
                    BackpackCapacityRules.MaximumAdditionalCells)
            {
                throw new InvalidDataException(
                    "Количество дополнительных клеток " +
                    "должно быть целым неотрицательным числом.");
            }

            if (carryWeight.Value is not decimal weight ||
                weight < 0 ||
                weight > (decimal)
                    BackpackCapacityRules.MaximumCarryWeightBonusKg)
            {
                throw new InvalidDataException(
                    "Некорректный бонус переносимого веса.");
            }

            var capacity = new BackpackCapacity
            {
                AdditionalCells = (int)cells,

                CarryWeightBonusKg = (double)weight
            };

            BackpackCapacityRules.Validate(
                item,
                capacity);

            return capacity;
        }

        void RefreshPreview()
        {
            bool enabled =
                configured.IsChecked == true;

            additionalCells.IsEnabled = enabled;
            carryWeight.IsEnabled = enabled;

            if (!enabled)
            {
                preview.Text =
                    "Вместимость для Jigsaw Inventory " +
                    "ещё не настроена.";

                return;
            }

            try
            {
                BackpackCapacity capacity =
                    ReadCapacity();

                preview.Text =
                    "При экипировке:\n" +
                    $"+{capacity.AdditionalCells} клеток\n" +
                    $"+{capacity.CarryWeightBonusKg:0.##} кг\n\n" +
                    "В обычном инвентаре:\n" +
                    "Бонус вместимости отсутствует.";
            }
            catch (InvalidDataException exception)
            {
                preview.Text = exception.Message;
            }
        }

        configured.IsCheckedChanged += (_, _) =>
            RefreshPreview();

        additionalCells.ValueChanged += (_, _) =>
            RefreshPreview();

        carryWeight.ValueChanged += (_, _) =>
            RefreshPreview();

        _readV2BackpackCapacity = () =>
        {
            return configured.IsChecked == true
                ? ReadCapacity()
                : null;
        };

        var previewBorder = new Border
        {
            Background = new SolidColorBrush(
                Color.Parse("#202820")),

            BorderBrush = new SolidColorBrush(
                Color.Parse("#485747")),

            BorderThickness = new Thickness(1),

            Padding = new Thickness(10),

            Child = preview
        };

        var panel = new StackPanel
        {
            Spacing = 8,

            Margin = new Thickness(4, 8, 4, 8)
        };

        panel.Children.Add(configured);

        panel.Children.Add(
            Text("Дополнительные клетки"));

        panel.Children.Add(additionalCells);

        panel.Children.Add(
            Text("Дополнительный переносимый вес, кг"));

        panel.Children.Add(carryWeight);

        panel.Children.Add(previewBorder);

        panel.Children.Add(originalValues);

        panel.Children.Add(Text(
            "Размер снятого рюкзака настраивается " +
            "в разделе Inventory Grid. " +
            "Собственный вес предмета задаётся " +
            "в его обычных характеристиках."));

        RefreshPreview();

        return new Expander
        {
            Header = "BACKPACK CAPACITY / ВМЕСТИМОСТЬ",

            Content = panel,

            IsExpanded = true,

            HorizontalAlignment =
                HorizontalAlignment.Stretch
        };
    }

    private BackpackCapacity? ReadV2BackpackCapacity(
        ItemOverride previous)
    {
        if (!UsesV2Catalog ||
            _readV2BackpackCapacity == null)
        {
            return previous.BackpackCapacity;
        }

        return _readV2BackpackCapacity();
    }
}
