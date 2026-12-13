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
    private Func<Task>? _renderV2Icon;
    private Action? _disposeV2Icon;

    private sealed record V2IconControls(
        Control Panel,
        Action<Grid, bool> AttachPreview,
        Action Invalidate,
        Func<Task> Render);

    private Task RenderSelectedItemIconAsync()
    {
        if (_busy || !IsV2Mode)
        {
            return Task.CompletedTask;
        }

        if (_renderV2Icon == null)
        {
            _status.Text = "Выберите предмет для рендера иконки.";
            return Task.CompletedTask;
        }

        return _renderV2Icon();
    }

    private V2IconControls BuildV2IconGenerator(
        ItemDefinition item,
        Func<CatalogV2Grid?> readGrid,
        Action refreshPreview)
    {
        ItemIconFrame? frame = null;
        WriteableBitmap? bitmap = null;
        WriteableBitmap? rotatedBitmap = null;
        CancellationTokenSource? pending = null;

        bool disposed = false;
        bool resetting = false;

        var rotationX = CreateIconNumber(-180, 180, 0, 5);
        var rotationY = CreateIconNumber(-180, 180, 0, 5);
        var rotationZ = CreateIconNumber(-180, 180, 0, 5);

        var scale = CreateIconNumber(0.25m, 2m, 1m, 0.05m);
        var offsetX = CreateIconNumber(-0.5m, 0.5m, 0m, 0.025m);
        var offsetY = CreateIconNumber(-0.5m, 0.5m, 0m, 0.025m);

        var exposure = CreateIconNumber(0.25m, 2m, 1m, 0.05m);

        var render = new Button
        {
            Content = "Render Icon / Рендер иконки"
        };

        var save = new Button
        {
            Content = "Save Icon / Сохранить PNG",
            IsEnabled = false
        };

        var reset = new Button
        {
            Content = "Reset Camera / Сброс"
        };

        var status = new TextBlock
        {
            Text = "Назначьте размер и выполните рендер.",
            TextWrapping = TextWrapping.Wrap
        };

        var warnings = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Foreground = new SolidColorBrush(
                Color.Parse("#D1A76A")),
            IsVisible = false
        };

        var settingsPanel = new WrapPanel
        {
            Orientation = Orientation.Horizontal
        };

        AddSetting("Rotation X", rotationX);
        AddSetting("Rotation Y", rotationY);
        AddSetting("Rotation Z", rotationZ);
        AddSetting("Scale", scale);
        AddSetting("Offset X", offsetX);
        AddSetting("Offset Y", offsetY);
        AddSetting("Exposure", exposure);

        var buttons = new WrapPanel
        {
            Orientation = Orientation.Horizontal
        };

        foreach (Button button in new[] { render, save, reset })
        {
            button.Margin = new Thickness(0, 0, 6, 4);
            buttons.Children.Add(button);
        }

        var panel = new StackPanel
        {
            Spacing = 8,
            Margin = new Thickness(0, 8, 0, 4)
        };

        panel.Children.Add(new Separator());
        panel.Children.Add(Header("ITEM ICON GENERATOR"));
        panel.Children.Add(settingsPanel);
        panel.Children.Add(buttons);
        panel.Children.Add(status);
        panel.Children.Add(warnings);

        foreach (NumericUpDown input in new[]
                 {
                     rotationX,
                     rotationY,
                     rotationZ,
                     scale,
                     offsetX,
                     offsetY,
                     exposure
                 })
        {
            input.ValueChanged += (_, _) =>
            {
                if (!resetting)
                {
                    Invalidate();
                }
            };
        }

        render.Click += async (_, _) =>
            await RenderAsync();

        save.Click += async (_, _) =>
            await SaveAsync();

        reset.Click += (_, _) =>
        {
            resetting = true;

            try
            {
                rotationX.Value = 0;
                rotationY.Value = 0;
                rotationZ.Value = 0;

                scale.Value = 1;
                offsetX.Value = 0;
                offsetY.Value = 0;
                exposure.Value = 1;
            }
            finally
            {
                resetting = false;
            }

            Invalidate();
        };

        _disposeV2Icon = DisposePreview;

        return new V2IconControls(
            panel,
            AttachPreview,
            Invalidate,
            RenderAsync);

        void AddSetting(
            string title,
            NumericUpDown input)
        {
            var field = new StackPanel
            {
                Width = 130,
                Spacing = 4,
                Margin = new Thickness(0, 0, 8, 8)
            };

            field.Children.Add(Text(title));
            field.Children.Add(input);

            settingsPanel.Children.Add(field);
        }

        ItemIconSettings ReadSettings()
        {
            var settings = new ItemIconSettings(
                ReadNumber(rotationX),
                ReadNumber(rotationY),
                ReadNumber(rotationZ),
                ReadNumber(scale),
                ReadNumber(offsetX),
                ReadNumber(offsetY),
                ReadNumber(exposure));

            settings.Validate();

            return settings;
        }

        void ClearFrame(bool refresh)
        {
            WriteableBitmap? previous = bitmap;
            WriteableBitmap? previousRotated = rotatedBitmap;

            bitmap = null;
            rotatedBitmap = null;
            frame = null;

            save.IsEnabled = false;

            try
            {
                if (refresh && !disposed)
                {
                    refreshPreview();
                }
            }
            finally
            {
                previous?.Dispose();
                previousRotated?.Dispose();
            }
        }

        void Invalidate()
        {
            if (disposed)
            {
                return;
            }

            ClearFrame(true);

            warnings.Text = "";
            warnings.IsVisible = false;

            status.Text =
                "Настройки изменены. Выполните Render Icon.";
        }

        void DisposePreview()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;

            pending?.Cancel();

            ClearFrame(false);
        }

        void AttachPreview(
            Grid cells,
            bool rotated)
        {
            if (disposed || frame == null || bitmap == null)
            {
                return;
            }

            WriteableBitmap source = bitmap;

            if (rotated)
            {
                rotatedBitmap ??= CreateItemIconBitmap(
                    RotateItemIconFrame(frame));

                source = rotatedBitmap;
            }

            var image = new Image
            {
                Source = source,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
                IsHitTestVisible = false
            };

            Grid.SetColumn(image, 0);
            Grid.SetRow(image, 0);

            Grid.SetColumnSpan(
                image,
                cells.ColumnDefinitions.Count);

            Grid.SetRowSpan(
                image,
                cells.RowDefinitions.Count);

            cells.Children.Add(image);
        }

        async Task RenderAsync()
        {
            if (_busy ||
                _closed ||
                disposed ||
                !ReferenceEquals(_items.SelectedItem, item))
            {
                return;
            }

            CatalogV2Grid? grid;
            ItemIconSettings settings;
            string modelPath;
            (int Width, int Height) resolution;

            try
            {
                grid = readGrid();

                if (grid == null)
                {
                    throw new InvalidDataException(
                        "Сначала назначьте размер предмета.");
                }

                settings = ReadSettings();
                resolution = ItemIconRenderer.GetResolution(grid);

                modelPath = item.ResolveWorldModel(_assets);

                if (string.IsNullOrWhiteSpace(modelPath))
                {
                    throw new InvalidDataException(
                        "У предмета отсутствует игровая 3D-модель.");
                }
            }
            catch (Exception exception)
            {
                status.Text = exception.Message;
                return;
            }

            using var cancellation = new CancellationTokenSource();

            pending = cancellation;

            SetBusy(true);

            try
            {
                ClearFrame(true);

                warnings.Text = "";
                warnings.IsVisible = false;

                status.Text =
                    $"Рендер TypeID {item.TypeId}: " +
                    $"{resolution.Width} × {resolution.Height} px...";

                _status.Text = status.Text;

                ItemIconFrame result = await Task.Run(
                    () => ItemIconRenderer.Render(
                        _assets,
                        modelPath,
                        resolution.Width,
                        resolution.Height,
                        cancellation.Token,
                        settings),
                    cancellation.Token);

                if (_closed ||
                    disposed ||
                    cancellation.IsCancellationRequested)
                {
                    return;
                }

                bitmap = CreateItemIconBitmap(result);
                frame = result;

                refreshPreview();

                save.IsEnabled = true;

                status.Text =
                    $"Рендер завершён: {result.Width} × " +
                    $"{result.Height} px\n" +
                    $"Модель: {result.ModelPath}";

                if (result.Warnings.Count > 0)
                {
                    warnings.Text = string.Join(
                        "\n",
                        result.Warnings.Take(10));

                    warnings.IsVisible = true;
                }

                _status.Text =
                    $"Иконка TypeID {item.TypeId} готова.";
            }
            catch (OperationCanceledException)
            {
                if (!_closed && !disposed)
                {
                    status.Text = "Рендер отменён.";
                }
            }
            catch (Exception exception)
            {
                if (!_closed && !disposed)
                {
                    ClearFrame(true);

                    status.Text =
                        $"Ошибка рендера: {exception.Message}";

                    _status.Text = status.Text;
                }
            }
            finally
            {
                pending = null;

                if (!_closed)
                {
                    SetBusy(false);
                }
            }
        }

        async Task SaveAsync()
        {
            if (_busy || disposed || frame == null || _closed)
            {
                return;
            }

            ItemIconFrame exportFrame = frame;

            SetBusy(true);

            try
            {
                using WriteableBitmap exportBitmap =
                    CreateItemIconBitmap(exportFrame);

                string? path = await ExportItemIconAsync(
                    item,
                    exportBitmap);

                if (_closed || disposed)
                {
                    return;
                }

                status.Text = path == null
                    ? "Экспорт отменён."
                    : $"PNG сохранён:\n{path}";

                _status.Text = status.Text;
            }
            catch (Exception exception)
            {
                if (!_closed && !disposed)
                {
                    status.Text =
                        $"Ошибка сохранения PNG: {exception.Message}";

                    _status.Text = status.Text;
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
    }

    private static NumericUpDown CreateIconNumber(
        decimal minimum,
        decimal maximum,
        decimal value,
        decimal increment)
    {
        return new NumericUpDown
        {
            Minimum = minimum,
            Maximum = maximum,
            Value = value,
            Increment = increment,
            FormatString = "0.###",
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
    }

    private static float ReadNumber(NumericUpDown input)
    {
        if (input.Value is not decimal value)
        {
            throw new InvalidDataException(
                "Некорректное значение настройки иконки.");
        }

        return (float)value;
    }

    private async Task<string?> ExportItemIconAsync(
        ItemDefinition item,
        WriteableBitmap bitmap)
    {
        IStorageFile? file =
            await StorageProvider.SaveFilePickerAsync(
                new FilePickerSaveOptions
                {
                    Title = "Сохранить PNG-иконку",

                    SuggestedFileName =
                        $"item_{item.TypeId}.png",

                    DefaultExtension = "png",

                    FileTypeChoices =
                    [
                        new FilePickerFileType("PNG Image")
                        {
                            Patterns = ["*.png"]
                        }
                    ]
                });

        if (file == null || _closed)
        {
            return null;
        }

        string path = file.TryGetLocalPath()
            ?? throw new InvalidOperationException(
                "Не удалось получить путь сохранения PNG.");

        path = Path.GetFullPath(path);

        if (!Path.GetExtension(path).Equals(
                ".png",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                "Иконка должна иметь расширение .png.");
        }

        string directory = Path.GetDirectoryName(path)
            ?? throw new InvalidOperationException(
                "Не удалось определить папку сохранения.");

        string temporaryPath = Path.Combine(
            directory,
            $".item_{item.TypeId}_{Guid.NewGuid():N}.tmp");

        try
        {
            using (var stream = new FileStream(
                       temporaryPath,
                       FileMode.CreateNew,
                       FileAccess.Write,
                       FileShare.None))
            {
                bitmap.Save(stream);
                stream.Flush(true);
            }

            File.Move(
                temporaryPath,
                path,
                overwrite: true);

            return path;
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private static ItemIconFrame RotateItemIconFrame(
        ItemIconFrame source)
    {
        byte[] pixels = new byte[source.Pixels.Length];

        for (int y = 0; y < source.Height; y++)
        {
            for (int x = 0; x < source.Width; x++)
            {
                int sourceIndex =
                    (y * source.Width + x) * 4;

                int destinationIndex =
                    (x * source.Height +
                     source.Height - 1 - y) * 4;

                pixels[destinationIndex] =
                    source.Pixels[sourceIndex];

                pixels[destinationIndex + 1] =
                    source.Pixels[sourceIndex + 1];

                pixels[destinationIndex + 2] =
                    source.Pixels[sourceIndex + 2];

                pixels[destinationIndex + 3] =
                    source.Pixels[sourceIndex + 3];
            }
        }

        return new ItemIconFrame(
            source.Height,
            source.Width,
            pixels,
            source.ModelPath,
            source.Warnings);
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
            new PixelSize(frame.Width, frame.Height),
            new Vector(96, 96),
            PixelFormat.Rgba8888,
            AlphaFormat.Unpremul);

        try
        {
            using var framebuffer = bitmap.Lock();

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
