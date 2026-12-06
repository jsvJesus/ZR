using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Launcher.ViewModels;

namespace Launcher.Views
{
    public sealed partial class MainWindow : Window
    {
        private readonly MainWindowViewModel _viewModel;

        private readonly DispatcherTimer _sessionTimer;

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
        }

        private void OnSessionTimerTick(
            object? sender,
            EventArgs e)
        {
            _viewModel.CheckSessionExpiration();
        }

        private void OnNavigateClick(
            object? sender,
            RoutedEventArgs e)
        {
            if (sender is not Button { Tag: string page })
            {
                return;
            }

            ClearPasswords();

            _viewModel.Navigate(page);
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

            string login =
                GetInput("RegisterLoginInput");

            string email =
                GetInput("RegisterEmailInput");

            string password =
                GetInput("RegisterPasswordInput");

            string confirmation =
                GetInput("ConfirmPasswordInput");

            ClearPasswords();

            await _viewModel.RegisterAsync(
                login,
                email,
                password,
                confirmation);
        }

        private async void OnRefreshStatusClick(
            object? sender,
            RoutedEventArgs e)
        {
            await _viewModel.RefreshStatusAsync();
        }

        private async void OnRefreshAccountClick(
            object? sender,
            RoutedEventArgs e)
        {
            await _viewModel.RefreshAccountAsync();
        }

        private async void OnLogoutClick(
            object? sender,
            RoutedEventArgs e)
        {
            ClearPasswords();

            await _viewModel.LogoutAsync();
        }

        private async void OnSaveSettingsClick(
            object? sender,
            RoutedEventArgs e)
        {
            await _viewModel.SaveSettingsAsync();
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

        private void ClearInput(string name)
        {
            TextBox? input = this.FindControl<TextBox>(name);

            if (input is not null)
            {
                input.Text = string.Empty;
            }
        }

        private void ClearPasswords()
        {
            ClearInput("LoginPasswordInput");

            ClearInput("RegisterPasswordInput");

            ClearInput("ConfirmPasswordInput");
        }
    }
}
