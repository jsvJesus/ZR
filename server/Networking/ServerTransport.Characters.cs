using LiteNetLib;
using Network.Characters;
using Network.Messages;
using Network.Protocol;
using Serilog;
using Server.Characters;
using Server.Persistence.Repositories;
using Server.Sessions;

namespace Server.Networking
{
    internal sealed partial class ServerTransport
    {
        private readonly CharacterRepository? _characterRepository;

        private void HandleCharacterRequest(
            NetPeer peer,
            NetworkSession session,
            int requestId,
            CharacterCreateRequest? creation,
            bool updateAppearance = false)
        {
            if (requestId <= session.LastCharacterRequestId ||
                requestId <= 0)
            {
                RejectPeer(
                    peer,
                    "Invalid character request sequence.");

                return;
            }

            session.LastCharacterRequestId = requestId;

            if (session.IsolatedDevelopment)
            {
                SendCharacterFailure(
                    peer,
                    session,
                    requestId,
                    "development_unavailable");

                return;
            }

            if (session.AccountId is not { } accountId ||
                session.Identity is not { } identity ||
                _characterRepository is null ||
                session.CharacterTask is not null ||
                session.SaveBuffer?.IsSaving == true ||
                session.SaveBuffer?.Failed == true ||
                _databaseTasks.Count >= MaxDatabaseTasks ||
                !session.CharacterRate.TryAccept())
            {
                SendCharacterFailure(
                    peer,
                    session,
                    requestId,
                    "unavailable");

                return;
            }

            if (creation is not null &&
                !CharacterCreationRules.TryValidate(
                    creation,
                    out string errorCode))
            {
                SendCharacterFailure(
                    peer,
                    session,
                    requestId,
                    errorCode);

                return;
            }

            ServerPlayerProfile? cachedProfile =
                session.SaveBuffer?.Profile;

            if (updateAppearance)
            {
                if (creation is null ||
                    cachedProfile is null ||
                    session.SaveBuffer?.IsDirty != false)
                {
                    SendCharacterFailure(
                        peer,
                        session,
                        requestId,
                        "unavailable");

                    return;
                }

                if (creation.Name != cachedProfile.Name ||
                    creation.FactionId != cachedProfile.FactionId ||
                    creation.ExpectedRevision != cachedProfile.Revision)
                {
                    SendCharacterFailure(
                        peer,
                        session,
                        requestId,
                        "invalid_appearance");

                    return;
                }
            }

            CharacterLoadResult failure = new(
                CharacterRepository.Failure(
                    requestId,
                    "unavailable"),
                null);

            session.CharacterTaskRequestId = requestId;

            session.CharacterAppearanceUpdatePending =
                updateAppearance;

            session.CharacterTask = RunDatabaseWorkAsync(
                async cancellationToken =>
                {
                    bool sessionValid =
                        await _ticketRepository!.IsSessionValidAsync(
                            identity,
                            cancellationToken);

                    if (!sessionValid)
                    {
                        return failure;
                    }

                    if (updateAppearance)
                    {
                        CharacterPersistenceSnapshot? updated =
                            await _characterRepository.UpdateAppearanceAsync(
                                accountId,
                                cachedProfile!.Id,
                                creation!,
                                identity.TicketId,
                                cancellationToken);

                        if (updated is null)
                        {
                            return failure;
                        }

                        return new CharacterLoadResult(
                            new CharacterProfileResult
                            {
                                RequestId = requestId,
                                Success = true,
                                Character =
                                    updated.Profile.ToNetwork()
                            },
                            updated);
                    }

                    if (creation is not null)
                    {
                        if (cachedProfile is not null)
                        {
                            return new CharacterLoadResult(
                                CharacterRepository.Failure(
                                    requestId,
                                    "character_exists"),
                                null);
                        }

                        CharacterProfileResult created =
                            await _characterRepository.CreateAsync(
                                accountId,
                                creation,
                                cancellationToken,
                                identity.TicketId);

                        if (!created.Success)
                        {
                            return new CharacterLoadResult(
                                created,
                                null);
                        }

                        CharacterPersistenceSnapshot? createdSnapshot =
                            await _characterRepository.LoadPersistenceAsync(
                                accountId,
                                cancellationToken);

                        if (createdSnapshot is null ||
                            createdSnapshot.CharacterId !=
                                created.Character?.Id)
                        {
                            return failure;
                        }

                        return new CharacterLoadResult(
                            new CharacterProfileResult
                            {
                                RequestId = requestId,
                                Success = true,
                                Character =
                                    createdSnapshot.Profile.ToNetwork()
                            },
                            createdSnapshot);
                    }

                    if (cachedProfile is not null)
                    {
                        return new CharacterLoadResult(
                            new CharacterProfileResult
                            {
                                RequestId = requestId,
                                Success = true,
                                Character =
                                    cachedProfile.ToNetwork()
                            },
                            null);
                    }

                    CharacterPersistenceSnapshot? snapshot =
                        await _characterRepository.LoadPersistenceAsync(
                            accountId,
                            cancellationToken);

                    return new CharacterLoadResult(
                        new CharacterProfileResult
                        {
                            RequestId = requestId,
                            Success = true,
                            Character =
                                snapshot?.Profile.ToNetwork()
                        },
                        snapshot);
                },
                failure);
        }

        private static void SendCharacterFailure(
            NetPeer peer,
            NetworkSession session,
            int requestId,
            string errorCode)
        {
            CharacterProfileResult result =
                CharacterRepository.Failure(
                    requestId,
                    errorCode);

            SendProtected(
                peer,
                session,
                PacketCodec.Encode(result));
        }

        private void PollCharacters()
        {
            foreach ((NetPeer peer, NetworkSession session)
                     in _sessions.ToArray())
            {
                Task<CharacterLoadResult>? task =
                    session.CharacterTask;

                if (!session.HandshakeCompleted ||
                    task is null ||
                    !task.IsCompleted)
                {
                    continue;
                }

                bool appearanceUpdate =
                    session.CharacterAppearanceUpdatePending;

                session.CharacterTask = null;
                session.CharacterAppearanceUpdatePending = false;

                CharacterLoadResult loaded =
                    task.IsCompletedSuccessfully
                        ? task.Result
                        : new CharacterLoadResult(
                            CharacterRepository.Failure(
                                session.CharacterTaskRequestId,
                                "unavailable"),
                            null);

                CharacterProfileResult result =
                    loaded.Response;

                if (appearanceUpdate &&
                    (!result.Success ||
                     loaded.Snapshot is null))
                {
                    RejectPeer(
                        peer,
                        "Character appearance save could not be confirmed. Reconnect required.");

                    continue;
                }

                if (result.Success &&
                    loaded.Snapshot is { } snapshot &&
                    (session.SaveBuffer is null ||
                     appearanceUpdate))
                {
                    session.SaveBuffer =
                        new CharacterSaveBuffer(snapshot);

                    if (appearanceUpdate)
                    {
                        Log.Information(
                            "Character appearance updated: " +
                            "Character {CharacterId}, " +
                            "Account {AccountId}, Revision {Revision}",
                            snapshot.CharacterId,
                            snapshot.AccountId,
                            snapshot.Revision);
                    }
                    else
                    {
                        Log.Information(
                            "Character loaded into session: " +
                            "Character {CharacterId}, " +
                            "Account {AccountId}, Revision {Revision}",
                            snapshot.CharacterId,
                            snapshot.AccountId,
                            snapshot.Revision);
                    }
                }

                byte[] packet;

                try
                {
                    packet = PacketCodec.Encode(result);
                }
                catch (InvalidDataException exception)
                {
                    Log.Warning(
                        exception,
                        "Character profile encoding failed for session {SessionId}",
                        session.Id);

                    if (appearanceUpdate)
                    {
                        RejectPeer(
                            peer,
                            "Character profile synchronization failed.");

                        continue;
                    }

                    packet = PacketCodec.Encode(
                        CharacterRepository.Failure(
                            result.RequestId,
                            "unavailable"));
                }

                SendProtected(
                    peer,
                    session,
                    packet);
            }
        }
    }
}
