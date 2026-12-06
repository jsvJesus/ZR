using System.IO;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using ZoneReborn.World.Characters;
using ZoneReborn.World.Characters.Export;

namespace Editor.Characters;

public sealed partial class CharacterEditorPanel
{
    private readonly CheckBox _exportSkeleton = new() { Content = "Скелет", IsChecked = true };
    private readonly CheckBox _exportWeights = new() { Content = "Веса вершин (Skin)", IsChecked = true };
    private readonly CheckBox _exportTextures = new() { Content = "Копировать текстуры рядом с FBX", IsChecked = true };
    private readonly Button _exportItem = Button("Экспорт выбранной вещи…");
    private readonly Button _exportCharacter = Button("Экспорт персонажа с комплектом…");
    private readonly Button _exportModel = Button("Экспорт файла .model из characters2…");
    private readonly Button _cancelExport = Button("Отменить экспорт");
    private CancellationTokenSource? _exportCancellation;
    private static readonly FilePickerFileType FbxFileType = new("FBX 2012") { Patterns = ["*.fbx"] };

    private void BuildExport(StackPanel root)
    {
        var content = new StackPanel { Spacing = 6 };
        content.Children.Add(Text("3ds Max 2012 · поза привязки · метры. UV и материалы экспортируются вместе с моделью."));
        content.Children.Add(_exportSkeleton);
        content.Children.Add(_exportWeights);
        content.Children.Add(_exportTextures);
        content.Children.Add(_exportItem);
        content.Children.Add(_exportCharacter);
        content.Children.Add(_exportModel);
        content.Children.Add(_cancelExport);
        content.Children.Add(Text("Для весов нужен скелет. Экспорт доступен без открытого уровня."));
        root.Children.Add(new Expander { Header = "Экспорт FBX", IsExpanded = true, Content = content });
        _exportSkeleton.IsCheckedChanged += (_, _) =>
        {
            if (_exportSkeleton.IsChecked != true) _exportWeights.IsChecked = false;
            RefreshExportState();
        };
        _exportItem.Click += async (_, _) => await ExportItemAsync();
        _exportCharacter.Click += async (_, _) => await ExportCharacterAsync();
        _exportModel.Click += async (_, _) => await ExportModelAsync();
        _cancelExport.Click += (_, _) =>
        {
            _exportCancellation?.Cancel();
            _cancelExport.IsEnabled = false;
            _status.Text = "Отмена экспорта…";
        };
    }

    private void RefreshExportState()
    {
        bool available = IsActive && !IsBusy && _assets != null;
        _exportItem.IsEnabled = available && _catalogList.SelectedItem is CharacterEquipmentItem;
        _exportCharacter.IsEnabled = available && _catalog != null;
        _exportModel.IsEnabled = available;
        _exportSkeleton.IsEnabled = available;
        _exportWeights.IsEnabled = available && _exportSkeleton.IsChecked == true;
        _exportTextures.IsEnabled = available;
        _cancelExport.IsEnabled = IsActive && _exportCancellation is { IsCancellationRequested: false };
    }

    private Task RunExportAsync(Func<CancellationToken, Task> operation) => RunAsync(async sessionToken =>
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(sessionToken);
        _exportCancellation = cancellation;
        RefreshExportState();
        try { await operation(cancellation.Token); }
        finally
        {
            if (ReferenceEquals(_exportCancellation, cancellation))
            {
                _exportCancellation = null;
                RefreshExportState();
            }
        }
    });

    private Task ExportItemAsync() => RunExportAsync(async token =>
    {
        if (_catalogList.SelectedItem is not CharacterEquipmentItem item) return;
        // The item's own source models, without the body's fallback pieces or a weapon's holster transform.
        var selections = item.Models.Select(model => new CharacterPartSelection(model, item.Tints)).ToArray();
        if (selections.Length == 0) throw new InvalidOperationException("У выбранной вещи нет модели.");
        await SaveExportAsync(selections, !item.IsWeapon, $"item_{item.TypeId}.fbx", token);
    });

    private Task ExportCharacterAsync() => RunExportAsync(async token =>
    {
        if (_catalog == null) return;
        var outfit = _viewport?.CurrentCharacterOutfit ?? _catalog.DefaultOutfit;
        var selections = _catalog.Compose(new CharacterOutfit((int[])outfit.ItemTypes.Clone(), outfit.WeaponType));
        await SaveExportAsync(selections, true, "character.fbx", token);
    });

    private Task ExportModelAsync() => RunExportAsync(async token =>
    {
        if (_assets is not { } assets || TopLevel.GetTopLevel(this) is not { } top) return;
        var start = await top.StorageProvider.TryGetFolderFromPathAsync(Path.Combine(assets.Root, "characters2"));
        token.ThrowIfCancellationRequested();
        var selected = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Исходная модель экипировки (.model)",
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("Модель characters2") { Patterns = ["*.model"] }],
            SuggestedStartLocation = start
        });
        token.ThrowIfCancellationRequested();
        if (selected.Count == 0) return;
        string path = selected[0].TryGetLocalPath() ?? throw new IOException("Выберите локальный файл .model.");
        string relative = Path.GetRelativePath(assets.Root, path).Replace('\\', '/');
        if (!relative.StartsWith("characters2/", StringComparison.OrdinalIgnoreCase)
            || !Path.GetExtension(path).Equals(".model", StringComparison.OrdinalIgnoreCase))
            throw new IOException("Выберите файл .model из packs/characters2 текущего проекта.");
        bool avatar = relative.StartsWith("characters2/clothing/", StringComparison.OrdinalIgnoreCase)
            || relative.StartsWith("characters2/basemodel/", StringComparison.OrdinalIgnoreCase);
        await SaveExportAsync([new(relative, new Dictionary<string, string>())], avatar,
            Path.GetFileNameWithoutExtension(path) + ".fbx", token);
    });

    private async Task SaveExportAsync(CharacterPartSelection[] selections, bool avatar, string suggestedName, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (_assets is not { } assets || TopLevel.GetTopLevel(this) is not { } top) return;
        var options = new CharacterFbxExportOptions(_exportSkeleton.IsChecked == true,
            _exportSkeleton.IsChecked == true && _exportWeights.IsChecked == true, _exportTextures.IsChecked == true);
        var selected = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Экспорт FBX для 3ds Max 2012",
            SuggestedFileName = suggestedName,
            DefaultExtension = "fbx",
            FileTypeChoices = [FbxFileType],
            ShowOverwritePrompt = true
        });
        token.ThrowIfCancellationRequested();
        if (selected == null) return;
        string path = selected.TryGetLocalPath() ?? throw new IOException("Для экспорта нужна локальная папка.");
        _status.Text = "Экспорт модели в FBX 2012…";
        var result = await Task.Run(() =>
        {
            var asset = CharacterLoader.LoadForExport(assets, selections, avatar, token);
            return CharacterFbxExporter.Export(assets, asset, path, options, token);
        }, token);
        token.ThrowIfCancellationRequested();
        _status.Text = $"Сохранено: {result.FilePath}\nМешей: {result.Meshes} · костей: {result.Bones} · "
            + $"вершин: {result.Vertices} · треугольников: {result.Triangles}.";
        if (result.Warnings.Length > 0) _status.Text += "\n" + string.Join("\n", result.Warnings);
    }
}
