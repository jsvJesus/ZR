using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using ZoneReborn.World.Characters.Import;
using ZoneReborn.World.Items;

namespace Editor.Items;

public sealed partial class ItemEditorWindow
{
    private sealed record ModelImportSettings(CharacterFbxImportOptions Options, bool OnFloor);

    private readonly Button _importItemModel = new() { Content = "Импортировать FBX и назначить предмету…", IsEnabled = false };
    private readonly Button _cancelItemModel = new() { Content = "Отменить импорт FBX", IsVisible = false };
    private readonly TextBlock _modelImportInfo = Text("");
    private CancellationTokenSource? _modelImportCancellation;

    private Control BuildModelImportControls()
    {
        var panel = new StackPanel { Spacing = 6 };
        panel.Children.Add(_importItemModel);
        panel.Children.Add(_cancelItemModel);
        panel.Children.Add(_modelImportInfo);
        _importItemModel.Click += async (_, _) => await ImportItemModelAsync();
        _cancelItemModel.Click += (_, _) =>
        {
            _modelImportCancellation?.Cancel();
            _cancelItemModel.IsEnabled = false;
            _status.Text = "Отмена импорта FBX…";
        };
        return panel;
    }

    private async Task ImportItemModelAsync()
    {
        if (_busy || _items.SelectedItem is not ItemDefinition item || item.IsProtected) return;
        using var cancellation = new CancellationTokenSource();
        _modelImportCancellation = cancellation;
        SetBusy(true);
        try
        {
            // Resolve field targets before writing any resources. Import never reloads
            // the catalog, so all unsaved name/stat edits stay in their controls.
            var modelFields = _propertyInputs.Keys.Where(path => path.StartsWith("ModelNames/", StringComparison.Ordinal)).ToArray();
            if (item.Class == ItemClass.Cloth && modelFields.Length == 0)
                throw new InvalidOperationException("У предмета нет редактируемого списка моделей.");
            if (item.Class == ItemClass.Weapon && _propertyInputs.TryGetValue("weaponSlot", out var weaponSlot)
                && weaponSlot.Input.Text?.Trim() != weaponSlot.Field.Value.Trim())
                throw new InvalidOperationException("Сначала сохраните изменение weaponSlot: от оружейного слота зависит узел крепления модели.");
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = $"FBX для предмета {item.TypeId}: {item.Name}",
                AllowMultiple = false,
                FileTypeFilter = [new FilePickerFileType("FBX вещи") { Patterns = ["*.fbx"] }]
            });
            cancellation.Token.ThrowIfCancellationRequested();
            if (files.Count == 0) return;
            string path = files[0].TryGetLocalPath() ?? throw new IOException("Выберите локальный FBX.");
            var settings = await PickModelImportSettingsAsync(item, path, cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            if (settings == null) return;
            _cancelItemModel.IsVisible = true;
            _cancelItemModel.IsEnabled = true;
            var progress = new Progress<string>(message =>
            {
                if (!_closed && ReferenceEquals(_modelImportCancellation, cancellation) && !cancellation.IsCancellationRequested)
                    _status.Text = message;
            });
            var result = await Task.Run(() => CharacterFbxImporter.Import(_assets, item, path,
                settings.Options, progress, cancellation.Token), cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            if (_closed) return;
            Assign("ModelPath", result.ModelPath);
            if (item.Class == ItemClass.Cloth)
            {
                string primary = modelFields.FirstOrDefault(field => field == "ModelNames/#0") ?? modelFields[0];
                foreach (string field in modelFields) Assign(field, field == primary ? result.ModelPath : "");
                Assign("UseBaseModelOnly", "True");
            }
            if (settings.OnFloor) Assign("OnFlorModel", result.ModelPath);
            _setV2IconModel?.Invoke(result.ModelPath);
            _modelImportInfo.Text = $"Новая модель: {result.ModelPath}\n" +
                $"Мешей: {result.Meshes}, вершин: {result.Vertices}, треугольников: {result.Triangles}.\n" +
                "Нажмите Save Changes, чтобы сохранить назначение предмету.";
            _status.Text = "FBX импортирован. Назначение модели ожидает Save Changes.";
        }
        catch (OperationCanceledException)
        {
            if (!_closed) _status.Text = "Импорт FBX отменён. Назначение предмета не изменено.";
        }
        catch (Exception exception)
        {
            if (!_closed) _status.Text = $"Ошибка импорта FBX: {exception.Message}";
        }
        finally
        {
            if (ReferenceEquals(_modelImportCancellation, cancellation)) _modelImportCancellation = null;
            if (!_closed)
            {
                _cancelItemModel.IsVisible = false;
                SetBusy(false);
            }
        }

        void Assign(string field, string value)
        {
            if (!_propertyInputs.TryGetValue(field, out var binding))
                throw new InvalidOperationException($"Не найдено поле предмета: {field}");
            binding.Input.Text = value;
        }
    }

    private async Task<ModelImportSettings?> PickModelImportSettingsAsync(ItemDefinition item, string source, CancellationToken token)
    {
        var choices = new List<CatalogChoice<string?>> { new(null, "Использовать Skin из FBX") };
        string referenceMessage = "";
        try
        {
            string[] bones = await Task.Run(() => CharacterFbxImporter.GetRigidBones(_assets, item), token);
            choices.AddRange(bones.Select(bone => new CatalogChoice<string?>(bone, "Без Skin → " + bone)));
        }
        catch (Exception error) when (error is IOException or InvalidDataException or ArgumentException)
        {
            referenceMessage = "Кости жёсткой привязки недоступны: " + error.Message;
        }
        token.ThrowIfCancellationRequested();
        var binding = new ComboBox { ItemsSource = choices, SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Stretch,
            IsVisible = item.Class is ItemClass.Weapon or ItemClass.Cloth };
        var textureFolder = new TextBox { PlaceholderText = "Дополнительная папка текстур (необязательно)" };
        var chooseTextures = new Button { Content = "Выбрать папку текстур…" };
        var onFloor = new CheckBox { Content = "Использовать эту модель и на земле", IsChecked = true };
        var accept = new Button { Content = "Проверить текстуры", HorizontalAlignment = HorizontalAlignment.Right };
        var cancel = new Button { Content = "Отмена" };
        var content = new StackPanel { Spacing = 10, Margin = new Thickness(16) };
        content.Children.Add(new TextBlock
        {
            Text = item.Class == ItemClass.Weapon
                ? "Сохраните HP-узлы оружия. Для FBX без Skin можно выбрать кость текущей оружейной модели. Геометрия должна совпадать с её координатами привязки."
                : item.Class == ItemClass.Cloth
                    ? "Сохраните имена костей и позу привязки персонажа. Для жёсткого шлема без Skin выберите кость головы; для одежды используйте Skin."
                    : "Модель предмета и текстуры будут сохранены в characters2/new_items. Отдельный скелет персонажа не требуется.",
            TextWrapping = TextWrapping.Wrap
        });
        content.Children.Add(binding);
        content.Children.Add(Text("Кость применяется к мешам без Skin. Максимум: 3 влияния на вершину, 86 костей на меш. Масштаб и оси берутся из FBX."));
        if (referenceMessage.Length > 0) content.Children.Add(Text(referenceMessage));
        content.Children.Add(textureFolder);
        content.Children.Add(chooseTextures);
        var textureReport = new TextBox { IsReadOnly = true, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            MinHeight = 100, MaxHeight = 280, Text = "Список текстур появится после проверки FBX." };
        content.Children.Add(textureReport);
        content.Children.Add(onFloor);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(cancel);
        buttons.Children.Add(accept);
        content.Children.Add(buttons);
        var dialog = new Window
        {
            Title = "Импорт модели предмета", Width = 760, SizeToContent = SizeToContent.Height,
            CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = content
        };
        using var inspectionCancellation = CancellationTokenSource.CreateLinkedTokenSource(token);
        CharacterFbxTextureReport[]? report = null;
        int revision = 0;
        bool inspecting = false;
        CharacterFbxImportOptions Options() => new((binding.SelectedItem as CatalogChoice<string?>)?.Value,
            string.IsNullOrWhiteSpace(textureFolder.Text) ? null : textureFolder.Text.Trim());
        async Task InspectAsync()
        {
            if (inspecting) return;
            int current = revision;
            var options = Options();
            inspecting = true;
            accept.IsEnabled = false;
            textureReport.Text = "Поиск текстур во вложенных папках…";
            try
            {
                var found = await Task.Run(() => CharacterFbxImporter.InspectTextures(_assets, source, options,
                    inspectionCancellation.Token), inspectionCancellation.Token);
                if (current != revision || inspectionCancellation.IsCancellationRequested) return;
                report = found;
                textureReport.Text = string.Join("\n\n", found.Select(entry => $"Материал: {entry.Material}\n{entry.Details}"));
                accept.Content = found.All(entry => entry.CanImport) ? "Импортировать" : "Повторить проверку";
            }
            catch (OperationCanceledException) { }
            catch (Exception error) { if (!inspectionCancellation.IsCancellationRequested) textureReport.Text = error.Message; }
            finally { inspecting = false; accept.IsEnabled = true; }
        }
        textureFolder.TextChanged += (_, _) =>
        {
            revision++;
            report = null;
            accept.Content = "Проверить текстуры";
            textureReport.Text = "Папка изменена. Проверьте текстуры перед импортом.";
        };
        dialog.Opened += async (_, _) => await InspectAsync();
        dialog.Closed += (_, _) => inspectionCancellation.Cancel();
        accept.Click += async (_, _) =>
        {
            if (report == null || report.Any(entry => !entry.CanImport)) { await InspectAsync(); return; }
            dialog.Close(new ModelImportSettings(Options(), onFloor.IsChecked == true));
        };
        cancel.Click += (_, _) => dialog.Close();
        chooseTextures.Click += async (_, _) =>
        {
            try
            {
                var folders = await dialog.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
                {
                    Title = "Дополнительная папка текстур FBX", AllowMultiple = false
                });
                if (folders.Count > 0) textureFolder.Text = folders[0].TryGetLocalPath();
            }
            catch (Exception error) { textureFolder.Text = ""; _status.Text = $"Выбор текстур: {error.Message}"; }
        };
        return await dialog.ShowDialog<ModelImportSettings?>(this);
    }
}
