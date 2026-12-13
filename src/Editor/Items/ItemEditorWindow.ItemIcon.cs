using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Runtime.UI.Items;
using ZoneReborn.World.Items;

namespace Editor.Items;

public sealed partial class ItemEditorWindow
{
    private async Task RenderSelectedItemIconAsync()
    {
        if (_busy ||
            !IsV2Mode ||
            _database == null)
        {
            return;
        }

        if (_items.SelectedItem is not ItemDefinition item)
        {
            _status.Text =
                "Выберите предмет для рендера иконки.";

            return;
        }

        string modelPath =
            item.ResolveWorldModel(_assets);

        if (string.IsNullOrWhiteSpace(modelPath))
        {
            _status.Text =
                "У предмета отсутствует игровая 3D-модель.";

            return;
        }

        CatalogV2Grid? grid =
            _database.GetV2Grid(item.TypeId);

        var resolution =
            ItemIconRenderer.GetResolution(grid);

        SetBusy(true);

        try
        {
            _status.Text =
                $"Рендер иконки TypeID {item.TypeId}...";

            ItemIconFrame frame = await Task.Run(() =>
                ItemIconRenderer.Render(
                    _assets,
                    modelPath,
                    resolution.Width,
                    resolution.Height));

            if (_closed)
            {
                return;
            }

            using WriteableBitmap bitmap =
                CreateItemIconBitmap(frame);

            bool export = await ShowRenderedIconAsync(
                item,
                frame,
                bitmap,
                grid);

            if (!export || _closed)
            {
                _status.Text =
                    $"Рендер предмета {item.TypeId} завершён.";

                return;
            }

            bool saved = await ExportItemIconAsync(
                item,
                bitmap);

            if (!_closed)
            {
                _status.Text = saved
                    ? $"PNG-иконка {item.TypeId} экспортирована."
                    : "Экспорт отменён.";
            }
        }
        catch (Exception exception)
        {
            if (!_closed)
            {
                _status.Text =
                    $"Ошибка рендера иконки: {exception.Message}";
            }
        }
        finally
        {
            if (!_closed)
            {
                SetBusy(false);
            }
        }
    }

    private async Task<bool> ShowRenderedIconAsync(
        ItemDefinition item,
        ItemIconFrame frame,
        WriteableBitmap bitmap,
        CatalogV2Grid? grid)
    {
        var image = new Image
        {
            Source = bitmap,

            Stretch = Stretch.Uniform,

            MaxWidth = 540,
            MaxHeight = 340,

            HorizontalAlignment =
                HorizontalAlignment.Center,

            VerticalAlignment =
                VerticalAlignment.Center
        };

        var background = new Border
        {
            Background = new SolidColorBrush(
                Color.Parse("#30363A")),

            BorderBrush = new SolidColorBrush(
                Color.Parse("#50585D")),

            BorderThickness = new Thickness(1),

            Padding = new Thickness(12),

            MinHeight = 220,

            Child = image
        };

        var panel = new StackPanel
        {
            Spacing = 10
        };

        panel.Children.Add(Text(item.Name));

        panel.Children.Add(Text(
            $"TypeID: {item.TypeId}"));

        panel.Children.Add(Text(
            $"Model: {frame.ModelPath}"));

        panel.Children.Add(Text(
            grid == null
                ? "Размер Grid ещё не назначен."
                : $"Grid: {grid.Width} × {grid.Height}"));

        panel.Children.Add(Text(
            $"Resolution: {frame.Width} × {frame.Height} px"));

        panel.Children.Add(background);

        var lightBackground = new CheckBox
        {
            Content = "Светлый фон предпросмотра"
        };

        lightBackground.IsCheckedChanged += (_, _) =>
        {
            background.Background =
                new SolidColorBrush(
                    Color.Parse(
                        lightBackground.IsChecked == true
                            ? "#C8CCCE"
                            : "#30363A"));
        };

        panel.Children.Add(lightBackground);

        if (frame.Warnings.Count > 0)
        {
            var warnings = new TextBlock
            {
                Text =
                    string.Join(
                        "\n",
                        frame.Warnings.Take(20)),

                TextWrapping =
                    TextWrapping.Wrap,

                Foreground =
                    new SolidColorBrush(
                        Color.Parse("#D1A76A"))
            };

            panel.Children.Add(new Expander
            {
                Header =
                    $"Предупреждения ({frame.Warnings.Count})",

                Content = warnings,

                IsExpanded = true
            });
        }

        panel.Children.Add(Text(
            "Изображение имеет прозрачный фон. " +
            "Экспорт не заменяет исходную DDS-иконку " +
            "и не изменяет определение предмета."));

        return await ShowCatalogDialogAsync(
            "Item Icon Renderer",
            panel,
            "Экспорт PNG",
            () => { });
    }

    private async Task<bool> ExportItemIconAsync(
        ItemDefinition item,
        WriteableBitmap bitmap)
    {
        IStorageFile? file =
            await StorageProvider.SaveFilePickerAsync(
                new FilePickerSaveOptions
                {
                    Title =
                        "Сохранить тестовую иконку",

                    SuggestedFileName =
                        $"item_{item.TypeId}.png",

                    DefaultExtension = "png",

                    FileTypeChoices =
                    [
                        new FilePickerFileType(
                            "PNG Image")
                        {
                            Patterns = ["*.png"]
                        }
                    ]
                });

        if (file == null)
        {
            return false;
        }

        await using Stream stream =
            await file.OpenWriteAsync();

        if (stream.CanSeek)
        {
            stream.Position = 0;
            stream.SetLength(0);
        }

        bitmap.Save(stream);

        await stream.FlushAsync();

        return true;
    }

    private static WriteableBitmap CreateItemIconBitmap(
        ItemIconFrame frame)
    {
        if (frame.Pixels.Length !=
            checked(frame.Stride * frame.Height))
        {
            throw new InvalidDataException(
                "Invalid item icon pixel buffer.");
        }

        var bitmap = new WriteableBitmap(
            new PixelSize(
                frame.Width,
                frame.Height),

            new Vector(96, 96),

            PixelFormat.Rgba8888,

            AlphaFormat.Unpremul);

        try
        {
            using var framebuffer =
                bitmap.Lock();

            if (framebuffer.RowBytes < frame.Stride)
            {
                throw new InvalidDataException(
                    "Invalid bitmap row pitch.");
            }

            for (int y = 0; y < frame.Height; y++)
            {
                Marshal.Copy(
                    frame.Pixels,
                    y * frame.Stride,

                    IntPtr.Add(
                        framebuffer.Address,
                        y * framebuffer.RowBytes),

                    frame.Stride);
            }

            return bitmap;
        }
        catch
        {
            bitmap.Dispose();

            throw;
        }
    }
}
