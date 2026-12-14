using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ZoneReborn.World.Items;

namespace Editor.Items;

public sealed partial class ItemEditorWindow
{
    private Func<CatalogV2GridEdit?>? _readV2GridEdit;

    private Control BuildV2GridEditor(ItemDefinition item)
    {
        ItemDatabase database = _database
            ?? throw new InvalidOperationException(
                "Catalog is not loaded.");

        CatalogV2Grid? original =
            database.GetV2Grid(item.TypeId);

        bool editable =
            database.CanEditV2Grid(item.TypeId);

        V2IconControls? iconControls = null;

        var assigned = new CheckBox
        {
            Content = "Размер назначен",
            IsChecked = original != null,
            IsEnabled = editable
        };

        var width = new NumericUpDown
        {
            Minimum = 1,
            Maximum = CatalogV2GridRules.MaximumDimension,
            Increment = 1,
            FormatString = "0",
            Value = original?.Width ?? 1,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        var height = new NumericUpDown
        {
            Minimum = 1,
            Maximum = CatalogV2GridRules.MaximumDimension,
            Increment = 1,
            FormatString = "0",
            Value = original?.Height ?? 1,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        var canRotate = new CheckBox
        {
            Content = "Разрешить поворот на 90°",
            IsChecked = original?.CanRotate ?? true
        };

        var rotatePreview = new Button
        {
            Content = "Повернуть предпросмотр"
        };

        var preview = new StackPanel
        {
            MinHeight = 280,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        var previewBorder = new Border
        {
            Padding = new Thickness(16),
            Background = new SolidColorBrush(
                Color.Parse("#151A1E")),
            Child = preview
        };

        var summary = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap
        };

        bool rotated = false;

        CatalogV2Grid ReadDimensions()
        {
            if (width.Value is not decimal w ||
                height.Value is not decimal h ||
                w != decimal.Truncate(w) ||
                h != decimal.Truncate(h) ||
                w < 1 ||
                h < 1 ||
                w > CatalogV2GridRules.MaximumDimension ||
                h > CatalogV2GridRules.MaximumDimension)
            {
                throw new InvalidDataException(
                    "Размер предмета должен быть " +
                    "положительным целым числом.");
            }

            var grid = new CatalogV2Grid(
                (int)w,
                (int)h,
                canRotate.IsChecked == true);

            CatalogV2GridRules.Validate(grid);

            return grid;
        }

        void RefreshPreview()
        {
            bool hasGrid = assigned.IsChecked == true;

            width.IsEnabled = editable && hasGrid;
            height.IsEnabled = editable && hasGrid;
            canRotate.IsEnabled = editable && hasGrid;

            rotatePreview.IsEnabled =
                editable &&
                hasGrid &&
                canRotate.IsChecked == true;

            preview.Children.Clear();

            if (!hasGrid)
            {
                summary.Text = editable
                    ? "Размер ещё не назначен."
                    : "Клеточный размер для этой записи недоступен.";

                preview.Children.Add(
                    Text("Размер не назначен"));

                return;
            }

            try
            {
                CatalogV2Grid grid = ReadDimensions();

                bool showRotated =
                    rotated && grid.CanRotate;

                CatalogV2Grid shown = showRotated
                    ? CatalogV2GridRules.Rotate(grid)
                    : grid;

                double cellSize = Math.Min(
                    96.0,
                    Math.Min(
                        768.0 / shown.Width,
                        432.0 / shown.Height));

                var cells = new Grid
                {
                    Width = shown.Width * cellSize,
                    Height = shown.Height * cellSize,

                    ClipToBounds = true,

                    Background = new SolidColorBrush(
                        Color.Parse("#354036")),

                    ColumnDefinitions = new ColumnDefinitions(
                        string.Join(
                            ",",
                            Enumerable.Repeat("*", shown.Width))),

                    RowDefinitions = new RowDefinitions(
                        string.Join(
                            ",",
                            Enumerable.Repeat("*", shown.Height)))
                };

                iconControls?.AttachPreview(
                    cells,
                    showRotated);

                var outline = new SolidColorBrush(
                    Color.Parse("#807F9078"));

                for (int y = 0; y < shown.Height; y++)
                {
                    for (int x = 0; x < shown.Width; x++)
                    {
                        var cell = new Border
                        {
                            BorderBrush = outline,

                            BorderThickness = new Thickness(0.5),

                            IsHitTestVisible = false
                        };

                        Grid.SetColumn(cell, x);
                        Grid.SetRow(cell, y);

                        cells.Children.Add(cell);
                    }
                }

                preview.Children.Add(cells);

                summary.Text =
                    $"Размер: {grid.Width} × {grid.Height}\n" +
                    $"Занимает клеток: " +
                    $"{CatalogV2GridRules.GetArea(grid)}\n" +
                    $"Предпросмотр: {shown.Width} × {shown.Height}\n" +
                    $"Разрешение PNG: {grid.Width * 128} × " +
                    $"{grid.Height * 128} px\n" +
                    $"Поворот: {(grid.CanRotate ? "Да" : "Нет")}";
            }
            catch (InvalidDataException exception)
            {
                summary.Text = exception.Message;
            }
        }

        void DimensionsChanged()
        {
            iconControls?.Invalidate();

            RefreshPreview();
        }

        assigned.IsCheckedChanged += (_, _) =>
        {
            rotated = false;
            DimensionsChanged();
        };

        width.ValueChanged += (_, _) =>
            DimensionsChanged();

        height.ValueChanged += (_, _) =>
            DimensionsChanged();

        canRotate.IsCheckedChanged += (_, _) =>
        {
            rotated = false;
            RefreshPreview();
        };

        rotatePreview.Click += (_, _) =>
        {
            if (canRotate.IsChecked != true)
            {
                return;
            }

            rotated = !rotated;

            RefreshPreview();
        };

        _readV2GridEdit = () =>
        {
            if (!editable)
            {
                return null;
            }

            CatalogV2Grid? value =
                assigned.IsChecked == true
                    ? ReadDimensions()
                    : null;

            return value == original
                ? null
                : new CatalogV2GridEdit(value);
        };

        var dimensions = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,*")
        };

        var widthPanel = new StackPanel
        {
            Spacing = 4,
            Margin = new Thickness(0, 0, 4, 0)
        };

        widthPanel.Children.Add(Text("Grid Width"));
        widthPanel.Children.Add(width);

        var heightPanel = new StackPanel
        {
            Spacing = 4,
            Margin = new Thickness(4, 0, 0, 0)
        };

        heightPanel.Children.Add(Text("Grid Height"));
        heightPanel.Children.Add(height);

        dimensions.Children.Add(widthPanel);

        Grid.SetColumn(heightPanel, 1);

        dimensions.Children.Add(heightPanel);

        iconControls = BuildV2IconGenerator(
            item,

            () => assigned.IsChecked == true
                ? ReadDimensions()
                : null,

            RefreshPreview,

            previewBorder,

            () => preview.Children
                .OfType<Grid>()
                .FirstOrDefault(),

            () => rotated && canRotate.IsChecked == true);

        _renderV2Icon = iconControls.Render;

        var panel = new StackPanel
        {
            Spacing = 8,
            Margin = new Thickness(4, 8, 4, 8)
        };

        panel.Children.Add(assigned);
        panel.Children.Add(dimensions);
        panel.Children.Add(canRotate);

        panel.Children.Add(iconControls.Panel);

        panel.Children.Add(Header("ICON GRID PREVIEW"));
        panel.Children.Add(previewBorder);
        panel.Children.Add(rotatePreview);
        panel.Children.Add(summary);

        RefreshPreview();

        return new Expander
        {
            Header = "INVENTORY GRID / РАЗМЕР ПРЕДМЕТА",
            Content = panel,
            IsExpanded = true,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
    }

    private CatalogV2GridEdit? ReadV2GridEdit()
    {
        return UsesV2Catalog
            ? _readV2GridEdit?.Invoke()
            : null;
    }
}
