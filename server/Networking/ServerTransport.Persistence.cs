using LiteNetLib;
using Server.Characters;
using Server.Sessions;

namespace Server.Networking
{
    internal sealed partial class ServerTransport
    {
        private void PollPersistence()
        {
            if (_settings.IsolatedDevelopment ||
                _characterRepository is null)
            {
                return;
            }

            foreach ((NetPeer peer, NetworkSession session)
                     in _sessions.ToArray())
            {
                if (!session.HandshakeCompleted ||
                    session.SaveBuffer is not { } buffer ||
                    session.LeaseOwnerId is not { } ownerId)
                {
                    continue;
                }

                CharacterSaveResult result =
                    buffer.Complete();

                if (result == CharacterSaveResult.Failed)
                {
                    RejectPeer(
                        peer,
                        "Character persistence failed. Reconnect required.");

                    continue;
                }

                if (session.CharacterTask is not null ||
                    _databaseTasks.Count >= MaxDatabaseTasks ||
                    !buffer.IsAutoSaveDue)
                {
                    continue;
                }

                Task<long?>? save =
                    buffer.StartAutoSave(
                        _characterRepository,
                        ownerId);

                if (save is not null)
                {
                    _databaseTasks.Add(save);
                }
            }
        }
    }
}
