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

    private void SynchronizeCharacter(
        ClientConnection connection)
    {
        _connection = connection;

        CharacterProfile? character =
            connection.Character;

        _state = _state with
        {
            CharacterLoaded =
            connection.CharacterLoaded,

            CharacterPending =
            connection.CharacterRequestPending,

            CharacterError =
            connection.CharacterError,

            CharacterRevision =
            connection.CharacterRevision,

            AppearanceProfile =
            character,

            Player = character is null
                ? null
                : new MainMenuPlayer(
                    Name: character.Name,
                    Level: character.Level,
                    Experience: character.Experience,
                    Silver: character.Credits,
                    Gold: character.Gold,
                    Faction: BuildFactionState(character))
        };

        if (ReferenceEquals(
                character,
                _knownCharacter))
        {
            return;
        }

        _knownCharacter = character;

        if (character is null)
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

            return;
        }

        BeginAppearanceBuild(
            Selection(character));
    }

    private MainMenuFaction BuildFactionState(
        CharacterProfile character)
    {
        CreationFaction faction =
            _creationCatalog.FirstOrDefault(
                item => item.Id == character.FactionId)
            ?? throw new InvalidDataException(
                $"Unknown faction '{character.FactionId}'.");

        FactionRankDefinition rank =
            FactionProgressRules.GetRank(
                character.FactionPrestige);

        FactionRankDefinition? nextRank =
            FactionProgressRules.GetNextRank(
                character.FactionPrestige);

        FactionReputationDefinition reputation =
            FactionProgressRules.GetReputation(
                character.FactionReputation);

        return new MainMenuFaction(
            Name: _state.Language == "ru"
                ? faction.Name.Ru
                : faction.Name.En,

            Rank: rank.LocalizationKey,

            Stage: rank.Stage,

            Prestige: character.FactionPrestige,

            PrestigeRequired:
            nextRank?.RequiredPrestige,

            Id: character.FactionId,

            Reputation:
            character.FactionReputation,

            ReputationKey:
            reputation.LocalizationKey,

            CurrentRankPrestige:
            rank.RequiredPrestige,

            NextRank:
            nextRank?.LocalizationKey,

            MaxStage:
            FactionProgressRules.MaxStage);
    }

    private static string GetAppearanceKey(
        CharacterCreateRequest selection)
    {
        return
            $"{selection.FactionId}:" +
            $"{selection.TorsoType}:" +
            $"{selection.LegsType}:" +
            $"{selection.BootsType}:" +
            $"{selection.TorsoColor}:" +
            $"{selection.LegsColor}:" +
            $"{selection.BootsColor}:" +
            $"{selection.HairType}:" +
            $"{selection.BeardType}:" +
            $"{selection.MustacheType}:" +
            $"{selection.HairColor}:" +
            $"{selection.FaceShape}:" +
            $"{selection.SkinColor}:" +
            $"{selection.EyeColor}";
    }

    private void ProcessCharacterCommands()
    {
        if (_browser.TakeCharacterRefreshRequest() &&
            _state.Error is null)
        {
            _connection?.RequestCharacterProfile();
        }

        if (_browser.TakePreviewClearRequest())
        {
            if (_knownCharacter is { } character)
            {
                BeginAppearanceBuild(
                    Selection(character));
            }
            else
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
        }

        CharacterCreateRequest? preview =
            _browser.TakeCharacterPreview();

        if (preview is not null &&
            _state.Error is null &&
            _connection is
            {
                IsConnected: true,
                CharacterLoaded: true,
                CharacterRequestPending: false
            })
        {
            if (_knownCharacter is null ||
                (_knownCharacter.FactionId == preview.FactionId &&
                 _knownCharacter.Name == preview.Name))
            {
                BeginAppearanceBuild(preview);
            }
        }

        if (_appearanceBuild is { IsCompleted: true } completed)
        {
            _appearanceBuild = null;

            _appearanceCancellation?.Dispose();
            _appearanceCancellation = null;

            try
            {
                CharacterAsset character =
                    completed.GetAwaiter().GetResult();

                _sceneRenderer.SetCharacter(character);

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

        if (create is not null)
        {
            if (_knownCharacter is null &&
                CanSubmitAppearance(create))
            {
                _connection!.CreateCharacter(create);
            }
            else
            {
                _state = _state with
                {
                    PreviewError = "invalid_appearance"
                };
            }
        }

        CharacterCreateRequest? update =
            _browser.TakeAppearanceUpdate();

        if (update is not null)
        {
            if (_knownCharacter is not null &&
                CanSubmitAppearance(update))
            {
                _connection!.UpdateCharacterAppearance(
                    update);
            }
            else
            {
                _state = _state with
                {
                    PreviewError = "invalid_appearance"
                };
            }
        }
    }

    private bool CanSubmitAppearance(
        CharacterCreateRequest request)
    {
        return _connection is
               {
                   IsConnected: true,
                   CharacterLoaded: true,
                   CharacterRequestPending: false
               } &&
               _appearanceKey is not null &&
               _appearanceKey == GetAppearanceKey(request) &&
               !_state.PreviewBusy &&
               _state.PreviewError is null &&
               _state.Error is null;
    }

    private void BeginAppearanceBuild(
        CharacterCreateRequest selection)
    {
        var validation = new CharacterCreateRequest
        {
            Name = "Preview",

            FactionId = selection.FactionId,

            TorsoType = selection.TorsoType,
            LegsType = selection.LegsType,
            BootsType = selection.BootsType,

            TorsoColor = selection.TorsoColor,
            LegsColor = selection.LegsColor,
            BootsColor = selection.BootsColor,

            HairType = selection.HairType,
            BeardType = selection.BeardType,
            MustacheType = selection.MustacheType,
            HairColor = selection.HairColor,

            FaceShape = selection.FaceShape,
            SkinColor = selection.SkinColor,
            EyeColor = selection.EyeColor
        };

        if (!CharacterCreationRules.TryValidate(
                validation,
                out _))
        {
            CancelAppearanceBuild();

            _appearanceKey = null;

            _state = _state with
            {
                PreviewBusy = false,
                PreviewError = "invalid_appearance",
                PreviewKey = null
            };

            return;
        }

        string key = GetAppearanceKey(
            validation);

        if (key == _appearanceKey &&
            (_appearanceBuild is not null ||
             _state.PreviewError is null))
        {
            return;
        }

        CancelAppearanceBuild();

        _appearanceKey = key;

        _appearanceCancellation =
            new CancellationTokenSource();

        CancellationToken token =
            _appearanceCancellation.Token;

        _state = _state with
        {
            PreviewBusy = true,
            PreviewError = null,
            PreviewKey = key
        };

        _appearanceBuild = Task.Run(
            () =>
            {
                token.ThrowIfCancellationRequested();

                CharacterPartSelection[] faceParts =
                    CharacterFaceCatalog.BuildParts(
                        validation);

                var hairColor =
                    CharacterFaceCatalog.GetHairColor(
                        validation.HairColor);

                CharacterAsset character =
                    StarterAppearanceBuilder.Build(
                        _resources.Assets,
                        _resources.Equipment,
                        _resources.DefaultCharacter,

                        validation.TorsoType,
                        validation.LegsType,
                        validation.BootsType,

                        validation.TorsoColor,
                        validation.LegsColor,
                        validation.BootsColor,

                        token,
                        faceParts,
                        hairColor);

                return CharacterFaceDetails.Apply(
                    _resources.Assets,
                    character,
                    validation,
                    token);
            },
            token);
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

    private static CharacterCreateRequest Selection(
        CharacterProfile character)
    {
        return new CharacterCreateRequest
        {
            Name = character.Name,

            FactionId = character.FactionId,

            TorsoType = character.TorsoType,
            LegsType = character.LegsType,
            BootsType = character.BootsType,

            TorsoColor = character.TorsoColor,
            LegsColor = character.LegsColor,
            BootsColor = character.BootsColor,

            HairType = character.HairType,
            BeardType = character.BeardType,
            MustacheType = character.MustacheType,
            HairColor = character.HairColor,

            FaceShape = character.FaceShape,
            SkinColor = character.SkinColor,
            EyeColor = character.EyeColor
        };
    }
}
