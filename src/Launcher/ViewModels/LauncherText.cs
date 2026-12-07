namespace Launcher.ViewModels
{
    public sealed class LauncherText
    {
        private readonly bool _english;

        public LauncherText(string language)
        {
            _english = language == "en";
        }

        private string Pick(string russian, string english)
        {
            return _english ? english : russian;
        }

        public string Navigation =>
            Pick("НАВИГАЦИЯ", "NAVIGATION");

        public string Home =>
            Pick("Главная", "Home");

        public string Login =>
            Pick("Вход", "Sign in");

        public string Register =>
            Pick("Регистрация", "Register");

        public string Account =>
            Pick("Личный кабинет", "My account");

        public string News =>
            Pick("Новости", "News");

        public string Settings =>
            Pick("Настройки", "Settings");

        public string GameDescription =>
            Pick(
                "Многопользовательская PvPvE",
                "Multiplayer PvPvE");

        public string Play =>
            Pick("ИГРАТЬ", "PLAY");

        public string PlayHint =>
            Pick(
                "Запуск игры будет подключён на этапе 4.7.",
                "Game launch will be enabled in stage 4.7.");

        public string ServerStatus =>
            Pick("Статус Account API", "Account API status");

        public string GameServerStatus =>
            Pick("Игровой сервер", "Game server");

        public string GameServerHint =>
            Pick(
                "Проверка игрового подключения отложена",
                "Game connection check is deferred");

        public string GameVersion =>
            Pick("Версия игры", "Game version");

        public string VersionUnavailable =>
            Pick(
                "Версия не определена",
                "Version unavailable");

        public string Verification =>
            Pick("Проверка ресурсов", "Resource verification");

        public string VerificationHint =>
            Pick(
                "Отложено до реализации игровых архивов",
                "Deferred until game archives are implemented");

        public string Refresh =>
            Pick("Обновить статус", "Refresh status");

        public string LoginName =>
            Pick("Логин", "Username");

        public string Password =>
            Pick("Пароль", "Password");

        public string ConfirmPassword =>
            Pick("Повторите пароль", "Confirm password");

        public string Email =>
            Pick("Электронная почта", "Email");

        public string SignIn =>
            Pick("Войти", "Sign in");

        public string CreateAccount =>
            Pick("Создать аккаунт", "Create account");

        public string SignOut =>
            Pick("Выйти из аккаунта", "Sign out");

        public string RefreshAccount =>
            Pick("Обновить данные", "Refresh account");

        public string AccountId =>
            Pick("ID аккаунта", "Account ID");

        public string SessionExpiration =>
            Pick("Сессия действительна до", "Session expires at");

        public string SignedIn =>
            Pick("Вы авторизованы", "Signed in");

        public string SignedOut =>
            Pick("Вы не авторизованы", "Not signed in");

        public string AccountManagementHint =>
            Pick(
                "Расширенное управление аккаунтом — этап 4.6.",
                "Extended account management — stage 4.6.");

        public string Language =>
            Pick("Язык интерфейса", "Interface language");

        public string ApiAddress =>
            Pick("Адрес Account API (HTTPS)", "Account API address (HTTPS)");

        public string ServerAddress =>
            Pick("Адрес игрового сервера", "Game server address");

        public string ServerPort =>
            Pick("Игровой порт", "Game server port");

        public string InstallationPath =>
            Pick("Путь установки игры", "Game installation path");

        public string Save =>
            Pick("Сохранить настройки", "Save settings");

        public string Cancel =>
            Pick("Отменить", "Cancel");

        public string NewsUnavailable =>
            Pick(
                "Источник новостей пока не настроен.",
                "The news source has not been configured.");

        public string NewsHint =>
            Pick(
                "Новости и объявления не обязательны для входа в игру.",
                "News and announcements are not required to enter the game.");

        public string Authorization =>
            Pick("АВТОРИЗАЦИЯ", "AUTHORIZATION");

        public string Registration =>
            Pick("РЕГИСТРАЦИЯ", "REGISTRATION");

        public string Authorize =>
            Pick("Авторизоваться", "Sign in");

        public string EnterGame =>
            Pick("ВОЙТИ В ИГРУ", "ENTER GAME");

        public string Welcome =>
            Pick("Добро пожаловать", "Welcome");

        public string SwitchAccount =>
            Pick("Сменить аккаунт", "Switch account");

        public string BackToLogin =>
            Pick("Вернуться к авторизации", "Back to sign in");

        public string Back =>
            Pick("Назад", "Back");

        public string SocialNetworks =>
            Pick(
                "МЫ В СОЦИАЛЬНЫХ СЕТЯХ",
                "FOLLOW US");

        public string SocialUnavailable =>
            Pick(
                "Ссылки на социальные сети пока не настроены.",
                "Social media links have not been configured.");

        public string NewsAndAnnouncements =>
            Pick(
                "НОВОСТИ И ОБЪЯВЛЕНИЯ",
                "NEWS AND ANNOUNCEMENTS");

        public string Downloads =>
            Pick(
                "Загрузка и обновление ресурсов",
                "Downloads and resource updates");

        public string DownloadsDeferred =>
            Pick(
                "Загрузка не выполняется",
                "No active downloads");

        public string Minimize =>
            Pick("Свернуть", "Minimize");

        public string Close =>
            Pick("Закрыть", "Close");

        public string UsernamePlaceholder =>
            Pick("Введите логин", "Enter username");

        public string PasswordPlaceholder =>
            Pick("Введите пароль", "Enter password");

        public string EmailPlaceholder =>
            Pick("Введите почту", "Enter email");

        public string ConfirmPasswordPlaceholder =>
            Pick("Повторите пароль", "Confirm password");

        public string ShowPassword =>
            Pick("Показать или скрыть пароль", "Show or hide password");

        public string Message(string code)
        {
            return code switch
            {
                "ready" => Pick(
                    "Лаунчер готов.",
                    "Launcher is ready."),

                "waiting" => Pick(
                    "Выполняется запрос...",
                    "Processing request..."),

                "unknown" => Pick(
                    "Не проверен",
                    "Not checked"),

                "checking" => Pick(
                    "Проверяется...",
                    "Checking..."),

                "reachable" => Pick(
                    "Доступен",
                    "Available"),

                "unavailable" => Pick(
                    "Недоступен",
                    "Unavailable"),

                "api_reachable" => Pick(
                    "Account API отвечает.",
                    "Account API is responding."),

                "api_unavailable" => Pick(
                    "Account API недоступен. Проверьте сервер, адрес и HTTPS-сертификат.",
                    "Account API is unavailable. Check the server, address and HTTPS certificate."),

                "invalid_response" => Pick(
                    "Получен неожиданный ответ сервера.",
                    "Unexpected server response."),

                "invalid_login" => Pick(
                    "Логин: от 3 до 32 латинских букв, цифр или символов _ - .",
                    "Username: 3 to 32 ASCII letters, digits or _ - ."),

                "invalid_email" => Pick(
                    "Введите корректный адрес электронной почты.",
                    "Enter a valid email address."),

                "invalid_password" => Pick(
                    "Недопустимая длина пароля.",
                    "Invalid password length."),

                "password_mismatch" => Pick(
                    "Пароли не совпадают.",
                    "Passwords do not match."),

                "invalid_credentials" => Pick(
                    "Неверный логин или пароль.",
                    "Invalid username or password."),

                "registration_unavailable" => Pick(
                    "Регистрация с указанными данными недоступна.",
                    "Registration with these details is unavailable."),

                "account_created" => Pick(
                    "Аккаунт создан. Теперь можно войти.",
                    "Account created. You can now sign in."),

                "login_success" => Pick(
                    "Авторизация выполнена.",
                    "Signed in successfully."),

                "account_updated" => Pick(
                    "Данные аккаунта обновлены.",
                    "Account details refreshed."),

                "session_expired" => Pick(
                    "Сессия истекла или недействительна. Войдите повторно.",
                    "Session expired or invalid. Sign in again."),

                "logout_success" => Pick(
                    "Вы вышли из аккаунта.",
                    "Signed out successfully."),

                "logout_unconfirmed" => Pick(
                    "Локальная сессия удалена, но сервер не подтвердил выход.",
                    "Local session cleared, but server logout was not confirmed."),

                "rate_limited" => Pick(
                    "Слишком много запросов. Повторите попытку позже.",
                    "Too many requests. Try again later."),

                "settings_saved" => Pick(
                    "Настройки сохранены.",
                    "Settings saved."),

                "settings_invalid" => Pick(
                    "Проверьте адреса, порт и путь установки.",
                    "Check the addresses, port and installation path."),

                "settings_load_failed" => Pick(
                    "Не удалось прочитать настройки. Использованы значения по умолчанию.",
                    "Settings could not be loaded. Defaults are being used."),

                "settings_save_failed" => Pick(
                    "Не удалось сохранить настройки.",
                    "Settings could not be saved."),

                "logout_required" => Pick(
                    "Перед изменением адреса API выйдите из аккаунта.",
                    "Sign out before changing the API address."),

                "cancelled" => Pick(
                    "Операция отменена.",
                    "Operation cancelled."),

                "local_error" => Pick(
                    "Не удалось выполнить операцию.",
                    "The operation could not be completed."),

                "game_ticket_request" => Pick(
                    "Получение игрового тикета...",
                    "Requesting game ticket..."),

                "game_ticket_invalid" => Pick(
                    "Игровой тикет недействителен или просрочен.",
                    "The game ticket is invalid or expired."),

                "game_starting" => Pick(
                    "Запуск игрового клиента...",
                    "Starting game client..."),

                "game_started" => Pick(
                    "Игровой клиент успешно запущен.",
                    "Game client started successfully."),

                "game_client_missing" => Pick(
                    "Client.exe не найден. Проверьте путь установки.",
                    "Client.exe was not found. Check the installation path."),

                "game_already_running" => Pick(
                    "Игровой клиент уже запущен.",
                    "The game client is already running."),

                "game_launch_failed" => Pick(
                    "Не удалось запустить или авторизовать игровой клиент.",
                    "Unable to start or authenticate the game client."),

                "game_launch_timeout" => Pick(
                    "Превышено время ожидания запуска клиента.",
                    "Game client startup timed out."),

                "game_host_unsupported" => Pick(
                    "На текущем этапе поддерживается только локальный игровой сервер.",
                    "Only a local game server is supported at this stage."),

                _ => Pick(
                    "Неизвестная ошибка.",
                    "Unknown error.")
            };
        }
    }
}
