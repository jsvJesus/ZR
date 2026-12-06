using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Network.Client;
using Network.Data;
using Network.Protocol;

namespace Runtime.UI.Networking;

/// <summary>The shared Client/Editor connection shell. Never starts local gameplay.</summary>
public sealed class NetworkSessionPanel : UserControl, IDisposable
{
    private NetworkClientSettings _settings = new();
    private ClientConnection? _connection;
    private readonly DispatcherTimer _poll = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly TextBox _port = new() { Width = 90, PlaceholderText = "Порт", Text = "27015", MaxLength = 5 };
    private readonly TextBox _draft = new() { PlaceholderText = "Сообщение участникам лобби", MaxLength = NetworkProtocol.MaxChatLength };
    private readonly Button _connect = new() { Content = "Подключиться" };
    private readonly Button _disconnect = new() { Content = "Отключиться", IsEnabled = false };
    private readonly Button _send = new() { Content = "Отправить", IsEnabled = false };
    private readonly TextBlock _status = new() { Text = "Готов к подключению", TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _error = new() { Foreground = Brushes.IndianRed, TextWrapping = TextWrapping.Wrap };
    private readonly ObservableCollection<string> _history = new();
    private long _messageRevision = -1;
    private string? _lastNetworkError;
    private bool _disposed;

    private readonly TextBox _gameTicket = new()
    {
        PlaceholderText = "Одноразовый игровой билет",
        PasswordChar = '*',
        MaxLength = 101,
        IsVisible = false
    };

    private readonly TextBlock _modeDescription = new()
    {
        Foreground = Brushes.Goldenrod,
        TextWrapping = TextWrapping.Wrap
    };

    public NetworkSessionPanel()
    {
        var messages = new ListBox { ItemsSource = _history, MinHeight = 160 };
        var endpoint = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 10,
            Children = { new TextBlock { Text = "Сервер 127.0.0.1:", VerticalAlignment = VerticalAlignment.Center }, _port, _connect, _disconnect }
        };
        var composer = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 10 };
        composer.Children.Add(_draft);
        Grid.SetColumn(_send, 1);
        composer.Children.Add(_send);

        var layout = new Grid
        {
            Margin = new Thickness(28), RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,Auto,*,Auto"), RowSpacing = 14
        };
        AddRow(layout, new TextBlock { Text = "ZoneReborn · Network Play", FontSize = 26 }, 0);
        AddRow(
            layout,
            _modeDescription,
            1);

        AddRow(
            layout,
            new StackPanel
            {
                Spacing = 8,
                Children =
                {
                    endpoint,
                    _gameTicket
                }
            },
            2);
        AddRow(layout, _status, 3);
        AddRow(layout, _error, 4);
        AddRow(layout, messages, 5);
        AddRow(layout, composer, 6);
        Content = layout;

        _connect.Click += (_, _) => Connect();
        _disconnect.Click += (_, _) => Disconnect();
        _send.Click += (_, _) => Send();
        _draft.KeyDown += (_, args) =>
        {
            if (args.Key == Key.Enter) { Send(); args.Handled = true; }
        };
        _poll.Tick += Poll;
        DetachedFromVisualTree += (_, _) => Dispose();
        try
        {
            _settings = NetworkClientSettings.Load();
            _port.Text = _settings.Port.ToString();

            _gameTicket.IsVisible =
                !_settings.IsolatedDevelopment;

            _modeDescription.Text =
                _settings.IsolatedDevelopment
                    ? "Изолированная сессия разработки · без входа в аккаунт"
                    : "Авторизация аккаунта · защищённое сетевое лобби";
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            _error.Text = exception.Message;
            _connect.IsEnabled = false;
        }
    }

    private static void AddRow(Grid layout, Control control, int row)
    {
        Grid.SetRow(control, row);
        layout.Children.Add(control);
    }

    private void Connect()
    {
        if (_disposed)
        {
            return;
        }

        Disconnect();

        try
        {
            if (!int.TryParse(
                    _port.Text,
                    out int port) ||
                port is < 1 or > 65535)
            {
                throw new InvalidDataException(
                    "Укажите порт сервера от 1 до 65535.");
            }

            string? gameTicket =
                _settings.IsolatedDevelopment
                    ? null
                    : _gameTicket.Text?.Trim();

            _gameTicket.Text = string.Empty;

            _status.Text =
                "Проверка публичного каталога…";

            PublicCatalogIdentity catalog =
                PublicCatalogIdentity.Read(
                    _settings.ResolvePublicDataRoot());

            _connection = new ClientConnection(
                port,
                catalog,
                _settings.IsolatedDevelopment,
                gameTicket);

            _connection.Start();

            _messageRevision = -1;

            _poll.Start();

            Refresh();
        }
        catch (Exception exception)
        {
            Disconnect();

            _status.Text =
                "Подключение не выполнено";

            _error.Text = exception.Message;
        }
    }

    private void Poll(object? sender, EventArgs args)
    {
        if (_disposed || _connection == null) return;
        try
        {
            _connection.Poll();
            Refresh();
            if (_connection.State is ConnectionState.Failed or ConnectionState.Stopped) _poll.Stop();
        }
        catch (Exception exception)
        {
            Disconnect();
            _status.Text = "Сетевая сессия остановлена";
            _error.Text = exception.Message;
        }
    }

    private void Refresh()
    {
        ClientConnection connection = _connection!;
        if (_lastNetworkError != connection.LastError)
        {
            _lastNetworkError = connection.LastError;
            _error.Text = connection.LastError ?? string.Empty;
        }
        _status.Text = connection.State switch
        {
            ConnectionState.Connecting => "Подключение к серверу…",
            ConnectionState.Handshaking => "Проверка версии протокола и публичного каталога…",
            ConnectionState.Authenticating => "Проверка защищённой сессии…",
            ConnectionState.Connected => $"Подключён: {connection.DisplayName} · участников: {connection.ConnectedSessions} · RTT: {connection.RoundTripTimeMilliseconds?.ToString("F0") ?? "—"} мс · Ping: {connection.Ping} мс\nСессия: {connection.SessionId:N} · подключение №{connection.ConnectionGeneration}",
            ConnectionState.WaitingToReconnect => $"Связь потеряна. Переподключение {connection.ReconnectAttempt}/10 через {connection.ReconnectDelayMilliseconds / 1000.0:F1} с…",
            ConnectionState.Failed => "Не удалось установить сессию. Исправьте причину и нажмите «Подключиться».",
            _ => "Отключён"
        };
        bool terminal = connection.State is ConnectionState.Failed or ConnectionState.Stopped;
        _connect.IsEnabled = terminal;
        _port.IsEnabled = terminal;
        _gameTicket.IsEnabled = terminal;
        _disconnect.IsEnabled = !terminal;
        _send.IsEnabled = _draft.IsEnabled = connection.IsConnected;
        if (_messageRevision == connection.MessageRevision) return;
        _messageRevision = connection.MessageRevision;
        _history.Clear();
        foreach (var message in connection.Messages) _history.Add($"{message.DisplayName}: {message.Text}");
    }

    private void Send()
    {
        if (_disposed || _connection?.IsConnected != true) return;
        try
        {
            if (_connection.TrySendChat((_draft.Text ?? string.Empty).Trim()))
            {
                _draft.Text = string.Empty;
                _error.Text = string.Empty;
            }
            else _error.Text = $"Сообщение должно содержать 1–{NetworkProtocol.MaxChatLength} символов; не более двух сообщений в секунду.";
        }
        catch (Exception exception)
        {
            Disconnect();
            _error.Text = exception.Message;
        }
    }

    private void Disconnect()
    {
        _poll.Stop();
        ClientConnection? connection = _connection;
        _connection = null;
        connection?.Dispose();
        _status.Text = "Отключён";
        _error.Text = string.Empty;
        _lastNetworkError = null;
        _history.Clear();
        _draft.Text = string.Empty;
        _send.IsEnabled = _draft.IsEnabled = _disconnect.IsEnabled = false;
        _connect.IsEnabled = _port.IsEnabled = true;
        _gameTicket.IsEnabled = true;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Disconnect();
        _gameTicket.Text = string.Empty;
        _poll.Tick -= Poll;
    }
}
