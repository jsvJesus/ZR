using System.Net.Http.Headers;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Server.Persistence.Repositories;

namespace Server.Accounts;

internal static class SessionApi
{
    public static void MapEndpoints(
        WebApplication application,
        SessionRepository sessions)
    {
        application.MapGet(
                "/accounts/me",
                (HttpContext context,
                    CancellationToken token) =>
                    GetAccountAsync(
                        sessions,
                        context,
                        token))
            .RequireRateLimiting("session");

        application.MapPost(
                "/accounts/logout",
                (HttpContext context,
                    CancellationToken token) =>
                    LogoutAsync(
                        sessions,
                        context,
                        token))
            .RequireRateLimiting("session");

        application.MapPost(
                "/accounts/game-ticket",
                (HttpContext context,
                    CancellationToken token) =>
                    CreateGameTicketAsync(
                        sessions,
                        context,
                        token))
            .RequireRateLimiting("game-ticket");
    }

    public static async Task<IResult> LoginAsync(
        AccountService service,
        SessionRepository sessions,
        string? login,
        string? password,
        CancellationToken cancellationToken)
    {
        AccountCredentials? credentials =
            await service.VerifyCredentialsAsync(
                login,
                password,
                cancellationToken);

        if (credentials is null)
        {
            return InvalidCredentials();
        }

        string accessToken = SessionToken.Create();

        byte[] tokenHash = SessionToken.Hash(accessToken);

        DateTime? expiresAt =
            await sessions.CreateSessionAsync(
                credentials,
                tokenHash,
                cancellationToken);

        if (!expiresAt.HasValue)
        {
            return InvalidCredentials();
        }

        return Results.Ok(new
        {
            code = "login_success",
            tokenType = "Bearer",
            accessToken,
            expiresAtUtc = expiresAt.Value
        });
    }

    private static async Task<IResult> GetAccountAsync(
        SessionRepository sessions,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        if (!TryGetTokenHash(
                context,
                out byte[] tokenHash))
        {
            return InvalidSession();
        }

        AuthorizedAccount? account =
            await sessions.FindAccountAsync(
                tokenHash,
                cancellationToken);

        if (account is null)
        {
            return InvalidSession();
        }

        return Results.Ok(new
        {
            code = "account_authenticated",
            accountId = account.Id,
            login = account.Login,
            email = account.Email,
            expiresAtUtc = account.ExpiresAtUtc
        });
    }

    private static async Task<IResult> LogoutAsync(
        SessionRepository sessions,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        if (!TryGetTokenHash(
                context,
                out byte[] tokenHash))
        {
            return InvalidSession();
        }

        await sessions.RevokeSessionAsync(
            tokenHash,
            cancellationToken);

        return Results.NoContent();
    }

    private static async Task<IResult> CreateGameTicketAsync(
        SessionRepository sessions,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        if (!TryGetTokenHash(
                context,
                out byte[] sessionTokenHash))
        {
            return InvalidSession();
        }

        Guid ticketId = Guid.NewGuid();

        byte[] secret = GameTicketKeys.Derive(ticketId);

        string gameTicket;
        byte[] ticketTokenHash;

        try
        {
            gameTicket =
                $"{ticketId:D}.{Convert.ToHexString(secret)}";

            ticketTokenHash =
                SHA256.HashData(secret);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(secret);
        }

        DateTime? expiresAt =
            await sessions.CreateGameTicketAsync(
                ticketId.ToString("D"),
                sessionTokenHash,
                ticketTokenHash,
                cancellationToken);

        if (!expiresAt.HasValue)
        {
            return InvalidSession();
        }

        return Results.Ok(new
        {
            code = "game_ticket_created",
            gameTicket,
            targetServer = SessionRepository.GameServerId,
            expiresAtUtc = expiresAt.Value
        });
    }

    private static bool TryGetTokenHash(
        HttpContext context,
        out byte[] tokenHash)
    {
        tokenHash = [];

        if (context.Request.Headers.Authorization.Count != 1)
        {
            return false;
        }

        string authorization =
            context.Request.Headers.Authorization.ToString();

        if (!AuthenticationHeaderValue.TryParse(
                authorization,
                out AuthenticationHeaderValue? header) ||
            header is null)
        {
            return false;
        }

        if (!string.Equals(
                header.Scheme,
                "Bearer",
                StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return SessionToken.TryHash(
            header.Parameter,
            out tokenHash);
    }

    private static IResult InvalidCredentials()
    {
        return Results.Json(
            new
            {
                code = "invalid_credentials"
            },
            statusCode:
                StatusCodes.Status401Unauthorized);
    }

    private static IResult InvalidSession()
    {
        return Results.Json(
            new
            {
                code = "invalid_session"
            },
            statusCode:
                StatusCodes.Status401Unauthorized);
    }
}
