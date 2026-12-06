using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MySqlConnector;
using Serilog;
using Server.Configuration;
using Server.Persistence;
using Server.Persistence.Repositories;

namespace Server.Accounts;

internal sealed class AccountApi : IAsyncDisposable
{
    private readonly WebApplication _application;

    private AccountApi(WebApplication application)
    {
        _application = application;
    }

    public static async Task<AccountApi> StartAsync(
        AccountApiSettings settings,
        DatabaseConnectionFactory database,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(database);

        cancellationToken.ThrowIfCancellationRequested();

        AccountRepository repository = new(database);

        AccountService service = new(repository);

        SessionRepository sessions = new(database);

        WebApplicationBuilder builder =
            WebApplication.CreateBuilder(
                new WebApplicationOptions
                {
                    Args = [],
                    EnvironmentName = Environments.Production,
                    ContentRootPath = AppContext.BaseDirectory
                });

        builder.Configuration.Sources.Clear();

        builder.Logging.ClearProviders();

        builder.WebHost.ConfigureKestrel(options =>
        {
            options.AddServerHeader = false;

            options.Limits.MaxRequestBodySize = 8192;
            options.Limits.MaxConcurrentConnections = 32;

            options.Limits.RequestHeadersTimeout =
                TimeSpan.FromSeconds(10);

            options.Limits.KeepAliveTimeout =
                TimeSpan.FromSeconds(30);

            options.ListenLocalhost(
                settings.Port,
                listen =>
                {
                    listen.UseHttps();
                });
        });

        ConfigureRateLimiting(builder);

        WebApplication application = builder.Build();

        try
        {
            ConfigureMiddleware(application);

            application.UseRouting();

            application.UseRateLimiter();

            application.MapPost(
                    "/accounts/register",
                    (RegisterRequest request,
                        CancellationToken token) =>
                        RegisterAsync(
                            service,
                            request,
                            token))
                .RequireRateLimiting("registration");

            application.MapPost(
                    "/accounts/login",
                    (LoginRequest request,
                        CancellationToken token) =>
                        SessionApi.LoginAsync(
                            service,
                            sessions,
                            request.Login,
                            request.Password,
                            token))
                .RequireRateLimiting("login");

            SessionApi.MapEndpoints(
                application,
                sessions);

            await application.StartAsync(
                cancellationToken);

            Log.Information(
                "Account API listening on https://localhost:{Port}",
                settings.Port);

            Log.Information(
                "Account session lifetime: {Lifetime} seconds",
                SessionRepository.SessionLifetimeSeconds);

            Log.Information(
                "Game ticket lifetime: {Lifetime} seconds",
                SessionRepository.TicketLifetimeSeconds);

            return new AccountApi(application);
        }
        catch
        {
            await application.DisposeAsync();

            throw;
        }
    }

    private static void ConfigureRateLimiting(
        WebApplicationBuilder builder)
    {
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode =
                StatusCodes.Status429TooManyRequests;

            options.GlobalLimiter =
                PartitionedRateLimiter.Create<HttpContext, string>(
                    context => RateLimitPartition.GetConcurrencyLimiter(
                        "accounts",
                        partition => new ConcurrencyLimiterOptions
                        {
                            PermitLimit = 2,
                            QueueLimit = 0
                        }));

            options.AddFixedWindowLimiter(
                "registration",
                limiter =>
                {
                    limiter.PermitLimit = 5;
                    limiter.Window = TimeSpan.FromMinutes(1);
                    limiter.QueueLimit = 0;
                    limiter.AutoReplenishment = true;
                });

            options.AddFixedWindowLimiter(
                "login",
                limiter =>
                {
                    limiter.PermitLimit = 10;
                    limiter.Window = TimeSpan.FromMinutes(1);
                    limiter.QueueLimit = 0;
                    limiter.AutoReplenishment = true;
                });

            options.AddFixedWindowLimiter(
                "session",
                limiter =>
                {
                    limiter.PermitLimit = 60;
                    limiter.Window = TimeSpan.FromMinutes(1);
                    limiter.QueueLimit = 0;
                    limiter.AutoReplenishment = true;
                });

            options.AddFixedWindowLimiter(
                "game-ticket",
                limiter =>
                {
                    limiter.PermitLimit = 5;
                    limiter.Window = TimeSpan.FromMinutes(1);
                    limiter.QueueLimit = 0;
                    limiter.AutoReplenishment = true;
                });
        });
    }

    private static void ConfigureMiddleware(
        WebApplication application)
    {
        application.Use(async (context, next) =>
        {
            context.Response.Headers.CacheControl =
                "no-store";

            if (!context.Request.IsHttps ||
                context.Connection.RemoteIpAddress
                    is not { } remoteAddress ||
                !IPAddress.IsLoopback(remoteAddress) ||
                context.Connection.LocalIpAddress
                    is not { } localAddress ||
                !IPAddress.IsLoopback(localAddress))
            {
                context.Response.StatusCode =
                    StatusCodes.Status403Forbidden;

                return;
            }

            try
            {
                await next(context);
            }
            catch (OperationCanceledException)
                when (context.RequestAborted
                    .IsCancellationRequested)
            {
            }
            catch (MySqlException exception)
            {
                Log.Warning(
                    "Account database operation failed. MariaDB error: {ErrorCode}",
                    exception.Number);

                if (!context.Response.HasStarted)
                {
                    context.Response.StatusCode =
                        StatusCodes.Status503ServiceUnavailable;

                    await context.Response.WriteAsJsonAsync(
                        new
                        {
                            code = "service_unavailable"
                        },
                        cancellationToken:
                            context.RequestAborted);
                }
                else
                {
                    context.Abort();
                }
            }
            catch (Exception exception)
            {
                Log.Error(
                    "Account API operation failed: {ErrorType}",
                    exception.GetType().Name);

                if (!context.Response.HasStarted)
                {
                    context.Response.StatusCode =
                        StatusCodes.Status500InternalServerError;

                    await context.Response.WriteAsJsonAsync(
                        new
                        {
                            code = "internal_error"
                        },
                        cancellationToken:
                            context.RequestAborted);
                }
                else
                {
                    context.Abort();
                }
            }
        });
    }

    private static async Task<IResult> RegisterAsync(
        AccountService service,
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        RegistrationResult result =
            await service.RegisterAsync(
                request.Login,
                request.Email,
                request.Password,
                cancellationToken);

        return result switch
        {
            RegistrationResult.Created =>
                Results.Json(
                    new { code = "account_created" },
                    statusCode:
                        StatusCodes.Status201Created),

            RegistrationResult.InvalidLogin =>
                Results.BadRequest(
                    new { code = "invalid_login" }),

            RegistrationResult.InvalidEmail =>
                Results.BadRequest(
                    new { code = "invalid_email" }),

            RegistrationResult.InvalidPassword =>
                Results.BadRequest(
                    new { code = "invalid_password" }),

            RegistrationResult.Unavailable =>
                Results.Conflict(
                    new { code = "registration_unavailable" }),

            _ => Results.StatusCode(
                StatusCodes.Status500InternalServerError)
        };
    }

    public async ValueTask DisposeAsync()
    {
        using CancellationTokenSource shutdown = new(
            TimeSpan.FromSeconds(10));

        try
        {
            await _application.StopAsync(
                shutdown.Token);
        }
        finally
        {
            await _application.DisposeAsync();
        }

        Log.Information("Account API stopped");
    }

    public sealed class RegisterRequest
    {
        public string? Login { get; init; }

        public string? Email { get; init; }

        public string? Password { get; init; }
    }

    public sealed class LoginRequest
    {
        public string? Login { get; init; }

        public string? Password { get; init; }
    }
}
