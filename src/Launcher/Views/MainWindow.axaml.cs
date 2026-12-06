using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Launcher.ViewModels;
using ZoneReborn.Bootstrap;

namespace Launcher.Views
{
    public sealed partial class MainWindow : Window
    {
        private readonly MainWindowViewModel _viewModel;

        private readonly DispatcherTimer _sessionTimer;

        private Bitmap? _background;

        public MainWindow()
        {
            AvaloniaXamlLoader.Load(this);

            _viewModel = new MainWindowViewModel();

            DataContext = _viewModel;

            _sessionTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };

            _sessionTimer.Tick += OnSessionTimerTick;

            Opened += OnOpened;
            Closed += OnClosed;

            LoadBackground();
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
        }

        private void OnClosed(
            object? sender,
            EventArgs e)
        {
            _sessionTimer.Stop();

            _sessionTimer.Tick -= OnSessionTimerTick;

            ClearPasswords();

            _viewModel.Dispose();

            Image? background =
                this.FindControl<Image>("NewsBackground");

            if (background is not null)
            {
                background.Source = null;
            }

            _background?.Dispose();
            _background = null;
        }

        private void LoadBackground()
        {
            string path = Path.Combine(
                ApplicationLayout.Root,
                "packs",
                "ui",
                "launcher",
                "background.png");

            if (!File.Exists(path))
            {
                return;
            }

            Image? background =
                this.FindControl<Image>("NewsBackground");

            if (background is null)
            {
                return;
            }

            try
            {
                _background = new Bitmap(path);

                background.Source = _background;
            }
            catch (Exception)
            {
                _background?.Dispose();
                _background = null;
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

            string login = GetInput(
                "RegisterLoginInput");

            string email = GetInput(
                "RegisterEmailInput");

            string password = GetInput(
                "RegisterPasswordInput");

            string confirmation = GetInput(
                "ConfirmPasswordInput");

            ClearPasswords();

            await _viewModel.RegisterAsync(
                login,
                email,
                password,
                confirmation);

            if (_viewModel.IsLogin)
            {
                SetInput(
                    "LoginInput",
                    login.Trim());

                ClearInput("RegisterLoginInput");
                ClearInput("RegisterEmailInput");

                this.FindControl<TextBox>(
                    "LoginPasswordInput")?.Focus();
            }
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
        }

        private void OnPlayClick(
            object? sender,
            RoutedEventArgs e)
        {
            _viewModel.RequestGameLaunch();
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
        }
    }
}
