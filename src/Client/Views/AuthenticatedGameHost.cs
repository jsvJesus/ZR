using System.Diagnostics;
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

namespace Client.Views;

internal sealed class AuthenticatedGameHost : Window
{
    private readonly LaunchReceiver _receiver;
    private readonly CancellationTokenSource _lifetime = new();

    private readonly DispatcherTimer _poll = new()
    {
        Interval = TimeSpan.FromMilliseconds(33)
    };

    private readonly LoadingScreen _loadingScreen;

    private MainMenuView? _mainMenu;
    private ClientConnection? _connection;
    private MenuResources? _resources;
    private ConnectionState? _lastNetworkState;

    private string? _failure;
    private bool _startupReported;
    private bool _loadingActive;
    private bool _closed;

    internal MenuResources? Resources => _resources;
    internal ClientConnection? Connection => _connection;

    public AuthenticatedGameHost(LaunchReceiver receiver)
    {
        _receiver = receiver;

        Title = "ZoneReborn";

        Width = 1280;
        Height = 720;

        MinWidth = 640;
        MinHeight = 480;

        WindowStartupLocation =
            WindowStartupLocation.CenterScreen;

        _loadingScreen = new LoadingScreen();
        _loadingScreen.CloseRequested += Close;

        Content = _loadingScreen;

        _poll.Tick += OnPoll;

        Opened += OnOpened;
        Closed += OnClosed;
    }

    private async void OnOpened(object? sender, EventArgs e)
    {
        Opened -= OnOpened;

        _loadingActive = true;

        try
        {
            await LoadClientAsync(_lifetime.Token);
        }
        catch (OperationCanceledException) when (_closed)
        {
        }
        catch (Exception exception)
        {
            if (!_closed)
            {
                SetFailure(exception.Message);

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

        ClientSettings clientSettings = ClientSettings.Load();

        Width = clientSettings.WindowWidth;
        Height = clientSettings.WindowHeight;

        LaunchRequest request = _receiver.TakeRequest();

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

        // Application startup does not require a server connection.
        await _receiver.ReportAsync(
            LaunchStatus.Started,
            cancellationToken);

        _startupReported = true;

        await TryStartConnectionAsync(
            request,
            cancellationToken);

        Report(
            3,
            ClientText.Get(
                "Preparing main menu...",
                "Подготовка главного меню..."));

        _resources = await MenuResources.LoadAsync(
            Report,
            cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        OnLoadingCompleted();
    }

    private async Task TryStartConnectionAsync(
        LaunchRequest request,
        CancellationToken cancellationToken)
    {
        if (request.GameTicket is not { } ticket ||
            request.TicketExpiresAtUtc is not { } expiresAt ||
            expiresAt <= DateTimeOffset.UtcNow)
        {
            SetNetworkOffline();
            return;
        }

        try
        {
            NetworkClientSettings networkSettings =
                NetworkClientSettings.Load();

            if (networkSettings.IsolatedDevelopment)
            {
                SetNetworkOffline();
                return;
            }

            Report(
                2,
                ClientText.Get(
                    "Checking public catalog...",
                    "Проверка публичного каталога..."));

            PublicCatalogIdentity catalog =
                await Task.Run(
                    () => PublicCatalogIdentity.Read(
                        networkSettings.ResolvePublicDataRoot()),
                    cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            if (expiresAt <= DateTimeOffset.UtcNow)
            {
                SetNetworkOffline();
                return;
            }

            _loadingScreen.SetConnection(
                ClientText.Get(
                    "Connecting to game server...",
                    "Подключение к игровому серверу..."),
                connected: false);

            _connection = new ClientConnection(
                request.Port,
                catalog,
                isolatedDevelopment: false,
                gameTicket: ticket);

            _connection.Start();

            _poll.Start();
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            Trace.TraceWarning(
                "Game connection initialization failed: {0}",
                exception.GetType().Name);

            SetNetworkOffline();
        }
    }

    private void OnPoll(object? sender, EventArgs e)
    {
        if (_closed || _connection is not { } connection)
        {
            return;
        }

        try
        {
            connection.Poll();

            ConnectionState state = connection.State;

            switch (state)
            {
                case ConnectionState.Connected:
                {
                    if (_mainMenu is not null)
                    {
                        _mainMenu.UpdateConnection(connection);
                    }
                    else if (_lastNetworkState != state)
                    {
                        _loadingScreen.SetConnection(
                            ClientText.Get(
                                "Server connection established",
                                "Подключение к серверу установлено"),
                            connected: true);
                    }

                    break;
                }

                case ConnectionState.Failed:
                case ConnectionState.Stopped:
                {
                    SetNetworkOffline();
                    return;
                }
            }

            _lastNetworkState = state;
        }
        catch (Exception exception)
        {
            Trace.TraceWarning(
                "Game connection polling failed: {0}",
                exception.GetType().Name);

            SetNetworkOffline();
        }
    }

    private void SetNetworkOffline()
    {
        _poll.Stop();

        _connection?.Dispose();
        _connection = null;
        _lastNetworkState = null;

        if (_closed)
        {
            return;
        }

        if (_mainMenu is not null)
        {
            _mainMenu.ShowOffline();
        }
        else
        {
            _loadingScreen.SetConnection(
                ClientText.Get(
                    "Offline mode",
                    "Автономный режим"),
                connected: false);
        }
    }

    private void Report(int completedSteps, string message)
    {
        if (_closed || _failure is not null)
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
            _resources is not { } resources)
        {
            return;
        }

        _loadingScreen.ShowReady(
            ClientText.Get(
                "Opening main menu...",
                "Открытие главного меню..."));

        MainMenuView menu = new(resources);

        menu.ExitRequested += Close;
        menu.ReturnToLauncherRequested += ReturnToLauncher;

        _mainMenu = menu;

        if (_connection is { IsConnected: true } connection)
        {
            menu.UpdateConnection(connection);
        }
        else if (_connection is not null)
        {
            menu.ShowConnecting();
        }
        else
        {
            menu.ShowOffline();
        }

        Content = menu;

        _loadingScreen.Dispose();
    }

    private void ReturnToLauncher()
    {
        if (_closed ||
            _connection is not null)
        {
            return;
        }

        string executablePath = Path.Combine(
            AppContext.BaseDirectory,
            "Launcher.exe");

        if (!File.Exists(executablePath))
        {
            _mainMenu?.ShowLauncherError();
            return;
        }

        try
        {
            ProcessStartInfo startInfo = new()
            {
                FileName = executablePath,
                WorkingDirectory = AppContext.BaseDirectory,
                UseShellExecute = false
            };

            using Process? process = Process.Start(startInfo);

            if (process is null)
            {
                _mainMenu?.ShowLauncherError();
                return;
            }

            Close();
        }
        catch (Exception exception)
        {
            Trace.TraceWarning(
                "Unable to start launcher: {0}",
                exception.GetType().Name);

            _mainMenu?.ShowLauncherError();
        }
    }

    private void SetFailure(string message)
    {
        if (_closed || _failure is not null)
        {
            return;
        }

        _failure = message;

        _lifetime.Cancel();

        _poll.Stop();

        _connection?.Dispose();
        _connection = null;
        _resources = null;

        _loadingScreen.ShowError(message);
    }

    private async Task ReportFailureAsync()
    {
        if (_closed || _startupReported)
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

    private void OnClosed(object? sender, EventArgs e)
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
            _mainMenu.ReturnToLauncherRequested -= ReturnToLauncher;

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
