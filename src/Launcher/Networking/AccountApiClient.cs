using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Launcher.Networking
{
    internal sealed record AccountApiPayload
    {
        public string? Code { get; init; }

        public string? TokenType { get; init; }

        public string? AccessToken { get; init; }

        public string? GameTicket { get; init; }

        public string? TargetServer { get; init; }

        public long AccountId { get; init; }

        public string? Login { get; init; }

        public string? Email { get; init; }

        public DateTimeOffset? ExpiresAtUtc { get; init; }
    }

    internal sealed record AccountApiResponse(
        HttpStatusCode StatusCode,
        AccountApiPayload? Payload)
    {
        public string Code =>
            Payload?.Code ?? string.Empty;
    }

    internal sealed class AccountApiClient : IDisposable
    {
        private readonly HttpClient _httpClient;

        public AccountApiClient()
        {
            HttpClientHandler handler = new()
            {
                AllowAutoRedirect = false,
                UseCookies = false
            };

            _httpClient = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(8),

                MaxResponseContentBufferSize = 64 * 1024
            };
        }

        public Task<AccountApiResponse> CheckAvailabilityAsync(
            Uri address,
            CancellationToken cancellationToken)
        {
            return SendAsync(
                address,
                HttpMethod.Get,
                "accounts/me",
                null,
                null,
                cancellationToken);
        }

        public Task<AccountApiResponse> LoginAsync(
            Uri address,
            string login,
            string password,
            CancellationToken cancellationToken)
        {
            return SendAsync(
                address,
                HttpMethod.Post,
                "accounts/login",
                new
                {
                    login,
                    password
                },
                null,
                cancellationToken);
        }

        public Task<AccountApiResponse> RegisterAsync(
            Uri address,
            string login,
            string email,
            string password,
            CancellationToken cancellationToken)
        {
            return SendAsync(
                address,
                HttpMethod.Post,
                "accounts/register",
                new
                {
                    login,
                    email,
                    password
                },
                null,
                cancellationToken);
        }

        public Task<AccountApiResponse> GetAccountAsync(
            Uri address,
            string accessToken,
            CancellationToken cancellationToken)
        {
            return SendAsync(
                address,
                HttpMethod.Get,
                "accounts/me",
                null,
                accessToken,
                cancellationToken);
        }

        public Task<AccountApiResponse> LogoutAsync(
            Uri address,
            string accessToken,
            CancellationToken cancellationToken)
        {
            return SendAsync(
                address,
                HttpMethod.Post,
                "accounts/logout",
                null,
                accessToken,
                cancellationToken);
        }

        public Task<AccountApiResponse> CreateGameTicketAsync(
            Uri address,
            string accessToken,
            CancellationToken cancellationToken)
        {
            return SendAsync(
                address,
                HttpMethod.Post,
                "accounts/game-ticket",
                null,
                accessToken,
                cancellationToken);
        }

        private async Task<AccountApiResponse> SendAsync(
            Uri address,
            HttpMethod method,
            string endpoint,
            object? body,
            string? accessToken,
            CancellationToken cancellationToken)
        {
            if (!address.IsAbsoluteUri ||
                address.Scheme != Uri.UriSchemeHttps)
            {
                throw new InvalidOperationException(
                    "HTTPS is required.");
            }

            using HttpRequestMessage request = new(
                method,
                new Uri(address, endpoint));

            request.Headers.Accept.Add(
                new MediaTypeWithQualityHeaderValue(
                    "application/json"));

            if (body is not null)
            {
                request.Content = JsonContent.Create(body);
            }

            if (!string.IsNullOrWhiteSpace(accessToken))
            {
                request.Headers.Authorization =
                    new AuthenticationHeaderValue(
                        "Bearer",
                        accessToken);
            }

            using HttpResponseMessage response =
                await _httpClient.SendAsync(
                    request,
                    HttpCompletionOption.ResponseContentRead,
                    cancellationToken);

            AccountApiPayload? payload = null;

            if (response.StatusCode != HttpStatusCode.NoContent &&
                string.Equals(
                    response.Content.Headers.ContentType?.MediaType,
                    "application/json",
                    StringComparison.OrdinalIgnoreCase))
            {
                payload =
                    await response.Content
                        .ReadFromJsonAsync<AccountApiPayload>(
                            cancellationToken: cancellationToken);
            }

            return new AccountApiResponse(
                response.StatusCode,
                payload);
        }

        public void Dispose()
        {
            _httpClient.Dispose();
        }
    }
}
