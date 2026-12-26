using System.IO;
using Runtime.Characters;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Characters;
using ZoneReborn.World.Characters.Locomotion;
using ZoneReborn.World.Items;

namespace Runtime.Viewport;

public sealed partial class DxViewportHost
{
    public ICharacterOutfitStore? OutfitStore { get; set; }

    private Task<CharacterEquipmentCatalog>? _characterCatalogLoad;
    private CharacterEquipmentCatalog? _characterCatalog;
    private ItemDatabase? _characterCatalogDatabase;
    private CharacterOutfit? _characterOutfit;
    private CharacterAsset? _characterAsset;
    private CancellationTokenSource? _characterChange;
    private int _characterEditorVersion;
    private bool _characterEditorOwnsPlay;
    private CharacterWeaponState? _lastCharacterWeaponState;
    private int _characterCatalogGeneration;

    public bool IsCharacterEditing { get; private set; }
    public bool HasLoadedLevel => _level != null;
    public CharacterOutfit? CurrentCharacterOutfit => _characterOutfit;
    public string? CharacterEquipmentWarning { get; private set; }
    public event Action? LevelChanged;
    public event Action? CharacterWeaponChanged;
    public CharacterWeaponState? CurrentCharacterWeaponState => _player?.Weapon is { Definition: not null } weapon ? weapon.State : null;
    public bool CharacterWeaponRequestedHeld => _player?.Weapon.RequestedHeld == true;

    public void SetCharacterWeaponInHands(
        bool held)
    {
        if (_characterChange != null ||
            IsEquipmentChanging ||
            IsUsingItem ||
            _player?.Weapon.Definition == null)
        {
            return;
        }

        _player.Weapon.Request(held);

        CharacterWeaponChanged?.Invoke();
    }

    private void PublishCharacterWeaponState()
    {
        var state = CurrentCharacterWeaponState;
        if (state == _lastCharacterWeaponState) return;
        _lastCharacterWeaponState = state;
        CharacterWeaponChanged?.Invoke();
    }

    public async Task<CharacterEquipmentCatalog> LoadCharacterCatalogAsync(AssetPaths assets, CancellationToken token)
    {
        while (true)
        {
            int generation = _characterCatalogGeneration;
            // A running session keeps its catalog snapshot. A later session observes editor saves.
            if (_characterCatalog != null && IsPlaying) return _characterCatalog;
            ItemDatabase database = await Task.Run(() => ItemDatabase.Read(assets, token), token);
            token.ThrowIfCancellationRequested();
            if (generation != _characterCatalogGeneration) continue;
            if (!ReferenceEquals(_characterCatalogDatabase, database))
            {
                _characterCatalog = null;
                _characterCatalogLoad = null;
                _characterCatalogDatabase = database;
            }
            if (_characterCatalog != null) return _characterCatalog;
            var loading = _characterCatalogLoad ??= Task.Run(() => CharacterEquipmentCatalog.Read(assets, CancellationToken.None, database));
            CharacterEquipmentCatalog catalog;
            try { catalog = await loading.WaitAsync(token); }
            catch
            {
                token.ThrowIfCancellationRequested();
                if (generation != _characterCatalogGeneration || !ReferenceEquals(_characterCatalogLoad, loading)) continue;
                if (loading.IsFaulted && ReferenceEquals(_characterCatalogLoad, loading)) _characterCatalogLoad = null;
                throw;
            }
            token.ThrowIfCancellationRequested();
            // Invalidated or superseded loads must never publish an older model/catalog.
            if (generation != _characterCatalogGeneration || !ReferenceEquals(_characterCatalogLoad, loading)
                || !ReferenceEquals(_characterCatalogDatabase, database)) continue;
            if (_characterCatalog != null) return _characterCatalog;
            CharacterEquipmentWarning = null;
            var outfit = catalog.DefaultOutfit;
            try
            {
                outfit = OutfitStore?.Read(assets) ?? _characterOutfit ?? outfit;
                catalog.Compose(outfit);
            }
            catch (Exception exception) when (exception is IOException or InvalidDataException
                or System.Text.Json.JsonException or ArgumentException or UnauthorizedAccessException)
            {
                outfit = catalog.DefaultOutfit;
                CharacterEquipmentWarning = $"Сохранённый комплект не загружен: {exception.Message} Использован стандартный.";
            }
            _characterOutfit = outfit;
            _characterCatalog = catalog;
            return catalog;
        }
    }

    public void InvalidateItemCatalog(AssetPaths assets)
    {
        if (IsPlaying || IsStarting)
            throw new InvalidOperationException("Завершите просмотр персонажа или Play перед обновлением каталога.");
        ItemDatabase.Invalidate(assets);
        ++_characterCatalogGeneration;
        _characterCatalog = null;
        _characterCatalogLoad = null;
        _characterCatalogDatabase = null;
        CharacterEquipmentWarning = null;
    }

    internal async Task EnterCharacterEditorAsync(AssetPaths assets, CancellationToken token)
    {
        if (IsPlaying && _inventory != null)
        {
            throw new InvalidOperationException(
                "Сначала завершите игровой Play Mode.");
        }

        if (IsCharacterEditing && IsPlaying) return;
        if (IsStarting) throw new InvalidOperationException("Дождитесь завершения загрузки Play.");
        if (!HasLoadedLevel) throw new InvalidOperationException("Сначала откройте уровень.");
        SetPlayInspection(false);
        int version = ++_characterEditorVersion;
        _characterEditorOwnsPlay = !IsPlaying;
        IsCharacterEditing = true;
        CloseInteractiveWidgets();
        ReleasePlayMouse(true);
        _pressedKeys.Clear();
        ReleasePlayerInput();
        PlayStateChanged?.Invoke();
        try
        {
            await LoadCharacterCatalogAsync(assets, token);
            token.ThrowIfCancellationRequested();
            if (version != _characterEditorVersion) throw new OperationCanceledException(token);
            if (!IsPlaying)
            {
                await StartLocalPlayAsync();
            }
            token.ThrowIfCancellationRequested();
            if (version != _characterEditorVersion || !IsPlaying)
                throw new OperationCanceledException(token);
        }
        catch
        {
            if (version == _characterEditorVersion) ExitCharacterEditor();
            throw;
        }
    }

    public void ExitCharacterEditor()
    {
        ++_characterEditorVersion;
        _characterChange?.Cancel();
        bool stop = IsCharacterEditing && _characterEditorOwnsPlay;
        IsCharacterEditing = false;
        _characterEditorOwnsPlay = false;
        _pressedKeys.Clear();
        ReleasePlayerInput();
        if (_rotating) { _rotating = false; ReleaseCapture(); }
        if (stop) StopPlay();
        else PlayStateChanged?.Invoke();
    }

    public async Task ApplyCharacterOutfitAsync(CharacterOutfit outfit, CancellationToken token)
    {
        if (!IsCharacterEditing || _player == null || _characterAsset == null || _surface == null)
            throw new InvalidOperationException("Сначала покажите персонажа в Character Editor.");
        var assets = _assets ?? throw new InvalidOperationException("Ресурсы не найдены.");
        var renderer = _renderer ?? throw new InvalidOperationException("Viewport ещё не готов.");
        var catalog = _characterCatalog ?? throw new InvalidOperationException("Каталог не загружен.");
        var template = _characterAsset;
        var player = _player;
        var position = player.Position;
        float yaw = player.Yaw;
        var surface = _surface;
        var level = _level;
        int version = _characterEditorVersion;
        _characterChange?.Cancel();
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(token);
        _characterChange = cancellation;
        try
        {
            bool wantedHeld = player.Weapon.RequestedHeld;
            bool sameWeapon = template.Weapon?.TypeId == outfit.WeaponType;
            // Changing the selected model must let the old weapon finish returning to its holster.
            if (!sameWeapon && player.Weapon.Definition != null)
            {
                player.Weapon.Request(false);
                await WaitForWeaponHolsterAsync(player, cancellation.Token);
            }
            position = player.Position;
            yaw = player.Yaw;
            var parts = catalog.Compose(outfit);
            var loaded = await Task.Run(() =>
            {
                var asset = CharacterLoader.Rebuild(assets, parts, template, cancellation.Token);
                var replacement = new CharacterLocomotion(asset, surface, position, yaw);
                if (wantedHeld)
                {
                    if (sameWeapon) replacement.RestoreWeaponInHands();
                    else replacement.Weapon.Request(true);
                }
                cancellation.Token.ThrowIfCancellationRequested();
                return (Asset: asset, Player: replacement);
            }, cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            if (version != _characterEditorVersion || !IsCharacterEditing || !ReferenceEquals(_level, level)
                || !ReferenceEquals(_renderer, renderer) || !ReferenceEquals(_player, player))
                throw new OperationCanceledException(cancellation.Token);
            // SetCharacter constructs GPU resources before releasing the previous model.
            renderer.SetCharacter(assets, loaded.Asset, loaded.Player);
            _characterAsset = loaded.Asset;
            _player = loaded.Player;
            _characterOutfit = outfit;
            PublishCharacterWeaponState();
            try { OutfitStore?.Write(assets, outfit); }
            catch (Exception exception) when (exception is System.IO.IOException or UnauthorizedAccessException)
            {
                throw new InvalidOperationException($"Комплект применён, но не сохранён: {exception.Message}", exception);
            }
        }
        finally
        {
            if (ReferenceEquals(_characterChange, cancellation)) _characterChange = null;
        }
    }

    private async Task WaitForWeaponHolsterAsync(CharacterLocomotion player, CancellationToken token)
    {
        if (player.Weapon.State == CharacterWeaponState.Holstered) return;
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void Changed()
        {
            if (!ReferenceEquals(_player, player)) completion.TrySetCanceled();
            else if (player.Weapon.State == CharacterWeaponState.Holstered) completion.TrySetResult();
        }
        CharacterWeaponChanged += Changed;
        try { Changed(); await completion.Task.WaitAsync(token); }
        finally { CharacterWeaponChanged -= Changed; }
    }
}
