using Avalonia;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Launcher.ViewModels;
using ZoneReborn.Bootstrap;

namespace Launcher.Views
{
    public sealed partial class MainWindow : Window
    {
        private const string EyeOpen =
            "M0,10 C6,1 18,1 24,10 C18,19 6,19 0,10 Z " +
            "M4,10 C8,4 16,4 20,10 C16,16 8,16 4,10 Z " +
            "M12,7 A3,3 0 1 0 12,13 A3,3 0 1 0 12,7 Z";

        private const string EyeClosed =
            EyeOpen +
            " M1,20 L23,0 L25,2 L3,22 Z";

        private readonly MainWindowViewModel _viewModel;

        private readonly DispatcherTimer _sessionTimer;

        private readonly Dictionary<string, Bitmap> _bitmaps =
            new(StringComparer.OrdinalIgnoreCase);

        private readonly string _resourceRoot = Path.Combine(
            ApplicationLayout.Root,
            "packs",
            "ui",
            "launcher");

        private bool _closed;
        private bool _launchInProgress;
        private bool _closeAfterLaunch;

        public MainWindow()
        {
            AvaloniaXamlLoader.Load(this);

            _viewModel = new MainWindowViewModel();
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;

            DataContext = _viewModel;

            _sessionTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };

            _sessionTimer.Tick += OnSessionTimerTick;

            Opened += OnOpened;
            Closing += OnClosing;
            Closed += OnClosed;

            LoadLauncherImages();
            LoadContent();
            WireActionButtons();
            UpdatePasswordIcon(false);
            UpdateAllActionButtons();
        }

        private async void OnOpened(
            object? sender,
            EventArgs e)
        {
            _sessionTimer.Start();

            if (_viewModel.StatusMessage !=
                _viewModel.Labels.Message("settings_load_failed"))
            {
                await _viewModel.RefreshStatusAsync();
            }

            UpdateAllActionButtons();
        }

        private void OnClosed(
            object? sender,
            EventArgs e)
        {
            _closed = true;

            _sessionTimer.Stop();
            _sessionTimer.Tick -= OnSessionTimerTick;
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;

            ClearPasswords();

            _viewModel.Dispose();

            ItemsControl? newsList =
                this.FindControl<ItemsControl>("NewsList");

            if (newsList is not null)
            {
                newsList.ItemsSource = null;
            }

            ClearImage("NewsBackground");
            ClearImage("CharacterImage");
            ClearImage("LogoImage");

            ReleaseActionButton("LoginActionButton", "LoginButton");
            ReleaseActionButton("RegisterActionButton", "RegisterButton");
            ReleaseActionButton("SaveSettingsActionButton", "SaveSettingsButton");
            ReleaseActionButton("PlayActionButton", "PlayButton");

            ReleaseSocialButton("DiscordButton");
            ReleaseSocialButton("YouTubeButton");

            foreach (Bitmap bitmap in _bitmaps.Values)
            {
                bitmap.Dispose();
            }

            _bitmaps.Clear();
        }

        private void ReleaseActionButton(
            string buttonName,
            string prefix)
        {
            Button? button = this.FindControl<Button>(buttonName);

            if (button is not null)
            {
                button.PropertyChanged -= OnActionButtonPropertyChanged;
            }

            ClearImage(prefix + "Active");
            ClearImage(prefix + "Inactive");
            ClearImage(prefix + "Disabled");
        }

        private void ReleaseSocialButton(string buttonName)
        {
            Button? button = this.FindControl<Button>(buttonName);

            if (button is not null)
            {
                button.PropertyChanged -= OnActionButtonPropertyChanged;
            }

            ClearImage(buttonName + "Texture");
        }

        private void OnViewModelPropertyChanged(
            object? sender,
            PropertyChangedEventArgs e)
        {
            Dispatcher.UIThread.Post(UpdateAllActionButtons);
        }

        private void WireActionButtons()
        {
            WireActionButton("LoginActionButton");
            WireActionButton("RegisterActionButton");
            WireActionButton("SaveSettingsActionButton");
            WireActionButton("PlayActionButton");
            WireActionButton("DiscordButton");
            WireActionButton("YouTubeButton");
        }

        private void WireActionButton(string name)
        {
            Button? button = this.FindControl<Button>(name);

            if (button is not null)
            {
                button.PropertyChanged += OnActionButtonPropertyChanged;
            }
        }

        private void OnActionButtonPropertyChanged(
            object? sender,
            AvaloniaPropertyChangedEventArgs e)
        {
            if (_closed)
            {
                return;
            }

            if (e.Property == InputElement.IsPointerOverProperty ||
                e.Property == InputElement.IsEffectivelyEnabledProperty)
            {
                UpdateAllActionButtons();
            }
        }

        private void UpdateAllActionButtons()
        {
            if (_closed)
            {
                return;
            }

            UpdateActionButton(
                "LoginActionButton",
                "LoginButton");

            UpdateActionButton(
                "RegisterActionButton",
                "RegisterButton");

            UpdateActionButton(
                "SaveSettingsActionButton",
                "SaveSettingsButton");

            UpdateActionButton(
                "PlayActionButton",
                "PlayButton");

            UpdateSocialButton(
                "DiscordButton",
                "ds");

            UpdateSocialButton(
                "YouTubeButton",
                "yt");
        }

        private void UpdateActionButton(
            string buttonName,
            string prefix)
        {
            Button? button = this.FindControl<Button>(buttonName);

            if (button is null)
            {
                return;
            }

            bool enabled = button.IsEffectivelyEnabled;
            bool hovered = enabled && button.IsPointerOver;

            SetTextureOpacity(
                prefix + "Active",
                hovered);

            SetTextureOpacity(
                prefix + "Inactive",
                enabled && !hovered);

            SetTextureOpacity(
                prefix + "Disabled",
                !enabled);
        }

        private void SetTextureOpacity(
            string controlName,
            bool visible)
        {
            Image? image = this.FindControl<Image>(controlName);

            if (image is null)
            {
                return;
            }

            image.IsVisible = true;
            image.Opacity = visible ? 1.0 : 0.0;
            image.IsHitTestVisible = false;
        }

        private void UpdateSocialButton(
            string buttonName,
            string texturePrefix)
        {
            Button? button = this.FindControl<Button>(buttonName);

            Image? image = this.FindControl<Image>(
                buttonName + "Texture");

            if (button is null || image is null)
            {
                return;
            }

            bool hovered =
                button.IsEffectivelyEnabled &&
                button.IsPointerOver;

            string state = hovered
                ? "active"
                : "inactive";

            Bitmap? bitmap = LoadBitmap(
                $"buttons/social/{texturePrefix}_{state}.png");

            bitmap ??= LoadBitmap(
                $"buttons/social/{texturePrefix}_inactive.png");

            image.Source = bitmap;
        }

        private void LoadLauncherImages()
        {
            LoadImage("NewsBackground", "background.png");
            LoadImage("CharacterImage", "character.png");
            LoadImage("LogoImage", "brand.png");

            LoadButtonTextures("LoginButton");
            LoadButtonTextures("RegisterButton");
            LoadButtonTextures("SaveSettingsButton");
            LoadButtonTextures("PlayButton");

            LoadBitmap("buttons/social/ds_active.png");
            LoadBitmap("buttons/social/ds_inactive.png");
            LoadBitmap("buttons/social/yt_active.png");
            LoadBitmap("buttons/social/yt_inactive.png");
        }

        private void LoadButtonTextures(string prefix)
        {
            SetImageSource(
                prefix + "Active",
                LoadBitmap("buttons/active.png"));

            SetImageSource(
                prefix + "Inactive",
                LoadBitmap("buttons/inactive.png"));

            SetImageSource(
                prefix + "Disabled",
                LoadBitmap("buttons/disabled.png"));
        }

        private Bitmap? LoadBitmap(string relativePath)
        {
            if (_bitmaps.TryGetValue(
                    relativePath,
                    out Bitmap? existing))
            {
                return existing;
            }

            string path = Path.Combine(
                _resourceRoot,
                relativePath);

            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                Bitmap bitmap = new(path);

                _bitmaps.Add(
                    relativePath,
                    bitmap);

                return bitmap;
            }
            catch
            {
                return null;
            }
        }

        private bool LoadImage(
            string controlName,
            string relativePath)
        {
            Image? image =
                this.FindControl<Image>(controlName);

            if (image is null)
            {
                return false;
            }

            Bitmap? bitmap = LoadBitmap(relativePath);

            image.Source = bitmap;

            return bitmap is not null;
        }

        private void SetImageSource(
            string controlName,
            Bitmap? bitmap)
        {
            Image? image =
                this.FindControl<Image>(controlName);

            if (image is not null)
            {
                image.Source = bitmap;
            }
        }

        private void ClearImage(string controlName)
        {
            Image? image =
                this.FindControl<Image>(controlName);

            if (image is not null)
            {
                image.Source = null;
            }
        }

        private void LoadContent()
        {
            if (_closed)
            {
                return;
            }

            LauncherContent? content = ReadContent();

            LoadNews(content?.News);

            SetSocialLink(
                "DiscordButton",
                content?.Social?.Discord);

            SetSocialLink(
                "YouTubeButton",
                content?.Social?.YouTube);
        }

        private LauncherContent? ReadContent()
        {
            string path = Path.Combine(
                _resourceRoot,
                "content.json");

            try
            {
                FileInfo file = new(path);

                if (!file.Exists ||
                    file.Length > 256 * 1024)
                {
                    return null;
                }

                string json = File.ReadAllText(path);

                return JsonSerializer.Deserialize<LauncherContent>(
                    json,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });
            }
            catch
            {
                return null;
            }
        }

        private void LoadNews(
            List<LauncherNewsEntry>? entries)
        {
            ItemsControl? newsList =
                this.FindControl<ItemsControl>("NewsList");

            TextBlock? newsEmpty =
                this.FindControl<TextBlock>("NewsEmpty");

            if (newsList is null ||
                newsEmpty is null)
            {
                return;
            }

            List<LauncherNewsCard> cards = [];

            bool english =
                _viewModel.Language == "en";

            CultureInfo culture =
                CultureInfo.GetCultureInfo(
                    english ? "en-US" : "ru-RU");

            if (entries is not null)
            {
                foreach (LauncherNewsEntry entry in entries.Take(30))
                {
                    string title = english
                        ? entry.TitleEn
                        : entry.TitleRu;

                    string description = english
                        ? entry.DescriptionEn
                        : entry.DescriptionRu;

                    if (string.IsNullOrWhiteSpace(title))
                    {
                        continue;
                    }

                    string? imagePath = entry.Image switch
                    {
                        "locations" => "news/locations.png",
                        "city" => "news/city.png",
                        "changelog" => "news/changelog.png",
                        _ => null
                    };

                    Bitmap? thumbnail = imagePath is null
                        ? null
                        : LoadBitmap(imagePath);

                    string dateText = string.Empty;

                    if (DateOnly.TryParseExact(
                            entry.Date,
                            "yyyy-MM-dd",
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None,
                            out DateOnly date))
                    {
                        dateText = date.ToString(
                            "dd MMM yyyy",
                            culture);
                    }

                    cards.Add(new LauncherNewsCard(
                        title,
                        description ?? string.Empty,
                        dateText,
                        thumbnail));
                }
            }

            newsList.ItemsSource = cards;
            newsEmpty.IsVisible = cards.Count == 0;
        }

        private void SetSocialLink(
            string controlName,
            string? address)
        {
            Button? button =
                this.FindControl<Button>(controlName);

            if (button is null)
            {
                return;
            }

            button.Tag = null;
            button.IsEnabled = false;

            if (!Uri.TryCreate(
                    address,
                    UriKind.Absolute,
                    out Uri? uri) ||
                uri.Scheme != Uri.UriSchemeHttps ||
                string.IsNullOrWhiteSpace(uri.Host) ||
                !string.IsNullOrEmpty(uri.UserInfo))
            {
                return;
            }

            button.Tag = uri;
            button.IsEnabled = true;
        }

        private void OnSocialClick(
            object? sender,
            RoutedEventArgs e)
        {
            if (sender is not Button
                {
                    Tag: Uri uri
                })
            {
                return;
            }

            if (uri.Scheme != Uri.UriSchemeHttps)
            {
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = uri.AbsoluteUri,
                    UseShellExecute = true
                });
            }
            catch
            {
                ToolTip.SetTip(
                    (Button)sender,
                    _viewModel.Labels.Message("local_error"));
            }
        }

        private void OnTogglePasswordClick(
            object? sender,
            RoutedEventArgs e)
        {
            TextBox? passwordInput =
                this.FindControl<TextBox>(
                    "LoginPasswordInput");

            if (passwordInput is null)
            {
                return;
            }

            passwordInput.RevealPassword =
                !passwordInput.RevealPassword;

            UpdatePasswordIcon(
                passwordInput.RevealPassword);
        }

        private void UpdatePasswordIcon(bool revealed)
        {
            PathIcon? icon =
                this.FindControl<PathIcon>(
                    "PasswordEyeIcon");

            if (icon is not null)
            {
                icon.Data = Geometry.Parse(
                    revealed ? EyeOpen : EyeClosed);
            }
        }

        private void OnSessionTimerTick(
            object? sender,
            EventArgs e)
        {
            _viewModel.CheckSessionExpiration();
        }

        private void OnTitleBarPointerPressed(
            object? sender,
            PointerPressedEventArgs e)
        {
            if (e.GetCurrentPoint(this)
                .Properties.IsLeftButtonPressed)
            {
                BeginMoveDrag(e);
            }
        }

        private void OnMinimizeClick(
            object? sender,
            RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void OnCloseClick(
            object? sender,
            RoutedEventArgs e)
        {
            Close();
        }

        private void OnSettingsClick(
            object? sender,
            RoutedEventArgs e)
        {
            if (!_viewModel.IsIdle)
            {
                return;
            }

            ClearPasswords();

            if (_viewModel.IsSettings)
            {
                _viewModel.BackFromSettings();
                return;
            }

            _viewModel.Navigate("settings");
        }

        private void OnBackFromSettingsClick(
            object? sender,
            RoutedEventArgs e)
        {
            _viewModel.BackFromSettings();
        }

        private void OnOpenRegistrationClick(
            object? sender,
            RoutedEventArgs e)
        {
            ClearPasswords();
            _viewModel.Navigate("register");
        }

        private void OnBackToLoginClick(
            object? sender,
            RoutedEventArgs e)
        {
            ClearPasswords();
            _viewModel.Navigate("login");
        }

        private async void OnLoginClick(
            object? sender,
            RoutedEventArgs e)
        {
            if (!_viewModel.CanSignIn)
            {
                return;
            }

            string login = GetInput("LoginInput");
            string password = GetInput("LoginPasswordInput");

            ClearPasswords();

            await _viewModel.LoginAsync(
                login,
                password);
        }

        private async void OnRegisterClick(
            object? sender,
            RoutedEventArgs e)
        {
            if (!_viewModel.CanSignIn)
            {
                return;
            }

            string login = GetInput("RegisterLoginInput");
            string email = GetInput("RegisterEmailInput");
            string password = GetInput("RegisterPasswordInput");
            string confirmation = GetInput("ConfirmPasswordInput");

            ClearPasswords();

            await _viewModel.RegisterAsync(
                login,
                email,
                password,
                confirmation);

            if (_closed ||
                !_viewModel.IsLogin)
            {
                return;
            }

            SetInput(
                "LoginInput",
                login.Trim());

            ClearInput("RegisterLoginInput");
            ClearInput("RegisterEmailInput");

            this.FindControl<TextBox>(
                "LoginPasswordInput")?.Focus();
        }

        private async void OnLogoutClick(
            object? sender,
            RoutedEventArgs e)
        {
            ClearPasswords();
            await _viewModel.LogoutAsync();
        }

        private async void OnRefreshStatusClick(
            object? sender,
            RoutedEventArgs e)
        {
            await _viewModel.RefreshStatusAsync();
        }

        private async void OnSaveSettingsClick(
            object? sender,
            RoutedEventArgs e)
        {
            await _viewModel.SaveSettingsAsync();

            if (!_closed)
            {
                LoadContent();
            }
        }

        private async void OnPlayClick(
            object? sender,
            RoutedEventArgs e)
        {
            if (_closed ||
                _launchInProgress ||
                !_viewModel.CanPlay)
            {
                return;
            }

            _launchInProgress = true;

            bool started = false;

            try
            {
                started =
                    await _viewModel.RequestGameLaunchAsync();
            }
            finally
            {
                _launchInProgress = false;

                if (!_closed &&
                    (started || _closeAfterLaunch))
                {
                    Close();
                }
            }
        }

        private void OnClosing(
            object? sender,
            WindowClosingEventArgs e)
        {
            if (!_launchInProgress)
            {
                return;
            }

            e.Cancel = true;

            _closeAfterLaunch = true;

            _viewModel.CancelOperation();
        }

        private void OnCancelClick(
            object? sender,
            RoutedEventArgs e)
        {
            _viewModel.CancelOperation();
        }

        private string GetInput(string name)
        {
            return this.FindControl<TextBox>(name)?.Text
                   ?? string.Empty;
        }

        private void SetInput(
            string name,
            string value)
        {
            TextBox? input =
                this.FindControl<TextBox>(name);

            if (input is not null)
            {
                input.Text = value;
            }
        }

        private void ClearInput(string name)
        {
            SetInput(
                name,
                string.Empty);
        }

        private void ClearPasswords()
        {
            ClearInput("LoginPasswordInput");
            ClearInput("RegisterPasswordInput");
            ClearInput("ConfirmPasswordInput");

            TextBox? passwordInput =
                this.FindControl<TextBox>(
                    "LoginPasswordInput");

            if (passwordInput is not null)
            {
                passwordInput.RevealPassword = false;
            }

            UpdatePasswordIcon(false);
        }
    }

    public sealed class LauncherContent
    {
        public List<LauncherNewsEntry> News { get; init; } = [];

        public LauncherSocialLinks Social { get; init; } = new();
    }

    public sealed class LauncherSocialLinks
    {
        public string? Discord { get; init; }

        public string? YouTube { get; init; }
    }

    public sealed class LauncherNewsEntry
    {
        public string TitleRu { get; init; } =
            string.Empty;

        public string TitleEn { get; init; } =
            string.Empty;

        public string DescriptionRu { get; init; } =
            string.Empty;

        public string DescriptionEn { get; init; } =
            string.Empty;

        public string Date { get; init; } =
            string.Empty;

        public string Image { get; init; } =
            string.Empty;
    }

    public sealed record LauncherNewsCard(
        string Title,
        string Description,
        string Date,
        Bitmap? Thumbnail);
}
