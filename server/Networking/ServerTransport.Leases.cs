using Serilog;
using Server.Persistence.Repositories;
using Server.Sessions;

namespace Server.Networking
{
    internal sealed partial class ServerTransport
    {
        private void ReleaseSession(
            NetworkSession session)
        {
            if (session.IsolatedDevelopment)
            {
                session.Dispose();

                return;
            }

            GameIdentity? identity =
                session.Identity;

            Task<GameAuthenticationResult?>? authentication =
                session.AuthenticationTask;

            Task? validation =
                session.ValidationTask;

            Task? character =
                session.CharacterTask;

            Guid sessionId =
                session.Id;

            session.Dispose();

            if (identity is null &&
                authentication is null)
            {
                return;
            }

            Task cleanup = Task.Run(
                async () =>
                {
                    Task[] pending =
                        new Task?[]
                        {
                            authentication,
                            validation,
                            character
                        }
                        .OfType<Task>()
                        .ToArray();

                    try
                    {
                        await Task.WhenAll(pending);
                    }
                    catch (Exception exception)
                    {
                        Log.Warning(
                            "Pending session operation failed: {SessionId}, {ErrorType}",
                            sessionId,
                            exception.GetType().Name);
                    }

                    GameIdentity? owner = identity;

                    if (owner is null &&
                        authentication is
                        {
                            IsCompletedSuccessfully: true
                        })
                    {
                        owner =
                            authentication.Result?.Identity;
                    }

                    if (owner is null)
                    {
                        return;
                    }

                    try
                    {
                        using CancellationTokenSource timeout =
                            new(TimeSpan.FromSeconds(4));

                        bool released =
                            await _ticketRepository!.ReleaseLeaseAsync(
                                owner.AccountId,
                                owner.TicketId,
                                timeout.Token);

                        if (released)
                        {
                            Log.Information(
                                "Game account released: Account {AccountId}, Session {SessionId}",
                                owner.AccountId,
                                sessionId);
                        }
                    }
                    catch (Exception exception)
                    {
                        Log.Warning(
                            "Game account release failed: Account {AccountId}, {ErrorType}. Lease will expire automatically.",
                            owner.AccountId,
                            exception.GetType().Name);
                    }
                });

            _databaseTasks.Add(cleanup);
        }
    }
}
