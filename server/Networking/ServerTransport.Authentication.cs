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
            RunDatabaseWorkAsync<GameIdentity?>(
                async cancellationToken =>
                {
                    try
                    {
                        return await _ticketRepository!.ConsumeAsync(
                            ticketId,
                            ticketHash,
                            cancellationToken);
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

        foreach (var pair in _sessions.ToArray())
        {
            NetPeer peer = pair.Key;
            NetworkSession session = pair.Value;

            if (!session.HandshakeCompleted)
            {
                Task<GameIdentity?>? authentication =
                    session.AuthenticationTask;

                if (authentication is null ||
                    !authentication.IsCompleted)
                {
                    continue;
                }

                session.AuthenticationTask = null;

                if (IsSessionExpired(session) ||
                    !authentication.IsCompletedSuccessfully ||
                    authentication.Result is not { } identity)
                {
                    RejectPeer(
                        peer,
                        "Game ticket rejected.");

                    continue;
                }

                session.Identity = identity;

                AcceptSession(peer, session);

                continue;
            }

            Task<bool>? validation =
                session.ValidationTask;

            if (validation is not null &&
                validation.IsCompleted)
            {
                session.ValidationTask = null;

                if (!validation.IsCompletedSuccessfully ||
                    !validation.Result)
                {
                    RejectPeer(
                        peer,
                        "Account session is no longer valid.");

                    continue;
                }

                session.LastVerifiedTimestamp =
                    Stopwatch.GetTimestamp();
            }

            double elapsed = Stopwatch
                .GetElapsedTime(session.LastVerifiedTimestamp)
                .TotalSeconds;

            if (elapsed >= SessionCheckDeadline)
            {
                RejectPeer(
                    peer,
                    "Account session validation timed out.");

                continue;
            }

            if (session.ValidationTask is null &&
                elapsed >= SessionCheckInterval &&
                _databaseTasks.Count < MaxDatabaseTasks)
            {
                GameIdentity identity = session.Identity!;

                session.ValidationTask =
                    RunDatabaseWorkAsync(
                        cancellationToken =>
                            _ticketRepository!.IsSessionValidAsync(
                                identity,
                                cancellationToken),
                        false);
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
                    session.IsolatedDevelopment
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
