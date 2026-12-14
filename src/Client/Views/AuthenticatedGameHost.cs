using Avalonia.Controls;
using Avalonia.Threading;
using Client.Configuration;
using Client.Launch;
using Client.Loading;
using Client.Localization;
using Client.Views.MainMenu;
using Network.Client;
using Network.Data;
using Runtime.UI.Hud;
using Shared.Launch;

namespace Client.Views
{
    internal sealed class AuthenticatedGameHost : Window
    {
        private readonly LaunchReceiver _receiver;

        private readonly CancellationTokenSource _lifetime =
            new();

        private readonly TaskCompletionSource<bool>
            _connected = new(
                TaskCreationOptions.RunContinuationsAsynchronously);

        private readonly DispatcherTimer _poll = new()
        {
            Interval = TimeSpan.FromMilliseconds(33)
        };

        private readonly LoadingScreen _loadingScreen;

        private MainMenuView? _mainMenu;

        private ClientConnection? _connection;

        private MenuResources? _resources;

        private string? _failure;

        private bool _startupReported;

        private bool _loadingActive;

        private bool _closed;

        internal MenuResources? Resources => _resources;

        internal ClientConnection? Connection => _connection;

        public AuthenticatedGameHost(
            LaunchReceiver receiver)
        {
            _receiver = receiver;

            Title = "ZoneReborn";

            Width = 1280;
            Height = 720;

            MinWidth = 640;
            MinHeight = 480;

            CanResize = true;
            CanMaximize = true;
            CanMinimize = true;

            WindowDecorations = WindowDecorations.Full;
            ExtendClientAreaToDecorationsHint = false;

            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            WindowState = WindowState.Maximized;

            _loadingScreen = new LoadingScreen();

            _loadingScreen.CloseRequested += Close;

            Content = _loadingScreen;

            _poll.Tick += OnPoll;

            Opened += OnOpened;
            Closed += OnClosed;
        }

        private async void OnOpened(
            object? sender,
            EventArgs e)
        {
            Opened -= OnOpened;

            _loadingActive = true;

            CancellationToken cancellationToken =
                _lifetime.Token;

            try
            {
                await LoadClientAsync(
                    cancellationToken);
            }
            catch (OperationCanceledException)
                when (_closed)
            {
            }
            catch (Exception exception)
            {
                if (!_closed)
                {
                    SetFailure(
                        _failure ??
                        exception.Message);

                    if (!_startupReported)
                    {
                        await ReportFailureAsync();
                    }
                }
            }
            finally
            {
                _loadingActive = false;

                if (_closed)
                {
                    _lifetime.Dispose();
                }
            }
        }

        private async Task LoadClientAsync(
            CancellationToken cancellationToken)
        {
            Report(
                0,
                ClientText.Get(
                    "Reading client settings...",
                    "Чтение настроек клиента..."));

            _ = ClientSettings.Load();

            NetworkClientSettings networkSettings =
                NetworkClientSettings.Load();

            if (networkSettings.IsolatedDevelopment)
            {
                throw new InvalidOperationException(
                    ClientText.Get(
                        "Launcher authentication requires normal network mode.",
                        "Для входа через лаунчер необходим обычный сетевой режим."));
            }

            LaunchRequest request =
                _receiver.TakeRequest();

            LaunchChannel.Validate(request);

            Report(
                1,
                ClientText.Get(
                    "Initializing user interface...",
                    "Инициализация интерфейса..."));

            await Dispatcher.UIThread.InvokeAsync(
                HudEngine.Initialize,
                DispatcherPriority.Background,
                cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            Report(
                2,
                ClientText.Get(
                    "Checking public catalog...",
                    "Проверка публичного каталога..."));

            PublicCatalogIdentity catalog =
                await Task.Run(
                    () => PublicCatalogIdentity.Read(
                        ZoneReborn.World.Data.CatalogPublication.ResolvePackageRoot(
                            ZoneReborn.World.Assets.AssetPaths.FromApplication(), networkSettings.ResolvePublicDataRoot(), serverAudience: false)),
                    cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            LaunchChannel.Validate(request);

            Report(
                3,
                ClientText.Get(
                    "Connecting to game server...",
                    "Подключение к игровому серверу..."));

            _connection = new ClientConnection(
                request.Port,
                catalog,
                isolatedDevelopment: false,
                gameTicket: request.GameTicket);

            _connection.Start();

            _poll.Start();

            await _connected.Task.WaitAsync(
                cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            if (_connection?.IsConnected != true)
            {
                throw new InvalidOperationException(
                    ClientText.Get(
                        "Unable to establish a game session.",
                        "Не удалось установить игровую сессию."));
            }

            await _receiver.ReportAsync(
                LaunchStatus.Started,
                cancellationToken);

            _startupReported = true;

            _loadingScreen.SetConnection(
                ClientText.Get(
                    "Server connection established",
                    "Подключение к серверу установлено"),
                connected: true);

            _resources = await MenuResources.LoadAsync(
                Report,
                cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            if (_connection?.IsConnected != true)
            {
                throw new InvalidOperationException(
                    ClientText.Get(
                        "Game session was lost.",
                        "Игровая сессия была потеряна."));
            }

            OnLoadingCompleted();
        }

        private void OnPoll(
            object? sender,
            EventArgs e)
        {
            if (_closed ||
                _connection is not { } connection)
            {
                return;
            }

            try
            {
                connection.Poll();

                switch (connection.State)
                {
                    case ConnectionState.Connecting:
                    {
                        Report(
                            3,
                            ClientText.Get(
                                "Connecting to game server...",
                                "Подключение к игровому серверу..."));

                        break;
                    }

                    case ConnectionState.Handshaking:
                    {
                        Report(
                            3,
                            ClientText.Get(
                                "Checking network protocol...",
                                "Проверка сетевого протокола..."));

                        break;
                    }

                    case ConnectionState.Authenticating:
                    {
                        Report(
                            3,
                            ClientText.Get(
                                "Authenticating game session...",
                                "Авторизация игровой сессии..."));

                        break;
                    }

                    case ConnectionState.Connected:
                    {
                        _connected.TrySetResult(true);

                        _mainMenu?.UpdateConnection(connection);

                        break;
                    }

                    case ConnectionState.Failed:
                    case ConnectionState.Stopped:
                    {
                        SetFailure(
                            connection.LastError ??
                            ClientText.Get(
                                "Server connection lost.",
                                "Соединение с сервером потеряно."));

                        break;
                    }
                }
            }
            catch (Exception exception)
            {
                SetFailure(
                    exception.Message);
            }
        }

        private void Report(
            int completedSteps,
            string message)
        {
            if (_closed ||
                _failure is not null)
            {
                return;
            }

            _loadingScreen.SetProgress(
                completedSteps,
                message);
        }

        private void OnLoadingCompleted()
        {
            if (_closed ||
                _failure is not null ||
                _resources is not { } resources ||
                _connection is not { IsConnected: true } connection)
            {
                return;
            }

            _loadingScreen.ShowReady(
                ClientText.Get(
                    "Opening main menu...",
                    "Открытие главного меню..."));

            MainMenuView menu = new(resources);

            menu.ExitRequested += Close;

            menu.UpdateConnection(connection);

            Content = menu;

            _mainMenu = menu;

            _loadingScreen.Dispose();
        }

        private void SetFailure(string message)
        {
            if (_closed ||
                _failure is not null)
            {
                return;
            }

            _failure = message;

            _lifetime.Cancel();

            _poll.Stop();

            _connection?.Dispose();

            _connection = null;

            _resources = null;

            if (_mainMenu is not null)
            {
                _mainMenu.ShowConnectionLost(message);

                return;
            }

            _loadingScreen.SetConnection(
                ClientText.Get(
                    "Server connection unavailable",
                    "Соединение не установлено"),
                connected: false);

            _loadingScreen.ShowError(message);
        }

        private async Task ReportFailureAsync()
        {
            if (_closed ||
                _startupReported)
            {
                return;
            }

            try
            {
                using CancellationTokenSource timeout =
                    new(TimeSpan.FromSeconds(2));

                await _receiver.ReportAsync(
                    LaunchStatus.Failed,
                    timeout.Token);
            }
            catch
            {
            }

            if (!_closed)
            {
                Close();
            }
        }

        private void OnClosed(
            object? sender,
            EventArgs e)
        {
            _closed = true;

            _lifetime.Cancel();

            _poll.Stop();

            _poll.Tick -= OnPoll;

            _connection?.Dispose();

            _connection = null;

            _resources = null;

            _receiver.Dispose();

            _loadingScreen.CloseRequested -= Close;

            Content = null;

            if (_mainMenu is not null)
            {
                _mainMenu.ExitRequested -= Close;

                _mainMenu.Dispose();

                _mainMenu = null;
            }

            _loadingScreen.Dispose();

            if (!_loadingActive)
            {
                _lifetime.Dispose();
            }
        }
    }
}
