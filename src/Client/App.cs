using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Client.Launch;
using Client.Views;
using Client.Localization;

namespace Client
{
    public sealed class App : Application
    {
        internal static LaunchReceiver? Launch { get; set; }

        internal static string? StartupError { get; set; }

        public override void Initialize()
        {
            RequestedThemeVariant = ThemeVariant.Dark;

            Styles.Add(new FluentTheme());
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is
                IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.MainWindow = CreateMainWindow();
            }

            base.OnFrameworkInitializationCompleted();
        }

        private static Window CreateMainWindow()
        {
            if (!string.IsNullOrWhiteSpace(StartupError))
            {
                return CreateErrorWindow(StartupError);
            }

            if (Launch is not null)
            {
                return new AuthenticatedGameHost(Launch);
            }

            return new GameHost();
        }

        private static Window CreateErrorWindow(string message)
        {
            Window window = new()
            {
                Title = ClientText.Get("Startup error", "Ошибка запуска"),
                Width = 480,
                Height = 220,
                CanResize = false,
                WindowStartupLocation =
                    WindowStartupLocation.CenterScreen
            };

            Button close = new()
            {
                Content = ClientText.Get("Close", "Закрыть"),
                HorizontalAlignment =
                    HorizontalAlignment.Center
            };

            close.Click += (_, _) => window.Close();

            window.Content = new StackPanel
            {
                Margin = new Thickness(30),
                Spacing = 24,
                VerticalAlignment =
                    VerticalAlignment.Center,

                Children =
                {
                    new TextBlock
                    {
                        Text = message,
                        FontSize = 18,
                        Foreground = Brushes.IndianRed,
                        TextWrapping = TextWrapping.Wrap,
                        TextAlignment = TextAlignment.Center
                    },

                    close
                }
            };

            return window;
        }
    }
}
