using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Client.Configuration;
using Client.Launch;
using Network.Client;
using Network.Data;
using Shared.Launch;

namespace Client.Views
{
    internal sealed class AuthenticatedGameHost : Window
    {
        private readonly LaunchReceiver _receiver;

        private readonly CancellationTokenSource _lifetime =
            new();

        private readonly DispatcherTimer _poll = new()
        {
            Interval = TimeSpan.FromMilliseconds(33)
        };

        private readonly TextBlock _status = new()
        {
            Text = "Инициализация клиента...",
            FontSize = 20,
            Foreground = Brushes.White,
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center
        };

        private readonly TextBlock _details = new()
        {
            FontSize = 15,
            Foreground = Brushes.Gray,
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center
        };

        private ClientConnection? _connection;

        private bool _startupReported;

        private bool _closed;

        public AuthenticatedGameHost(LaunchReceiver receiver)
        {
            _receiver = receiver;

            Title = "ZoneReborn";

            Width = 1280;
            Height = 720;

            MinWidth = 640;
            MinHeight = 480;

            Background = new SolidColorBrush(
                Color.Parse("#10110F"));

            WindowStartupLocation =
                WindowStartupLocation.CenterScreen;

            Content = new StackPanel
            {
                Margin = new Thickness(40),

                Spacing = 18,

                VerticalAlignment =
                    VerticalAlignment.Center,

                Children =
                {
                    _status,
                    _details
                }
            };

            _poll.Tick += OnPoll;

            Opened += OnOpened;
            Closed += OnClosed;
        }

        private async void OnOpened(
            object? sender,
            EventArgs e)
        {
            Opened -= OnOpened;

            CancellationToken cancellationToken =
                _lifetime.Token;

            try
            {
                ClientSettings clientSettings =
                    ClientSettings.Load();

                Width = clientSettings.WindowWidth;
                Height = clientSettings.WindowHeight;

                NetworkClientSettings networkSettings =
                    NetworkClientSettings.Load();

                if (networkSettings.IsolatedDevelopment)
                {
                    throw new InvalidOperationException(
                        "Account authentication requires the normal network mode.");
                }

                LaunchRequest request =
                    _receiver.TakeRequest();

                LaunchChannel.Validate(request);

                _status.Text =
                    "Проверка публичного каталога...";

                PublicCatalogIdentity catalog =
                    await Task.Run(
                        () => PublicCatalogIdentity.Read(
                            networkSettings.ResolvePublicDataRoot()),
                        cancellationToken);

                cancellationToken.ThrowIfCancellationRequested();

                if (_closed)
                {
                    return;
                }

                LaunchChannel.Validate(request);

                _status.Text =
                    "Подключение к игровому серверу...";

                _connection = new ClientConnection(
                    request.Port,
                    catalog,
                    isolatedDevelopment: false,
                    gameTicket: request.GameTicket);

                _connection.Start();

                _poll.Start();
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
            }
            catch
            {
                await FailAsync(
                    "Не удалось инициализировать игровой клиент.");
            }
        }

        private async void OnPoll(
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
                        _status.Text =
                            "Подключение к серверу...";

                        break;
                    }

                    case ConnectionState.Handshaking:
                    {
                        _status.Text =
                            "Проверка сетевого протокола...";

                        break;
                    }

                    case ConnectionState.Authenticating:
                    {
                        _status.Text =
                            "Авторизация игровой сессии...";

                        break;
                    }

                    case ConnectionState.Connected:
                    {
                        ShowConnectedState(connection);

                        if (!_startupReported)
                        {
                            await ReportStartedAsync();
                        }

                        break;
                    }

                    case ConnectionState.Failed:
                    case ConnectionState.Stopped:
                    {
                        await FailAsync(
                            connection.LastError ??
                            "Соединение с сервером потеряно.");

                        break;
                    }
                }
            }
            catch
            {
                await FailAsync(
                    "Ошибка игровой сетевой сессии.");
            }
        }

        private void ShowConnectedState(
            ClientConnection connection)
        {
            _status.Text =
                "Авторизация игрового клиента выполнена.";

            _status.Foreground =
                new SolidColorBrush(
                    Color.Parse("#A8BD70"));

            _details.Text =
                $"Сессия: {connection.SessionId:N}\n" +
                $"Игровой сервер: {connection.ServerTickRate} Hz\n" +
                $"Ping: {connection.Ping} мс";
        }

        private async Task ReportStartedAsync()
        {
            if (_startupReported || _closed)
            {
                return;
            }

            _startupReported = true;

            _poll.Stop();

            try
            {
                await _receiver.ReportAsync(
                    LaunchStatus.Started,
                    _lifetime.Token);

                if (!_closed)
                {
                    _poll.Start();
                }
            }
            catch
            {
                if (!_closed)
                {
                    Close();
                }
            }
        }

        private async Task FailAsync(string message)
        {
            if (_closed)
            {
                return;
            }

            _poll.Stop();

            _connection?.Dispose();
            _connection = null;

            _status.Text =
                "Ошибка подключения";

            _status.Foreground =
                Brushes.IndianRed;

            _details.Text = message;

            if (_startupReported)
            {
                return;
            }

            _startupReported = true;

            try
            {
                await _receiver.ReportAsync(
                    LaunchStatus.Failed,
                    _lifetime.Token);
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

            _receiver.Dispose();

            _lifetime.Dispose();
        }
    }
}
