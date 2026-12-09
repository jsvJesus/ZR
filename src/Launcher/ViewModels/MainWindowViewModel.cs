using System.ComponentModel;
using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Text.Json;
using Launcher.Authentication;
using Launcher.Configuration;
using Launcher.Networking;
using Launcher.Verification;
using Launcher.Launch;
using Shared.Launch;

namespace Launcher.ViewModels
{
    public sealed class MainWindowViewModel :
        INotifyPropertyChanged,
        IDisposable
    {
        private readonly AccountApiClient _api = new();

        private LauncherSettings _settings;

        private AccountSession? _session;

        private CancellationTokenSource? _operation;

        private string _page = "login";

        private string _returnPage = "login";

        private string _message = "ready";

        private string _apiStatus = "unknown";

        private string? _gameVersion;

        private bool _disposed;

        public event PropertyChangedEventHandler? PropertyChanged;

        public LauncherText Labels { get; private set; }

        public bool IsBusy => _operation is not null;

        public bool IsIdle => !IsBusy;

        public bool IsAuthenticated =>
            _session is { IsExpired: false };

        public bool CanSignIn =>
            IsIdle && !IsAuthenticated;

        public bool CanManageAccount =>
            IsIdle && IsAuthenticated;

        public bool IsHome => _page == "home" && IsAuthenticated;
        public bool IsLogin => _page == "login";
        public bool IsRegister => _page == "register";
        public bool IsSettings => _page == "settings";
        public bool CanPlay => IsGamePage && IsIdle;

        public bool IsGamePage => IsLogin || IsHome;

        public string StatusMessage =>
            Labels.Message(_message);

        public string ServerState =>
            Labels.Message(_apiStatus);

        public bool IsApiReachable =>
            _apiStatus == "reachable";

        public bool IsApiUnavailable =>
            _apiStatus == "unavailable";

        public string Language =>
            _settings.Language;

        public string GameVersion =>
            _gameVersion ?? Labels.VersionUnavailable;

        public string AuthenticationState =>
            IsAuthenticated
                ? Labels.SignedIn
                : Labels.SignedOut;

        public string AccountId =>
            IsAuthenticated
                ? _session!.AccountId.ToString(
                    CultureInfo.InvariantCulture)
                : "—";

        public string AccountLogin =>
            IsAuthenticated
                ? _session!.Login
                : "—";

        public string AccountEmail =>
            IsAuthenticated
                ? _session!.Email
                : "—";

        public string SessionExpiration =>
            IsAuthenticated
                ? _session!.ExpiresAtUtc
                    .ToLocalTime()
                    .ToString("yyyy-MM-dd HH:mm:ss")
                : "—";

        public int DraftLanguage { get; set; }

        public string DraftApiAddress { get; set; } =
            string.Empty;

        public string DraftGameHost { get; set; } =
            string.Empty;

        public string DraftGamePort { get; set; } =
            string.Empty;

        public string DraftInstallationPath { get; set; } =
            string.Empty;

        public MainWindowViewModel()
        {
            try
            {
                _settings = LauncherSettingsStore.Load();
            }
            catch
            {
                _settings = new LauncherSettings();

                _message = "settings_load_failed";
            }

            Labels = new LauncherText(_settings.Language);

            LoadDraftSettings();
        }

        public void Navigate(string page)
        {
            if (_disposed || IsBusy)
            {
                return;
            }

            switch (page)
            {
                case "settings":
                    if (_page != "settings")
                    {
                        _returnPage = _page;
                        _page = "settings";
                    }

                    break;

                case "login":
                    _page = IsAuthenticated
                        ? "home"
                        : "login";

                    break;

                case "register":
                    _page = IsAuthenticated
                        ? "home"
                        : "register";

                    break;

                case "home":
                    _page = IsAuthenticated
                        ? "home"
                        : "login";

                    break;

                default:
                    return;
            }

            Notify();
        }

        public void BackFromSettings()
        {
            if (_disposed || IsBusy || !IsSettings)
            {
                return;
            }

            _page = IsAuthenticated
                ? "home"
                : _returnPage == "register"
                    ? "register"
                    : "login";

            Notify();
        }

        public async Task<bool> RequestGameLaunchAsync()
        {
            CheckSessionExpiration();

            if (_disposed || !CanPlay)
            {
                return false;
            }

            bool started = false;

            await RunAsync(async cancellationToken =>
            {
                if (!LaunchChannel.IsLocalHost(_settings.GameHost))
                {
                    _message = "game_host_unsupported";
                    return;
                }

                string executablePath = Path.Combine(
                    _settings.InstallationPath,
                    "Client.exe");

                if (!File.Exists(executablePath))
                {
                    _message = "game_client_missing";
                    return;
                }

                if (GameLaunchService.IsClientRunning())
                {
                    _message = "game_already_running";
                    return;
                }

                string? gameTicket = null;
                DateTimeOffset? ticketExpiresAtUtc = null;

                if (_session is { IsExpired: false } session)
                {
                    _message = "game_ticket_request";

                    Notify();

                    try
                    {
                        AccountApiResponse response =
                            await _api.CreateGameTicketAsync(
                                _settings.GetApiUri(),
                                session.AccessToken,
                                cancellationToken);

                        cancellationToken.ThrowIfCancellationRequested();

                        UpdateApiState(response);

                        if (response.StatusCode == HttpStatusCode.Unauthorized)
                        {
                            ExpireSession();
                        }
                        else if (
                            ReferenceEquals(_session, session) &&
                            !session.IsExpired &&
                            response.StatusCode == HttpStatusCode.OK &&
                            response.Code == "game_ticket_created" &&
                            response.Payload is { } payload &&
                            !string.IsNullOrWhiteSpace(payload.GameTicket) &&
                            payload.TargetServer == "game-01" &&
                            payload.ExpiresAtUtc is { } expiresAt &&
                            expiresAt > DateTimeOffset.UtcNow)
                        {
                            gameTicket = payload.GameTicket;
                            ticketExpiresAtUtc = expiresAt;
                        }
                    }
                    catch (HttpRequestException)
                    {
                        _apiStatus = "unavailable";
                    }
                    catch (OperationCanceledException)
                        when (!cancellationToken.IsCancellationRequested)
                    {
                        _apiStatus = "unavailable";
                    }
                    catch (JsonException)
                    {
                        _apiStatus = "unavailable";
                    }
                }

                cancellationToken.ThrowIfCancellationRequested();

                LaunchRequest request = new(
                    LaunchChannel.ProtocolVersion,
                    gameTicket,
                    _settings.GameHost,
                    _settings.GamePort,
                    DateTimeOffset.UtcNow.AddMinutes(2),
                    _settings.Language,
                    ticketExpiresAtUtc);

                try
                {
                    LaunchChannel.Validate(request);
                }
                catch (InvalidDataException)
                    when (request.GameTicket is not null)
                {
                    request = request with
                    {
                        GameTicket = null,
                        TicketExpiresAtUtc = null
                    };

                    LaunchChannel.Validate(request);
                }

                _message = "game_starting";

                Notify();

                GameLaunchResult result;

                try
                {
                    result = await GameLaunchService.StartAsync(
                        _settings.InstallationPath,
                        request,
                        cancellationToken);
                }
                catch (Exception exception) when (
                    exception is IOException or
                    UnauthorizedAccessException or
                    InvalidOperationException or
                    System.ComponentModel.Win32Exception)
                {
                    _message = "game_launch_failed";
                    return;
                }

                switch (result)
                {
                    case GameLaunchResult.Started:
                    {
                        _session = null;
                        _message = "game_started";
                        started = true;

                        break;
                    }

                    case GameLaunchResult.AlreadyRunning:
                    {
                        _message = "game_already_running";
                        break;
                    }

                    case GameLaunchResult.TimedOut:
                    {
                        _message = "game_launch_timeout";
                        break;
                    }

                    default:
                    {
                        _message = "game_launch_failed";
                        break;
                    }
                }
            });

            return started;
        }

        public Task RefreshStatusAsync()
        {
            return RunAsync(async cancellationToken =>
            {
                _apiStatus = "checking";

                Notify();

                _gameVersion =
                    await InstallationInfo.ReadVersionAsync(
                        _settings.InstallationPath,
                        cancellationToken);

                AccountApiResponse response =
                    await _api.CheckAvailabilityAsync(
                        _settings.GetApiUri(),
                        cancellationToken);

                cancellationToken.ThrowIfCancellationRequested();

                bool reachable =
                    response.StatusCode ==
                    HttpStatusCode.Unauthorized &&
                    response.Code == "invalid_session";

                _apiStatus = reachable
                    ? "reachable"
                    : "unavailable";

                _message = reachable
                    ? "api_reachable"
                    : GetErrorMessage(response);
            });
        }

        public Task LoginAsync(
            string login,
            string password)
        {
            if (!CanSignIn || _disposed)
            {
                return Task.CompletedTask;
            }

            login = login.Trim();

            if (!IsValidLogin(login))
            {
                return Reject("invalid_login");
            }

            if (!IsValidPassword(password, 1))
            {
                return Reject("invalid_password");
            }

            return RunAsync(async cancellationToken =>
            {
                Uri address = _settings.GetApiUri();

                AccountApiResponse response =
                    await _api.LoginAsync(
                        address,
                        login,
                        password,
                        cancellationToken);

                UpdateApiState(response);

                if (response.StatusCode != HttpStatusCode.OK ||
                    response.Code != "login_success")
                {
                    _message = GetErrorMessage(response);

                    return;
                }

                AccountApiPayload? payload = response.Payload;

                string? accessToken = payload?.AccessToken;

                DateTimeOffset? expiresAt =
                    payload?.ExpiresAtUtc;

                if (string.IsNullOrWhiteSpace(accessToken) ||
                    accessToken.Length > 512 ||
                    accessToken.Any(char.IsWhiteSpace) ||
                    !string.Equals(
                        payload?.TokenType,
                        "Bearer",
                        StringComparison.OrdinalIgnoreCase) ||
                    !expiresAt.HasValue)
                {
                    _message = "invalid_response";

                    return;
                }

                if (expiresAt.Value <= DateTimeOffset.UtcNow)
                {
                    _message = "session_expired";

                    return;
                }

                AccountApiResponse accountResponse =
                    await _api.GetAccountAsync(
                        address,
                        accessToken,
                        cancellationToken);

                cancellationToken.ThrowIfCancellationRequested();

                UpdateApiState(accountResponse);

                if (accountResponse.StatusCode !=
                    HttpStatusCode.OK ||
                    accountResponse.Code != "account_authenticated")
                {
                    _message = GetErrorMessage(accountResponse);

                    return;
                }

                AccountSession? session = CreateSession(
                    accountResponse.Payload,
                    accessToken,
                    expiresAt.Value);

                if (session is null)
                {
                    _message = "invalid_response";

                    return;
                }

                if (session.IsExpired)
                {
                    _message = "session_expired";

                    return;
                }

                _session = session;

                _page = "home";

                _message = "login_success";
            });
        }

        public Task RegisterAsync(
            string login,
            string email,
            string password,
            string confirmation)
        {
            if (!CanSignIn || _disposed)
            {
                return Task.CompletedTask;
            }

            login = login.Trim();

            email = email.Trim();

            if (!IsValidLogin(login))
            {
                return Reject("invalid_login");
            }

            if (!IsValidEmail(email))
            {
                return Reject("invalid_email");
            }

            if (!IsValidPassword(password, 5))
            {
                return Reject("invalid_password");
            }

            if (!string.Equals(
                    password,
                    confirmation,
                    StringComparison.Ordinal))
            {
                return Reject("password_mismatch");
            }

            return RunAsync(async cancellationToken =>
            {
                AccountApiResponse response =
                    await _api.RegisterAsync(
                        _settings.GetApiUri(),
                        login,
                        email,
                        password,
                        cancellationToken);

                cancellationToken.ThrowIfCancellationRequested();

                UpdateApiState(response);

                if (response.StatusCode == HttpStatusCode.Created &&
                    response.Code == "account_created")
                {
                    _page = "login";

                    _message = "account_created";

                    return;
                }

                _message = GetErrorMessage(response);
            });
        }

        public Task RefreshAccountAsync()
        {
            CheckSessionExpiration();

            if (_session is not { } session ||
                !CanManageAccount ||
                _disposed)
            {
                return Task.CompletedTask;
            }

            return RunAsync(async cancellationToken =>
            {
                AccountApiResponse response =
                    await _api.GetAccountAsync(
                        _settings.GetApiUri(),
                        session.AccessToken,
                        cancellationToken);

                cancellationToken.ThrowIfCancellationRequested();

                UpdateApiState(response);

                if (!ReferenceEquals(_session, session))
                {
                    _message = "session_expired";

                    return;
                }

                if (response.StatusCode ==
                    HttpStatusCode.Unauthorized)
                {
                    ExpireSession();

                    return;
                }

                if (response.StatusCode != HttpStatusCode.OK ||
                    response.Code != "account_authenticated")
                {
                    _message = GetErrorMessage(response);

                    return;
                }

                AccountSession? updated = CreateSession(
                    response.Payload,
                    session.AccessToken,
                    session.ExpiresAtUtc);

                if (updated is null ||
                    updated.AccountId != session.AccountId)
                {
                    _session = null;

                    _page = "login";

                    _message = "invalid_response";

                    return;
                }

                if (updated.IsExpired)
                {
                    ExpireSession();

                    return;
                }

                _session = updated;

                _message = "account_updated";
            });
        }

        public Task LogoutAsync()
        {
            if (_session is not { } session ||
                IsBusy ||
                _disposed)
            {
                return Task.CompletedTask;
            }

            _session = null;

            _page = "login";

            Notify();

            return RunAsync(
                async cancellationToken =>
                {
                    AccountApiResponse response =
                        await _api.LogoutAsync(
                            _settings.GetApiUri(),
                            session.AccessToken,
                            cancellationToken);

                    cancellationToken.ThrowIfCancellationRequested();

                    UpdateApiState(response);

                    bool completed =
                        response.StatusCode == HttpStatusCode.NoContent ||
                        (response.StatusCode ==
                         HttpStatusCode.Unauthorized &&
                         response.Code == "invalid_session");

                    _message = completed
                        ? "logout_success"
                        : "logout_unconfirmed";
                },
                failureMessage: "logout_unconfirmed");
        }

        public Task SaveSettingsAsync()
        {
            if (IsBusy || _disposed)
            {
                return Task.CompletedTask;
            }

            if (!int.TryParse(
                    DraftGamePort,
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out int port))
            {
                return Reject("settings_invalid");
            }

            LauncherSettings updated;

            try
            {
                updated = new LauncherSettings
                {
                    Language = DraftLanguage == 1
                        ? "en"
                        : "ru",

                    ApiAddress = DraftApiAddress.Trim(),

                    GameHost = DraftGameHost.Trim(),

                    GamePort = port,

                    InstallationPath =
                        DraftInstallationPath.Trim()
                }.Validate();
            }
            catch
            {
                return Reject("settings_invalid");
            }

            bool apiChanged = !string.Equals(
                updated.ApiAddress,
                _settings.ApiAddress,
                StringComparison.OrdinalIgnoreCase);

            if (IsAuthenticated && apiChanged)
            {
                return Reject("logout_required");
            }

            return RunAsync(
                async cancellationToken =>
                {
                    await LauncherSettingsStore.SaveAsync(
                        updated,
                        cancellationToken);

                    _settings = updated;

                    Labels = new LauncherText(
                        _settings.Language);

                    if (apiChanged)
                    {
                        _apiStatus = "unknown";
                    }

                    LoadDraftSettings();

                    _gameVersion = null;

                    Notify();

                    _gameVersion =
                        await InstallationInfo.ReadVersionAsync(
                            _settings.InstallationPath,
                            cancellationToken);

                    _message = "settings_saved";
                },
                networkOperation: false,
                failureMessage: "settings_save_failed");
        }

        public void CheckSessionExpiration()
        {
            if (_disposed)
            {
                return;
            }

            if (_session is { IsExpired: true })
            {
                ExpireSession();

                Notify();
            }
        }

        public void CancelOperation()
        {
            _operation?.Cancel();
        }

        private async Task RunAsync(
            Func<CancellationToken, Task> action,
            bool networkOperation = true,
            string? failureMessage = null)
        {
            if (_disposed || IsBusy)
            {
                return;
            }

            using CancellationTokenSource cancellation = new();

            _operation = cancellation;

            _message = "waiting";

            Notify();

            try
            {
                await action(cancellation.Token);
            }
            catch (OperationCanceledException)
                when (cancellation.IsCancellationRequested)
            {
                if (networkOperation)
                {
                    _apiStatus = "unknown";
                }

                _message = failureMessage == "logout_unconfirmed"
                    ? failureMessage
                    : "cancelled";
            }
            catch (OperationCanceledException)
            {
                if (networkOperation)
                {
                    _apiStatus = "unavailable";
                }

                _message = failureMessage ?? "api_unavailable";
            }
            catch (HttpRequestException)
            {
                _apiStatus = "unavailable";

                _message = failureMessage ?? "api_unavailable";
            }
            catch (JsonException)
            {
                if (networkOperation)
                {
                    _apiStatus = "unavailable";
                }

                _message = failureMessage ?? "invalid_response";
            }
            catch (Exception)
            {
                if (networkOperation)
                {
                    _apiStatus = "unknown";
                }

                _message = failureMessage ?? "local_error";
            }
            finally
            {
                _operation = null;

                Notify();
            }
        }

        private void UpdateApiState(
            AccountApiResponse response)
        {
            int status = (int)response.StatusCode;

            bool recognized =
                !string.IsNullOrEmpty(response.Code) ||
                response.StatusCode == HttpStatusCode.NoContent ||
                response.StatusCode == HttpStatusCode.TooManyRequests;

            _apiStatus =
                status >= 500 ||
                status is >= 300 and < 400 ||
                response.StatusCode == HttpStatusCode.Forbidden ||
                !recognized
                    ? "unavailable"
                    : "reachable";
        }

        private static string GetErrorMessage(
            AccountApiResponse response)
        {
            if (response.StatusCode ==
                HttpStatusCode.TooManyRequests)
            {
                return "rate_limited";
            }

            if ((int)response.StatusCode >= 500 ||
                response.StatusCode == HttpStatusCode.Forbidden)
            {
                return "api_unavailable";
            }

            return response.Code switch
            {
                "invalid_login" => "invalid_login",

                "invalid_email" => "invalid_email",

                "invalid_password" => "invalid_password",

                "invalid_credentials" => "invalid_credentials",

                "invalid_session" => "session_expired",

                "registration_unavailable" =>
                    "registration_unavailable",

                "service_unavailable" => "api_unavailable",

                _ => "invalid_response"
            };
        }

        private static AccountSession? CreateSession(
            AccountApiPayload? account,
            string accessToken,
            DateTimeOffset maximumExpiration)
        {
            if (account is null ||
                account.AccountId <= 0 ||
                string.IsNullOrWhiteSpace(account.Login) ||
                string.IsNullOrWhiteSpace(account.Email) ||
                !account.ExpiresAtUtc.HasValue)
            {
                return null;
            }

            DateTimeOffset expiresAt =
                account.ExpiresAtUtc.Value < maximumExpiration
                    ? account.ExpiresAtUtc.Value
                    : maximumExpiration;

            return new AccountSession(
                account.AccountId,
                account.Login,
                account.Email,
                accessToken,
                expiresAt);
        }

        private static bool IsValidLogin(string login)
        {
            if (login.Length is < 3 or > 32)
            {
                return false;
            }

            foreach (char character in login)
            {
                if (!char.IsAsciiLetterOrDigit(character) &&
                    character != '_' &&
                    character != '-' &&
                    character != '.')
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsValidEmail(string email)
        {
            if (email.Length is < 1 or > 254)
            {
                return false;
            }

            foreach (char character in email)
            {
                if (character is < (char)33 or > (char)126)
                {
                    return false;
                }
            }

            return MailAddress.TryCreate(
                       email,
                       out MailAddress? address) &&
                   address is not null &&
                   string.Equals(
                       address.Address,
                       email,
                       StringComparison.Ordinal) &&
                   address.Host.Contains('.');
        }

        private static bool IsValidPassword(
            string password,
            int minimumLength)
        {
            if (string.IsNullOrEmpty(password) ||
                password.Length > 256)
            {
                return false;
            }

            int length = 0;

            foreach (Rune character in password.EnumerateRunes())
            {
                length++;
            }

            return length >= minimumLength &&
                   length <= 128;
        }

        private void LoadDraftSettings()
        {
            DraftLanguage = _settings.Language == "en"
                ? 1
                : 0;

            DraftApiAddress = _settings.ApiAddress;

            DraftGameHost = _settings.GameHost;

            DraftGamePort = _settings.GamePort.ToString(
                CultureInfo.InvariantCulture);

            DraftInstallationPath =
                _settings.InstallationPath;
        }

        private Task Reject(string message)
        {
            _message = message;

            Notify();

            return Task.CompletedTask;
        }

        private void ExpireSession()
        {
            _session = null;

            _page = "login";

            _message = "session_expired";
        }

        private void Notify()
        {
            if (!_disposed)
            {
                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(string.Empty));
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            _session = null;

            _operation?.Cancel();

            _api.Dispose();
        }
    }
}
