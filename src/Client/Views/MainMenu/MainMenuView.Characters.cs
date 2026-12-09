using System.Diagnostics;
using Network.Characters;
using Network.Client;
using Network.Messages;
using Runtime.UI.MainMenu;
using Client.Loading;
using ZoneReborn.World.Characters;
using ZoneReborn.World.Characters.Customization;

namespace Client.Views.MainMenu;

internal sealed partial class MainMenuView
{
    private readonly MenuResources _resources;
    private readonly CreationFaction[] _creationCatalog = CharacterCreationCatalog.Build();
    private ClientConnection? _connection;
    private CharacterProfile? _knownCharacter;
    private CancellationTokenSource? _appearanceCancellation;
    private Task<CharacterAsset>? _appearanceBuild;
    private string? _appearanceKey;

    private void SynchronizeCharacter(ClientConnection connection)
    {
        _connection = connection;
        CharacterProfile? character = connection.Character;
        CreationFaction? faction = _creationCatalog.FirstOrDefault(item => item.Id == character?.FactionId);
        _state = _state with
        {
            CharacterLoaded = connection.CharacterLoaded,
            CharacterPending = connection.CharacterRequestPending,
            CharacterError = connection.CharacterError,
            CharacterRevision = connection.CharacterRevision,
            Player = character == null ? null : new MainMenuPlayer(
                Name: character.Name, Level: character.Level, Experience: character.Experience,
                Silver: character.Credits, Gold: character.Gold,
                Faction: new MainMenuFaction(Name: _state.Language == "ru" ? faction?.Name.Ru : faction?.Name.En))
        };
        if (!ReferenceEquals(character, _knownCharacter))
        {
            _knownCharacter = character;
            if (character == null)
            {
                CancelAppearanceBuild();
                _appearanceKey = null;
                _state = _state with { PreviewBusy = false, PreviewError = null, PreviewKey = null };
                _sceneRenderer.SetCharacter(null);
            }
            else BeginAppearanceBuild(Selection(character));
        }
    }

    private void ProcessCharacterCommands()
    {
        if (_browser.TakeCharacterRefreshRequest() &&
            _state.Error is null &&
            _connection is { IsConnected: true } activeConnection)
        {
            activeConnection.RequestCharacterProfile();
        }

        if (_browser.TakePreviewClearRequest() &&
            _knownCharacter is null)
        {
            CancelAppearanceBuild();

            _appearanceKey = null;

            _state = _state with
            {
                PreviewBusy = false,
                PreviewError = null,
                PreviewKey = null
            };

            _sceneRenderer.SetCharacter(null);
        }

        bool offline =
            !_state.Connected &&
            !_state.Connecting;

        bool canPreview =
            offline ||
            _connection is
            {
                IsConnected: true,
                CharacterLoaded: true
            };

        CharacterCreateRequest? preview =
            _browser.TakeCharacterPreview();

        if (preview is not null &&
            _state.Error is null &&
            _knownCharacter is null &&
            canPreview)
        {
            BeginAppearanceBuild(preview);
        }

        if (_appearanceBuild is { IsCompleted: true } completed)
        {
            _appearanceBuild = null;

            _appearanceCancellation?.Dispose();
            _appearanceCancellation = null;

            try
            {
                _sceneRenderer.SetCharacter(
                    completed.GetAwaiter().GetResult());

                _state = _state with
                {
                    PreviewBusy = false,
                    PreviewError = null
                };
            }
            catch (OperationCanceledException)
            {
                _state = _state with
                {
                    PreviewBusy = false
                };
            }
            catch (Exception exception)
            {
                LogAppearanceError(exception);

                _state = _state with
                {
                    PreviewBusy = false,
                    PreviewError = "preview_failed"
                };
            }
        }

        CharacterCreateRequest? create =
            _browser.TakeCharacterCreate();

        if (create is not null &&
            _knownCharacter is null &&
            _appearanceKey is not null &&
            !_state.PreviewBusy &&
            _state.PreviewError is null &&
            _state.Error is null &&
            _connection is
            {
                IsConnected: true,
                CharacterLoaded: true
            } connection)
        {
            connection.CreateCharacter(create);
        }
    }

    private void BeginAppearanceBuild(CharacterCreateRequest selection)
    {
        // The preview name is temporary and never creates or modifies a server character.
        var validation = new CharacterCreateRequest
        {
            Name = "Preview", FactionId = selection.FactionId,
            TorsoType = selection.TorsoType, LegsType = selection.LegsType, BootsType = selection.BootsType,
            TorsoColor = selection.TorsoColor, LegsColor = selection.LegsColor, BootsColor = selection.BootsColor
        };
        if (!CharacterCreationRules.TryValidate(validation, out _)) return;
        string key = $"{validation.FactionId}:{validation.TorsoType}:{validation.LegsType}:{validation.BootsType}:" +
                     $"{validation.TorsoColor}:{validation.LegsColor}:{validation.BootsColor}";
        if (key == _appearanceKey && (_appearanceBuild != null || _state.PreviewError == null)) return;

        CancelAppearanceBuild();
        _appearanceKey = key;
        _appearanceCancellation = new CancellationTokenSource();
        CancellationToken token = _appearanceCancellation.Token;
        _state = _state with { PreviewBusy = true, PreviewError = null, PreviewKey = key };
        _appearanceBuild = Task.Run(() => StarterAppearanceBuilder.Build(
            _resources.Assets, _resources.Equipment, _resources.DefaultCharacter,
            validation.TorsoType, validation.LegsType, validation.BootsType,
            validation.TorsoColor, validation.LegsColor, validation.BootsColor, token), token);
    }

    private void CancelAppearanceBuild()
    {
        CancellationTokenSource? cancellation = _appearanceCancellation;
        Task<CharacterAsset>? build = _appearanceBuild;
        _appearanceCancellation = null;
        _appearanceBuild = null;
        if (cancellation == null) return;
        cancellation.Cancel();
        if (build == null) cancellation.Dispose();
        else _ = build.ContinueWith(task =>
        {
            _ = task.Exception;
            cancellation.Dispose();
        }, TaskScheduler.Default);
    }

    private static CharacterCreateRequest Selection(CharacterProfile character) => new()
    {
        Name = character.Name, FactionId = character.FactionId,
        TorsoType = character.TorsoType, LegsType = character.LegsType, BootsType = character.BootsType,
        TorsoColor = character.TorsoColor, LegsColor = character.LegsColor, BootsColor = character.BootsColor
    };
}
