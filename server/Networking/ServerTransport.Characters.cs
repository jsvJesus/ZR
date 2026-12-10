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
            CharacterCreateRequest? creation)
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
                _characterRepository is null ||
                session.CharacterTask is not null ||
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

            GameIdentity identity = session.Identity!;

            session.CharacterTask = RunDatabaseWorkAsync(
                async cancellationToken =>
                {
                    bool sessionValid =
                        await _ticketRepository!.IsSessionValidAsync(
                            identity,
                            cancellationToken);

                    if (!sessionValid)
                    {
                        return CharacterRepository.Failure(
                            requestId,
                            "unavailable");
                    }

                    if (creation is not null)
                    {
                        return await _characterRepository.CreateAsync(
                            accountId,
                            creation,
                            cancellationToken,
                            identity.TicketId);
                    }

                    ServerPlayerProfile? profile =
                        await _characterRepository.FindAsync(
                            accountId,
                            cancellationToken);

                    return new CharacterProfileResult
                    {
                        RequestId = requestId,
                        Success = true,
                        Character = profile?.ToNetwork()
                    };
                },
                CharacterRepository.Failure(
                    requestId,
                    "unavailable"));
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
            foreach ((NetPeer peer, NetworkSession session) in _sessions)
            {
                Task<CharacterProfileResult>? task =
                    session.CharacterTask;

                if (!session.HandshakeCompleted ||
                    task is null ||
                    !task.IsCompleted)
                {
                    continue;
                }

                session.CharacterTask = null;

                CharacterProfileResult result =
                    task.IsCompletedSuccessfully
                        ? task.Result
                        : CharacterRepository.Failure(
                            session.LastCharacterRequestId,
                            "unavailable");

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
