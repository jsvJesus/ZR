using System.Diagnostics;
using System.Security.Cryptography;
using LiteNetLib;
using MySqlConnector;
using Network.Messages;
using Network.Protocol;
using Network.Security;
using Serilog;
using Server.Accounts;
using Server.Persistence.Repositories;
using Server.Sessions;

namespace Server.Networking;

internal sealed partial class ServerTransport
{
    private const int MaxDatabaseTasks = 128;

    private const double SessionCheckInterval = 2.0;
    private const double SessionCheckDeadline = 6.0;

    private readonly GameTicketRepository? _ticketRepository;

    private readonly CancellationTokenSource
        _authenticationShutdown = new();

    private readonly HashSet<Task> _databaseTasks = new();

    private void PrepareAuthentication(
        NetworkSession session,
        ClientHello message,
        byte[] packet,
        ServerHello response)
    {
        if (session.IsolatedDevelopment)
        {
            if (!string.IsNullOrEmpty(message.TicketId) ||
                message.EphemeralPublicKey?.Length != 0)
            {
                throw new InvalidDataException(
                    "Invalid development handshake.");
            }

            byte[] transcript =
                SessionAuthentication.Transcript(
                    packet,
                    response);

            session.AuthenticationTranscript =
                transcript;

            response.Proof =
                SessionAuthentication.Proof(
                    _developmentKey!,
                    transcript,
                    server: true);

            return;
        }

        if (!Guid.TryParseExact(
                message.TicketId,
                "D",
                out Guid ticketId) ||
            ticketId == Guid.Empty)
        {
            throw new InvalidDataException(
                "Invalid game ticket ID.");
        }

        using ECDiffieHellman ephemeralKey =
            GameKeyExchange.Create();

        response.EphemeralPublicKey =
            ephemeralKey.ExportSubjectPublicKeyInfo();

        byte[] accountTranscript =
            SessionAuthentication.Transcript(
                packet,
                response);

        byte[] ticketSecret =
            GameTicketKeys.Derive(ticketId);

        try
        {
            session.TicketId =
                ticketId.ToString("D");

            session.TicketHash =
                SHA256.HashData(ticketSecret);

            session.AuthenticationTranscript =
                accountTranscript;

            session.HandshakeKey =
                GameKeyExchange.Derive(
                    ephemeralKey,
                    message.EphemeralPublicKey,
                    ticketSecret,
                    accountTranscript);

            response.Proof =
                SessionAuthentication.Proof(
                    session.HandshakeKey,
                    accountTranscript,
                    server: true);

            session.Cipher = new SessionCipher(
                session.HandshakeKey,
                accountTranscript,
                client: false);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(
                ticketSecret);
        }
    }

    private void HandleAuthentication(
        NetPeer peer,
        NetworkSession session,
        ClientAuthenticate request)
    {
        byte[] transcript =
            session.AuthenticationTranscript!;

        byte[] key = session.IsolatedDevelopment
            ? _developmentKey!
            : session.HandshakeKey!;

        if (!SessionAuthentication.VerifyProof(
                key,
                transcript,
                request.Proof,
                server: false))
        {
            RejectPeer(
                peer,
                "Session authentication failed.");

            return;
        }

        if (session.IsolatedDevelopment)
        {
            session.Cipher = new SessionCipher(
                key,
                transcript,
                client: false);

            AcceptSession(peer, session);

            return;
        }

        if (_databaseTasks.Count >= MaxDatabaseTasks ||
            session.AuthenticationTask is not null)
        {
            RejectPeer(
                peer,
                "Authentication service is busy.");

            return;
        }

        string ticketId = session.TicketId!;

        byte[] ticketHash =
            session.TicketHash!.ToArray();

        session.ClearHandshakeSecrets();

        session.AuthenticationTask =
            RunDatabaseWorkAsync<GameAuthenticationResult?>(
                async cancellationToken =>
                {
                    try
                    {
                        GameIdentity? identity =
                            await _ticketRepository!.ConsumeAsync(
                                ticketId,
                                ticketHash,
                                cancellationToken);

                        if (identity is null)
                        {
                            return null;
                        }

                        AccountEntitlements? entitlements =
                            await _ticketRepository.ReadAccountEntitlementsAsync(
                                identity.AccountId,
                                cancellationToken);

                        if (entitlements is null)
                        {
                            return null;
                        }

                        bool acquired =
                            await _ticketRepository.AcquireLeaseAsync(
                                identity.AccountId,
                                identity.TicketId,
                                cancellationToken);

                        if (!acquired)
                        {
                            bool valid =
                                await _ticketRepository.IsSessionValidAsync(
                                    identity,
                                    cancellationToken);

                            return valid
                                ? new GameAuthenticationResult(
                                    Identity: null,
                                    Duplicate: true)
                                : null;
                        }

                        return new GameAuthenticationResult(
                            Identity: identity,
                            Duplicate: false,
                            Entitlements: entitlements);
                    }
                    finally
                    {
                        CryptographicOperations.ZeroMemory(
                            ticketHash);
                    }
                },
                null);
    }

    private void PollAuthentication()
    {
        _databaseTasks.RemoveWhere(
            task => task.IsCompleted);

        if (_settings.IsolatedDevelopment)
        {
            return;
        }

        foreach ((NetPeer peer, NetworkSession session)
                 in _sessions.ToArray())
        {
            if (!session.HandshakeCompleted)
            {
                Task<GameAuthenticationResult?>? authentication =
                    session.AuthenticationTask;

                if (authentication is null ||
                    !authentication.IsCompleted)
                {
                    continue;
                }

                if (IsSessionExpired(session) ||
                    !authentication.IsCompletedSuccessfully ||
                    authentication.Result is not { } result)
                {
                    RejectPeer(
                        peer,
                        "Game ticket rejected.");

                    continue;
                }

                if (result.Duplicate)
                {
                    RejectPeer(
                        peer,
                        "Account is already connected.");

                    continue;
                }

                if (result.Identity is not { } identity)
                {
                    RejectPeer(
                        peer,
                        "Game authentication failed.");

                    continue;
                }

                session.Identity = identity;

                if (result.Entitlements is not { } entitlements)
                {
                    RejectPeer(
                        peer,
                        "Account access is unavailable.");

                    continue;
                }

                session.Entitlements = entitlements;
                session.AuthenticationTask = null;

                AcceptSession(
                    peer,
                    session);

                continue;
            }

            double elapsed = Stopwatch
                .GetElapsedTime(
                    session.LastVerifiedTimestamp)
                .TotalSeconds;

            if (elapsed >= SessionCheckDeadline)
            {
                RejectPeer(
                    peer,
                    "Account session validation timed out.");

                continue;
            }

            Task<AccountEntitlements?>? validation =
                session.ValidationTask;

            if (validation is not null &&
                validation.IsCompleted)
            {
                session.ValidationTask = null;

                if (!validation.IsCompletedSuccessfully ||
                    validation.Result is not { } entitlements)
                {
                    RejectPeer(
                        peer,
                        "Account session or ownership is no longer valid.");

                    continue;
                }

                session.Entitlements = entitlements;

                session.LastVerifiedTimestamp =
                    session.ValidationStartedTimestamp;

                elapsed = Stopwatch
                    .GetElapsedTime(
                        session.LastVerifiedTimestamp)
                    .TotalSeconds;
            }

            if (session.ValidationTask is null &&
                elapsed >= SessionCheckInterval &&
                _databaseTasks.Count < MaxDatabaseTasks)
            {
                GameIdentity identity =
                    session.Identity!;

                session.ValidationStartedTimestamp =
                    Stopwatch.GetTimestamp();

                session.ValidationTask =
                    RunDatabaseWorkAsync<AccountEntitlements?>(
                        async cancellationToken =>
                        {
                            bool valid =
                                await _ticketRepository!.IsSessionValidAsync(
                                    identity,
                                    cancellationToken);

                            if (!valid)
                            {
                                return null;
                            }

                            bool renewed =
                                await _ticketRepository.RenewLeaseAsync(
                                    identity.AccountId,
                                    identity.TicketId,
                                    cancellationToken);

                            if (!renewed)
                            {
                                return null;
                            }

                            return await _ticketRepository.ReadAccountEntitlementsAsync(
                                identity.AccountId,
                                cancellationToken);
                        },
                        null);
            }
        }
    }

    private Task<T> RunDatabaseWorkAsync<T>(
        Func<CancellationToken, Task<T>> work,
        T failureResult)
    {
        CancellationToken shutdownToken =
            _authenticationShutdown.Token;

        Task<T> task = Task.Run(async () =>
        {
            using CancellationTokenSource timeout =
                CancellationTokenSource.CreateLinkedTokenSource(
                    shutdownToken);

            timeout.CancelAfter(
                TimeSpan.FromSeconds(4));

            try
            {
                return await work(timeout.Token);
            }
            catch (OperationCanceledException)
            {
                return failureResult;
            }
            catch (MySqlException exception)
            {
                if (exception.Number == 1142)
                {
                    Log.Error(
                        "Game database permission denied. Error: {ErrorCode}. Details: {ErrorMessage}",
                        exception.Number,
                        exception.Message);
                }
                else
                {
                    Log.Warning(
                        "Game database operation failed. Error: {ErrorCode}",
                        exception.Number);
                }

                return failureResult;
            }
            catch (Exception exception)
            {
                Log.Error(
                    "Game authentication operation failed: {ErrorType}",
                    exception.GetType().Name);

                return failureResult;
            }
        });

        _databaseTasks.Add(task);

        return task;
    }

    private void AcceptSession(
        NetPeer peer,
        NetworkSession session)
    {
        session.CompleteHandshake();

        SendProtected(
            peer,
            session,
            PacketCodec.Encode(new SessionAccepted
            {
                SessionId = session.Id.ToString("N"),

                DisplayName = session.DisplayName,

                IsolatedDevelopment =
                    session.IsolatedDevelopment,

                Access = session.Entitlements?.ToNetwork()
            }));

        _statusDirty = true;

        Log.Information(
            "Handshake accepted: Peer {PeerId}, Session {SessionId}, " +
            "Account {AccountId}, Development {Development}",
            peer.Id,
            session.Id,
            session.AccountId,
            session.IsolatedDevelopment);
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            Dispose();
        }
        finally
        {
            try
            {
                await Task.WhenAll(_databaseTasks);
            }
            finally
            {
                _databaseTasks.Clear();

                _authenticationShutdown.Dispose();
            }
        }
    }
}
