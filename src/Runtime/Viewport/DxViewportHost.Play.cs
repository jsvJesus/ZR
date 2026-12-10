using System.Numerics;
using ZoneReborn.World.Characters;
using ZoneReborn.World.Characters.Locomotion;
using ZoneReborn.World.Terrain;
using ZoneReborn.World.Actors;
using ZoneReborn.World.Characters.Stats;
using ZoneReborn.World.Items;
using ZoneReborn.World.Characters.Customization;
using ZoneReborn.World.Items.Inventory;
using Runtime.Gameplay.Loot;
using Runtime.Gameplay.Player;
using Runtime.Audio;

namespace Runtime.Viewport;

public sealed partial class DxViewportHost
{
    private readonly FreeCamera _playCamera = new();

    private CancellationTokenSource? _playLoad;
    private ThirdPersonCamera? _orbit;
    private TerrainSurface? _surface;
    private CharacterLocomotion? _player;
    private PlayerStats? _playerStats;
    private LocalPlayerProfile? _localPlayerProfile;
    private bool _sprintExhausted;

    public PlayerStats? CurrentPlayerStats => _playerStats;

    private bool _jumpRequested;
    private bool _aimHeld;
    private bool _fireHeld;
    private bool _walkToggle;
    private bool _toggleCrouchRequested;

    private CameraPose _savedCamera;

    public bool IsPlaying => _orbit != null;
    public bool IsStarting => _playLoad != null;

    public event Action? PlayStateChanged;
    public event Action<LocomotionSnapshot>? LocomotionChanged;

    internal async Task StartLocalPlayAsync(
        LevelActor? spawn = null)
    {
        if (IsPlaying || IsStarting)
        {
            return;
        }

        EndGroundCoverPaint();
        CancelTreeDrag();
        CancelObjectPlacement();

        var renderer = _renderer ??
            throw new InvalidOperationException(
                "Viewport ещё не готов."
            );

        var level = _level ??
            throw new InvalidOperationException(
                "Сначала откройте уровень."
            );

        var assets = _assets ??
            throw new InvalidOperationException(
                "Не найдены ресурсы проекта."
            );

        _savedCamera = _camera.Pose;
        IsPlayInspecting = false;

        _pressedKeys.Clear();
        _aimHeld = false;
        _fireHeld = false;
        _walkToggle = false;

        using var cancellation = new CancellationTokenSource();

        _playLoad = cancellation;
        PlayStateChanged?.Invoke();

        try
        {
            LocalPlayerProfile profile =
                LocalPlayerProfile.LoadForLocalPlay();

            _localPlayerProfile = profile;

            PlayerName = profile.Name;

            if (spawn != null &&
                (!spawn.Enabled || spawn.Kind != ActorKind.PlayerSpawn))
            {
                throw new InvalidOperationException(
                    "Назначена некорректная точка появления персонажа.");
            }

            ItemDatabase itemDatabase = await Task.Run(
                () => ItemDatabase.ReloadForSession(assets, cancellation.Token),
                cancellation.Token);

            var characterCatalog =
                await LoadCharacterCatalogAsync(
                    assets,
                    cancellation.Token);

            cancellation.Token.ThrowIfCancellationRequested();

            CharacterOutfit initialOutfit = spawn != null
                ? characterCatalog.DefaultOutfit
                : _characterOutfit ??
                  characterCatalog.DefaultOutfit;

            SkinCatalog skinCatalog =
                SkinCatalog.Read(
                    itemDatabase,
                    characterCatalog,
                    assets.Root);

            var accountSkins =
                new AccountSkinCollection(
                    skinCatalog,
                    profile.OwnedSkinIds,
                    profile.SelectedSkinIds);

            if (!IsCharacterEditing)
            {
                int[] equipmentTypes =
                    initialOutfit.ItemTypes
                        .Where(typeId =>
                        {
                            ItemDefinition definition =
                                itemDatabase.Get(typeId);

                            return definition.IsCombatEquipment &&
                                   !EquipmentModuleRules.UsesIndependentSlot(definition) &&
                                   !PlayerInventory.IsAppearanceOnly(definition) &&
                                   !accountSkins.SelectedModelTypes.Contains(typeId);
                        })
                        .ToArray();

                var occupiedSlots = equipmentTypes
                    .SelectMany(typeId =>
                        EquipmentRules.GetOriginalClothingSlots(
                            itemDatabase.Get(typeId)))
                    .ToHashSet();

                int[] appearanceTypes =
                    accountSkins.SelectedModelTypes
                        .Where(typeId =>
                            !EquipmentRules
                                .GetOriginalClothingSlots(
                                    itemDatabase.Get(typeId))
                                .Any(occupiedSlots.Contains))
                        .ToArray();

                initialOutfit = new CharacterOutfit(
                    equipmentTypes
                        .Concat(appearanceTypes)
                        .Distinct()
                        .ToArray(),
                    initialOutfit.WeaponType);
            }

            var parts = characterCatalog.Compose(
                initialOutfit);

            cancellation.Token.ThrowIfCancellationRequested();

            var saved = _savedCamera;

            Vector3 spawnOrigin = spawn?.Position ??
                                  new Vector3(
                                      saved.X,
                                      saved.Y,
                                      saved.Z);

            float spawnYaw = spawn?.Yaw ?? saved.Yaw;

            float maximumGroundY = spawn == null
                ? spawnOrigin.Y
                : spawnOrigin.Y + 0.35f;

            var loaded = await Task.Run(() =>
            {
                cancellation.Token.ThrowIfCancellationRequested();

                var surface = new TerrainSurface(level);

                surface.PreparePlayCollision(
                    assets,
                    cancellation.Token);

                level.Objects?.Preload(
                    spawnOrigin,
                    40,
                    cancellation.Token);

                if (!surface.TryGetGround(
                        spawnOrigin.X,
                        spawnOrigin.Z,
                        maximumGroundY,
                        out float height))
                {
                    throw new InvalidOperationException(
                        spawn == null
                            ? "Камера находится вне Terrain."
                            : $"Под PlayerSpawn '{spawn.Name}' не найдена поверхность.");
                }

                if (spawn != null &&
                    MathF.Abs(height - spawnOrigin.Y) > 0.75f)
                {
                    throw new InvalidOperationException(
                        $"PlayerSpawn '{spawn.Name}' слишком далеко от поверхности.");
                }

                var spawnPosition = new Vector3(
                    spawnOrigin.X,
                    height,
                    spawnOrigin.Z);

                if (!surface.CanOccupy(
                        spawnPosition,
                        1.75f))
                {
                    throw new InvalidOperationException(
                        spawn == null
                            ? "Недостаточно места для персонажа."
                            : $"PlayerSpawn '{spawn.Name}' находится внутри коллизии.");
                }

                var asset = parts == null
                    ? CharacterLoader.Load(
                        assets,
                        cancellation.Token)
                    : CharacterLoader.Load(
                        assets,
                        parts,
                        cancellation.Token);

                cancellation.Token.ThrowIfCancellationRequested();

                var player = new CharacterLocomotion(
                    asset,
                    surface,
                    spawnPosition,
                    spawnYaw);

                return (
                    Asset: asset,
                    Surface: surface,
                    Player: player
                );
            }, cancellation.Token);

            if (cancellation.IsCancellationRequested ||
                !ReferenceEquals(_playLoad, cancellation) ||
                !ReferenceEquals(_renderer, renderer) ||
                !ReferenceEquals(_level, level))
            {
                return;
            }

            renderer.SetCharacter(
                assets,
                loaded.Asset,
                loaded.Player
            );

            _characterAsset = loaded.Asset;
            _player = loaded.Player;
            _surface = loaded.Surface;

            _playerStats = new PlayerStats(
                PlayerStatsSettings.Load(
                    Path.Combine(
                        assets.Root,
                        "ui",
                        "player-stats.json")));

            if (!IsCharacterEditing)
            {
                InitializeInventory(
                    itemDatabase,
                    initialOutfit,
                    accountSkins);

                _lootWorld = new LootWorld(
                    level.Actors,
                    itemDatabase,
                    assets);

                _interactionAudio =
                    new FmodInteractionAudio(
                        assets.Root);
            }

            _sprintExhausted = false;

            PublishCharacterWeaponState();

            _jumpRequested = false;
            _toggleCrouchRequested = false;

            _orbit = new ThirdPersonCamera(spawnYaw);

            // Initialize the camera directly at its valid position.
            // The next frames use smoothed movement.
            _orbit.Update(
                0f,
                _player.CameraAnchor,
                _surface,
                _player.CameraHeight,
                false,
                thirdPersonProfile: _player.CameraProfile
            );

            UpdatePlayCamera();

            if (!IsCharacterEditing &&
                _windowHandle != nint.Zero)
            {
                SetFocus(_windowHandle);
            }

            UpdatePlayMouseCapture();
        }
        catch (OperationCanceledException)
            when (cancellation.IsCancellationRequested)
        {
        }
        catch
        {
            if (ReferenceEquals(_playLoad, cancellation))
            {
                StopPlay();
            }

            throw;
        }
        finally
        {
            if (ReferenceEquals(_playLoad, cancellation))
            {
                _playLoad = null;
            }

            PlayStateChanged?.Invoke();
        }
    }

    public void StopPlay()
    {
        bool active = IsPlaying || IsStarting;
        bool editing = IsCharacterEditing;

        ++_characterEditorVersion;

        _characterChange?.Cancel();

        IsCharacterEditing = false;
        _characterEditorOwnsPlay = false;

        ReleasePlayMouse(true);

        _playLoad?.Cancel();
        _playLoad = null;

        _renderer?.ClearCharacter();

        _orbit = null;
        IsPlayInspecting = false;

        _surface = null;
        _player = null;

        ReleaseWorldLoot();
        ReleaseInventory();

        _playerStats = null;
        _localPlayerProfile = null;
        _sprintExhausted = false;

        PublishCharacterWeaponState();

        _characterAsset = null;

        _jumpRequested = false;
        _aimHeld = false;
        _fireHeld = false;
        _walkToggle = false;
        _toggleCrouchRequested = false;

        _pressedKeys.Clear();

        if (_rotating)
        {
            _rotating = false;
            ReleaseCapture();
        }

        if (active)
        {
            _camera.Restore(_savedCamera);
            CameraChanged?.Invoke(_camera.Pose);
        }

        if (active || editing)
        {
            PlayStateChanged?.Invoke();
        }
    }

    private void UpdatePlayCamera()
    {
        if (IsPlayInspecting ||
            _orbit == null ||
            _surface == null ||
            _player == null)
        {
            _renderer?.SetScopeView(null, 0f);

            _renderer?.SetPlayCameraState(
                0f,
                0f,
                0.78f,
                false);

            return;
        }

        Vector3 position =
            _orbit.CameraPosition;

        _playCamera.Restore(
            new CameraPose(
                position.X,
                position.Y,
                position.Z,
                _orbit.Yaw,
                _orbit.Pitch,
                _camera.Speed,
                _orbit.Roll));

        float fieldOfView =
            UpdateScopeCamera(
                _orbit.FieldOfView);

        _renderer?.SetPlayCameraState(
            _orbit.FirstPersonBlend,
            _orbit.AimBlend,
            fieldOfView,
            !IsCharacterEditing &&
            !_orbit.IsFirstPerson);
    }

    private void UpdatePlayer(float deltaTime)
    {
        if (IsPlayInspecting ||
            _player == null ||
            _orbit == null ||
            _surface == null)
        {
            return;
        }

        if (IsCharacterEditing)
        {
            // Character Editor always uses the third-person view.
            _orbit.SetFirstPerson(false);
            _aimHeld = false;
            _player.Animator.Pose.FirstPersonWeight = 0;
            _player.Animator.Pose.FirstPersonAimBlend = 0;
            _orbit.SetTorsoRoll(0);

            _player.Update(
                deltaTime,
                default,
                _player.Yaw
            );

            _orbit.Update(
                deltaTime,
                _player.CameraAnchor,
                _surface,
                _player.CameraHeight,
                false,
                thirdPersonProfile: _player.CameraProfile
            );

            PublishCharacterWeaponState();

            _jumpRequested = false;
            _toggleCrouchRequested = false;

            return;
        }

        var movement = new Vector2(
            (IsPressed(KeyD) ? 1 : 0) -
            (IsPressed(KeyA) ? 1 : 0),

            (IsPressed(KeyW) ? 1 : 0) -
            (IsPressed(KeyS) ? 1 : 0)
        );

        var input = new CharacterInput(
            movement,
            _walkToggle,
            IsPressed(KeyShift),
            false,
            _jumpRequested,
            _toggleCrouchRequested,
            _aimHeld,
            (IsPressed(KeyQ) ? 1 : 0) -
            (IsPressed(KeyE) ? 1 : 0),
            _fireHeld
        );

        if (IsInventoryOpen || IsItemMovementBlocked)
        {
            input = default;
        }
        else if (IsUsingItem)
        {
            input = input with
            {
                Sprint = false,
                JumpPressed = false
            };
        }

        AnimState previousState = _player.State;

        if (_playerStats != null)
        {
            if (!input.Sprint)
            {
                _sprintExhausted = false;
            }
            else if (!_playerStats.CanSprint)
            {
                _sprintExhausted = true;
            }

            input = input with
            {
                Sprint = input.Sprint &&
                         _playerStats.CanSprint &&
                         !_sprintExhausted,

                JumpPressed = input.JumpPressed &&
                              _playerStats.CanJump
            };

            if (!_playerStats.IsAlive)
            {
                input = default;
            }
        }

        // Character rotation and locomotion remain unchanged.
        _player.Animator.Pose.FirstPersonWeight = _orbit.FirstPersonBlend;
        _player.Animator.Pose.FirstPersonAimBlend = _orbit.AimBlend;
        _player.Update(
            deltaTime,
            input,
            _orbit.Yaw,
            _orbit.Pitch,
            skin: false
        );

        if (_playerStats != null)
        {
            bool wasJumping =
                previousState is AnimState.JumpWaiting
                    or AnimState.JumpTakeoff
                    or AnimState.JumpAir;

            bool startedJump =
                _player.State is AnimState.JumpWaiting
                    or AnimState.JumpTakeoff
                    or AnimState.JumpAir;

            if (input.JumpPressed &&
                !wasJumping &&
                startedJump)
            {
                _playerStats.ConsumeJumpStamina();
            }

            bool sprinting =
                _player.State == AnimState.Sprint &&
                _player.Snapshot.Speed > 0.1f;

            _playerStats.Update(
                deltaTime,
                sprinting,
                _player.Grounded);
        }

        bool aiming = _player.IsAiming;
        _orbit.SetFirstPerson(aiming);

        Vector3? firstPersonEye = _player.TryGetFirstPersonEye(0, out var eye) ? eye : null;
        Vector3? firstPersonAimEye = _player.TryGetFirstPersonEye(1, out var aimEye) ? aimEye : null;
        _orbit.SetTorsoRoll(_player.TorsoRoll);

        _orbit.Update(
            deltaTime,
            _player.CameraAnchor,
            _surface,
            _player.CameraHeight,
            aiming,
            _player.CameraProfile,
            firstPersonEye,
            firstPersonAimEye,
            _player.State == AnimState.Sprint
        );

        UpdateScopeZoom(deltaTime);
        var aimDirection = _orbit.LookDirection;
        var aimOrigin = _player.ViewRayOrigin(_orbit.CameraPosition, aimDirection);
        float aimDistance = 200f;
        if (_surface.RaycastScene(aimOrigin, aimDirection, aimDistance, out float objectDistance))
            aimDistance = objectDistance;
        if (_renderer != null && _renderer.PickTerrain(aimOrigin, aimDirection, out var groundTarget, maximumDistance: aimDistance))
        {
            float groundDistance = Vector3.Dot(groundTarget - aimOrigin, aimDirection);
            if (groundDistance >= 0) aimDistance = MathF.Min(aimDistance, groundDistance);
        }
        _player.UpdateViewPose(aimOrigin + aimDirection * aimDistance, _orbit.FirstPersonBlend, _orbit.AimBlend);

        PublishCharacterWeaponState();

        _jumpRequested = false;
        _toggleCrouchRequested = false;
    }

    private void ReleasePlayerInput()
    {
        _jumpRequested = false;
        _toggleCrouchRequested = false;
        _aimHeld = false;
        _fireHeld = false;

        _player?.ReleaseInput();
        _orbit?.SetTorsoRoll(0);
    }
}
