using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Threading;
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
    private static readonly SemaphoreSlim IconRenderGate = new(1, 1);
    private Func<CatalogV2IconSettings?>? _readV2IconSettings;
    private Action<string>? _setV2IconModel;

    private async Task AssignIconAsync(ItemDefinition item, ItemIconFrame? rendered = null)
    {
        if (_busy || _closed || !ReferenceEquals(_items.SelectedItem, item) ||
            !_propertyInputs.TryGetValue("IconName", out var binding))
            return;

        SetBusy(true);
        try
        {
            string relative;
            if (rendered != null)
            {
                relative = await Task.Run(() => ItemIconImporter.FromRgba(
                    _assets, item, rendered.Width, rendered.Height, rendered.Pixels));
            }
            else
            {
                var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                {
                    Title = "Выберите иконку предмета",
                    AllowMultiple = false,
                    FileTypeFilter = [new FilePickerFileType("PNG / DDS") { Patterns = ["*.png", "*.dds"] }]
                });
                if (_closed || files.Count == 0) return;
                string path = files[0].TryGetLocalPath()
                    ?? throw new InvalidDataException("Выберите локальный файл.");
                relative = await Task.Run(() => ItemIconImporter.FromFile(_assets, item, path));
            }

            if (_closed || !ReferenceEquals(_items.SelectedItem, item)) return;
            binding.Input.Text = relative;
            _status.Text = relative == item.IconPath
                ? "Эта иконка уже назначена."
                : "Иконка выбрана. Нажмите Save Changes для сохранения.";
        }
        catch (Exception exception)
        {
            if (!_closed) _status.Text = $"Ошибка назначения иконки: {exception.Message}";
        }
        finally
        {
            if (!_closed) SetBusy(false);
        }
    }

    private sealed record V2IconControls(
        Control Panel,
        Action<Grid, bool> AttachPreview,
        Action Invalidate,
        Func<Task> Render);

    private Task RenderSelectedItemIconAsync()
    {
        if (_busy || !UsesV2Catalog)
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
        Action refreshPreview,
        Border previewSurface,
        Func<Grid?> getPreviewGrid,
        Func<bool> isPreviewRotated)
    {
        CatalogV2IconSettings? original =
            _database!.CatalogV2Items
                .GetValueOrDefault(item.TypeId)?.IconSettings;

        ItemIconFrame? frame = null;

        WriteableBitmap? bitmap = null;
        WriteableBitmap? rotatedBitmap = null;

        Image? attachedImage = null;

        CancellationTokenSource? pending = null;

        bool disposed = false;
        bool updating = false;
        bool settingsEdited = false;

        long revision = 0;
        long renderedRevision = -1;

        var timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(180)
        };

        var rotationX = CreateIconNumber(
            -180, 180, (decimal)(original?.RotationX ?? 0f), 5);

        var rotationY = CreateIconNumber(
            -180, 180, (decimal)(original?.RotationY ?? 0f), 5);

        var rotationZ = CreateIconNumber(
            -180, 180, (decimal)(original?.RotationZ ?? 0f), 5);

        var scale = CreateIconNumber(
            0.25m, 2m, (decimal)(original?.Scale ?? 1f), 0.05m);

        var offsetX = CreateIconNumber(
            -0.5m, 0.5m, (decimal)(original?.OffsetX ?? 0f), 0.025m);

        var offsetY = CreateIconNumber(
            -0.5m, 0.5m, (decimal)(original?.OffsetY ?? 0f), 0.025m);

        var exposure = CreateIconNumber(
            0.25m, 2m, (decimal)(original?.Exposure ?? 1f), 0.05m);

        string[] availableModels = new[]
            {
                item.ModelPath,
                item.FloorModelPath
            }
            .Concat(item.ModelNames)
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var modelSelector = new ComboBox
        {
            ItemsSource = new[] { "Автоматически" }
                .Concat(availableModels)
                .ToArray(),

            SelectedIndex = 0,

            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        var modelPathInput = new TextBox
        {
            Text = original?.ModelPath ?? "",

            PlaceholderText =
                "Пустой путь — стандартная модель предмета",

            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        var autoRender = new CheckBox
        {
            Content = "Автоматически обновлять иконку",
            IsChecked = true
        };

        var render = new Button
        {
            Content = "Render Icon / Рендер иконки"
        };

        var assign = new Button
        {
            Content = "Назначить иконку предмету",
            IsEnabled = false
        };

        var save = new Button
        {
            Content = "Экспорт PNG…",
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
                Color.Parse("#D1A76A"))
        };

        var diagnostics = new Expander
        {
            Header = "Render Diagnostics",
            Content = warnings,
            IsExpanded = false,
            IsVisible = false,

            HorizontalAlignment = HorizontalAlignment.Stretch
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

        foreach (Button button in new[] { render, assign, save, reset })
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

        panel.Children.Add(Text("Модели предмета"));
        panel.Children.Add(modelSelector);

        panel.Children.Add(Text("Путь модели для иконки"));
        panel.Children.Add(modelPathInput);

        panel.Children.Add(settingsPanel);
        panel.Children.Add(autoRender);
        panel.Children.Add(buttons);
        panel.Children.Add(status);
        panel.Children.Add(diagnostics);

        panel.Children.Add(Text(
            "ЛКМ — вращение | ПКМ — перемещение | " +
            "Колесо — масштаб"));

        modelSelector.SelectionChanged += (_, _) =>
        {
            if (modelSelector.SelectedItem is not string selected)
            {
                return;
            }

            modelPathInput.Text = modelSelector.SelectedIndex == 0
                ? ""
                : selected;
        };

        modelPathInput.TextChanged += (_, _) =>
            SettingsChanged();
        _setV2IconModel = path =>
        {
            if (disposed) return;
            modelSelector.ItemsSource = new[] { "Автоматически" }.Concat(availableModels.Append(path)
                .Distinct(StringComparer.OrdinalIgnoreCase)).ToArray();
            modelSelector.SelectedItem = path;
            modelPathInput.Text = path;
            // Reimport can change resource bytes without changing their path.
            SettingsChanged();
        };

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
                SettingsChanged();
        }

        autoRender.IsCheckedChanged += (_, _) =>
        {
            timer.Stop();

            if (autoRender.IsChecked == true &&
                renderedRevision != revision)
            {
                timer.Start();
            }
        };

        timer.Tick += async (_, _) =>
        {
            timer.Stop();

            await RenderAsync();
        };

        render.Click += async (_, _) =>
            await RenderAsync();

        assign.Click += async (_, _) =>
        {
            if (!disposed && pending == null && frame != null && renderedRevision == revision)
                await AssignIconAsync(item, frame);
        };

        save.Click += async (_, _) =>
            await SaveIconAsync();

        reset.Click += (_, _) =>
        {
            UpdateSettings(() =>
            {
                rotationX.Value = 0;
                rotationY.Value = 0;
                rotationZ.Value = 0;

                scale.Value = 1;

                offsetX.Value = 0;
                offsetY.Value = 0;

                exposure.Value = 1;
            });
        };

        BindIconPreviewInput(
            previewSurface,
            getPreviewGrid,
            isPreviewRotated,

            rotate: (x, y) =>
            {
                UpdateSettings(() =>
                {
                    rotationX.Value = WrapIconAngle(
                        (rotationX.Value ?? 0) + (decimal)x);

                    rotationY.Value = WrapIconAngle(
                        (rotationY.Value ?? 0) + (decimal)y);
                });
            },

            move: (x, y) =>
            {
                UpdateSettings(() =>
                {
                    offsetX.Value = Math.Clamp(
                        (offsetX.Value ?? 0) + (decimal)x,
                        -0.5m,
                        0.5m);

                    offsetY.Value = Math.Clamp(
                        (offsetY.Value ?? 0) + (decimal)y,
                        -0.5m,
                        0.5m);
                });
            },

            zoom: delta =>
            {
                UpdateSettings(() =>
                {
                    double current = (double)(scale.Value ?? 1);

                    double next = current * Math.Pow(1.1, delta);

                    scale.Value = (decimal)Math.Clamp(
                        next,
                        0.25,
                        2.0);
                });
            });

        _readV2IconSettings = () =>
        {
            if (disposed || !settingsEdited)
            {
                return null;
            }

            ItemIconSettings settings = ReadSettings();

            var value = new CatalogV2IconSettings(
                ReadModelPath(),
                settings.RotationX,
                settings.RotationY,
                settings.RotationZ,
                settings.Scale,
                settings.OffsetX,
                settings.OffsetY,
                settings.Exposure);

            value.Validate();

            return value == original
                ? null
                : value;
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

        string ReadModelPath()
        {
            return (modelPathInput.Text ?? "")
                .Trim()
                .Replace('\\', '/');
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

        void UpdateSettings(Action update)
        {
            if (disposed || _busy)
            {
                return;
            }

            updating = true;

            try
            {
                update();
            }
            finally
            {
                updating = false;
            }

            SettingsChanged();
        }

        void SettingsChanged()
        {
            if (disposed || updating)
            {
                return;
            }

            settingsEdited = true;

            Invalidate();
        }

        void Invalidate()
        {
            if (disposed)
            {
                return;
            }

            revision++;

            assign.IsEnabled = save.IsEnabled = false;

            pending?.Cancel();

            timer.Stop();

            status.Text = autoRender.IsChecked == true
                ? "Ожидание обновления иконки..."
                : "Настройки изменены. Выполните Render Icon.";

            if (autoRender.IsChecked == true)
            {
                timer.Start();
            }
        }

        void DisposePreview()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;

            timer.Stop();

            pending?.Cancel();

            if (attachedImage != null)
            {
                attachedImage.Source = null;
                attachedImage = null;
            }

            bitmap?.Dispose();
            rotatedBitmap?.Dispose();

            bitmap = null;
            rotatedBitmap = null;
            frame = null;

            assign.IsEnabled = save.IsEnabled = false;
        }

        void AttachPreview(
            Grid cells,
            bool rotated)
        {
            if (attachedImage != null)
            {
                attachedImage.Source = null;
                attachedImage = null;
            }

            if (disposed || frame == null || bitmap == null)
            {
                return;
            }

            int expectedWidth = cells.ColumnDefinitions.Count *
                                ItemIconRenderer.PixelsPerCell;

            int expectedHeight = cells.RowDefinitions.Count *
                                 ItemIconRenderer.PixelsPerCell;

            int shownWidth = rotated ? frame.Height : frame.Width;
            int shownHeight = rotated ? frame.Width : frame.Height;

            if (shownWidth != expectedWidth ||
                shownHeight != expectedHeight)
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

            attachedImage = new Image
            {
                Source = source,

                Stretch = Stretch.Uniform,

                HorizontalAlignment =
                    HorizontalAlignment.Stretch,

                VerticalAlignment =
                    VerticalAlignment.Stretch,

                IsHitTestVisible = false
            };

            Grid.SetColumn(attachedImage, 0);
            Grid.SetRow(attachedImage, 0);

            Grid.SetColumnSpan(
                attachedImage,
                cells.ColumnDefinitions.Count);

            Grid.SetRowSpan(
                attachedImage,
                cells.RowDefinitions.Count);

            cells.Children.Add(attachedImage);
        }

        async Task RenderAsync()
        {
            timer.Stop();

            if (_closed ||
                disposed ||
                !ReferenceEquals(_items.SelectedItem, item))
            {
                return;
            }

            if (_busy || pending != null)
            {
                timer.Start();
                return;
            }

            ItemIconSettings settings;
            string modelPath;

            (int Width, int Height) resolution;

            try
            {
                CatalogV2Grid? grid = readGrid();

                if (grid == null)
                {
                    status.Text = "Сначала назначьте размер предмета.";

                    return;
                }

                settings = ReadSettings();

                resolution = ItemIconRenderer.GetResolution(grid);

                modelPath = ReadModelPath();

                if (modelPath.Length == 0)
                {
                    modelPath = item.ResolveWorldModel(_assets);
                }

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

            long requestRevision = revision;

            using var cancellation = new CancellationTokenSource();

            pending = cancellation;

            assign.IsEnabled = save.IsEnabled = false;

            status.Text =
                $"Рендер TypeID {item.TypeId}: " +
                $"{resolution.Width} × {resolution.Height} px...";

            try
            {
                ItemIconFrame result = await Task.Run(async () =>
                {
                    await IconRenderGate.WaitAsync(cancellation.Token);

                    try
                    {
                        return ItemIconRenderer.Render(
                            _assets,
                            modelPath,
                            resolution.Width,
                            resolution.Height,
                            cancellation.Token,
                            settings,
                            item);
                    }
                    finally
                    {
                        IconRenderGate.Release();
                    }
                }, cancellation.Token);

                if (_closed ||
                    disposed ||
                    cancellation.IsCancellationRequested ||
                    requestRevision != revision)
                {
                    return;
                }

                WriteableBitmap next = CreateItemIconBitmap(result);

                WriteableBitmap? previous = bitmap;

                WriteableBitmap? previousRotated = rotatedBitmap;

                if (attachedImage != null)
                {
                    attachedImage.Source = null;
                    attachedImage = null;
                }

                bitmap = next;
                rotatedBitmap = null;

                frame = result;

                renderedRevision = requestRevision;

                try
                {
                    refreshPreview();
                }
                finally
                {
                    previous?.Dispose();
                    previousRotated?.Dispose();
                }

                warnings.Text = string.Join(
                    "\n",
                    result.Warnings);

                diagnostics.Header =
                    $"Render Diagnostics ({result.Warnings.Count})";

                diagnostics.IsVisible =
                    result.Warnings.Count > 0;

                assign.IsEnabled = save.IsEnabled = true;

                status.Text =
                    $"Рендер завершён: {result.Width} × " +
                    $"{result.Height} px\n" +
                    $"Модель: {result.ModelPath}";

                _status.Text =
                    $"Иконка TypeID {item.TypeId} готова.";
            }
            catch (OperationCanceledException)
            {
                // Устаревший результат не применяется.
            }
            catch (Exception exception)
            {
                if (!_closed &&
                    !disposed &&
                    requestRevision == revision &&
                    !cancellation.IsCancellationRequested)
                {
                    renderedRevision = -1;

                    status.Text =
                        $"Ошибка рендера: {exception.Message}";

                    _status.Text = status.Text;
                }
            }
            finally
            {
                pending = null;
            }
        }

        async Task SaveIconAsync()
        {
            if (_busy ||
                disposed ||
                _closed ||
                pending != null ||
                frame == null ||
                renderedRevision != revision)
            {
                return;
            }

            ItemIconFrame exportFrame = frame;

            timer.Stop();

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
                    : $"PNG экспортирован. Иконка предмета не изменена.\n{path}";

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
