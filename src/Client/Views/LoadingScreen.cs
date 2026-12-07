using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using ZoneReborn.World.Assets;
using Client.Localization;

namespace Client.Views
{
    internal sealed class LoadingScreen :
        UserControl,
        IDisposable
    {
        private const int TotalSteps = 8;

        private readonly List<Bitmap> _bitmaps = new();

        private readonly TextBlock _stage = new()
        {
            Text = ClientText.Get("Initializing client...", "Инициализация клиента..."),
            FontSize = 18,
            Foreground = Brushes.White,
            TextWrapping = TextWrapping.Wrap
        };

        private readonly TextBlock _percentage = new()
        {
            Text = "0%",
            FontSize = 20,
            FontWeight = FontWeight.SemiBold,
            Foreground = new SolidColorBrush(
                Color.Parse("#D5CCA9"))
        };

        private readonly TextBlock _connection = new()
        {
            Text = ClientText.Get("Waiting for server connection", "Ожидание подключения к серверу"),
            FontSize = 14,
            Foreground = new SolidColorBrush(
                Color.Parse("#A6A69B"))
        };

        private readonly TextBlock _details = new()
        {
            FontSize = 14,
            Foreground = new SolidColorBrush(
                Color.Parse("#A6A69B")),
            TextWrapping = TextWrapping.Wrap
        };

        private readonly ProgressBar _progress = new()
        {
            Minimum = 0,
            Maximum = 100,
            Value = 0,
            Height = 9,
            IsIndeterminate = false,
            HorizontalAlignment =
                HorizontalAlignment.Stretch,

            Foreground = new SolidColorBrush(
                Color.Parse("#929D63")),

            Background = new SolidColorBrush(
                Color.Parse("#34372C"))
        };

        private readonly Button _closeButton = new()
        {
            Content = ClientText.Get("Close game", "Закрыть игру"),
            HorizontalAlignment =
                HorizontalAlignment.Center,
            MinWidth = 200,
            Height = 42,
            IsVisible = false
        };

        public event Action? CloseRequested;

        public LoadingScreen()
        {
            AssetPaths assets =
                AssetPaths.FromApplication();

            string resourceRoot = Path.Combine(
                assets.Root,
                "ui",
                "loading");

            string fallbackRoot = Path.Combine(
                assets.Root,
                "ui",
                "launcher");

            Grid root = new()
            {
                Background = new SolidColorBrush(
                    Color.Parse("#101210"))
            };

            Image background = new()
            {
                Source = ReadBitmap(
                    resourceRoot,
                    fallbackRoot,
                    "background.png"),

                Stretch = Stretch.UniformToFill,

                IsHitTestVisible = false
            };

            root.Children.Add(background);

            root.Children.Add(
                new Border
                {
                    Background = new LinearGradientBrush
                    {
                        StartPoint = new RelativePoint(
                            0,
                            0,
                            RelativeUnit.Relative),

                        EndPoint = new RelativePoint(
                            0,
                            1,
                            RelativeUnit.Relative),

                        GradientStops =
                        {
                            new GradientStop(
                                Color.Parse("#22000000"),
                                0),

                            new GradientStop(
                                Color.Parse("#33000000"),
                                0.55),

                            new GradientStop(
                                Color.Parse("#EE080A09"),
                                1)
                        }
                    },

                    IsHitTestVisible = false
                });

            Bitmap? logoBitmap = ReadBitmap(
                resourceRoot,
                fallbackRoot,
                "brand.png");

            Control logo = logoBitmap is not null
                ? new Image
                {
                    Source = logoBitmap,
                    Width = 260,
                    Height = 190,
                    Stretch = Stretch.Uniform
                }
                : new TextBlock
                {
                    Text = "ZONE REBORN",
                    FontSize = 36,
                    FontWeight = FontWeight.Bold,
                    Foreground = Brushes.White
                };

            logo.HorizontalAlignment =
                HorizontalAlignment.Center;

            logo.VerticalAlignment =
                VerticalAlignment.Top;

            logo.Margin = new Thickness(
                0,
                48,
                0,
                0);

            root.Children.Add(logo);

            Grid progressHeader = new()
            {
                ColumnDefinitions =
                    new ColumnDefinitions("*,Auto"),

                ColumnSpacing = 24
            };

            progressHeader.Children.Add(_stage);

            Grid.SetColumn(_percentage, 1);

            progressHeader.Children.Add(_percentage);

            Border separator = new()
            {
                Height = 1,
                Background = new SolidColorBrush(
                    Color.Parse("#44483A"))
            };

            StackPanel loadingPanel = new()
            {
                VerticalAlignment =
                    VerticalAlignment.Bottom,

                Margin = new Thickness(
                    48,
                    0,
                    48,
                    36),

                Spacing = 14,

                Children =
                {
                    new TextBlock
                    {
                        Text = ClientText.Get("LOADING GAME", "ЗАГРУЗКА ИГРЫ"),
                        FontSize = 23,
                        FontWeight = FontWeight.Bold,
                        Foreground = Brushes.White,
                        HorizontalAlignment =
                            HorizontalAlignment.Center
                    },

                    progressHeader,
                    _progress,
                    _connection,
                    separator,
                    _details,
                    _closeButton
                }
            };

            _closeButton.Click += (_, _) =>
                CloseRequested?.Invoke();

            root.Children.Add(loadingPanel);

            Content = root;
        }

        public void SetProgress(
            int completedSteps,
            string stage)
        {
            completedSteps = Math.Clamp(
                completedSteps,
                0,
                TotalSteps);

            int percentage = completedSteps * 100
                             / TotalSteps;

            _stage.Text = stage;

            _percentage.Text = $"{percentage}%";

            _progress.Value = percentage;
        }

        public void SetConnection(
            string message,
            bool connected)
        {
            _connection.Text = message;

            _connection.Foreground =
                new SolidColorBrush(
                    Color.Parse(
                        connected
                            ? "#A8BD70"
                            : "#A6A69B"));
        }

        public void ShowReady(string details)
        {
            SetProgress( TotalSteps, ClientText.Get("Loading complete", "Загрузка завершена"));

            _stage.Foreground =
                new SolidColorBrush(
                    Color.Parse("#A8BD70"));

            _details.Text = details;

            _closeButton.IsVisible = false;
        }

        public void ShowError(string message)
        {
            _stage.Text = ClientText.Get("Loading error", "Ошибка загрузки");

            _stage.Foreground = Brushes.IndianRed;

            _progress.Foreground =
                Brushes.IndianRed;

            _details.Text = message;

            _closeButton.IsVisible = true;
        }

        private Bitmap? ReadBitmap(
            string resourceRoot,
            string fallbackRoot,
            string fileName)
        {
            string[] paths =
            [
                Path.Combine(
                    resourceRoot,
                    fileName),

                Path.Combine(
                    fallbackRoot,
                    fileName)
            ];

            foreach (string path in paths)
            {
                if (!File.Exists(path))
                {
                    continue;
                }

                try
                {
                    Bitmap bitmap = new(path);

                    _bitmaps.Add(bitmap);

                    return bitmap;
                }
                catch
                {
                    continue;
                }
            }

            return null;
        }

        public void Dispose()
        {
            Content = null;

            foreach (Bitmap bitmap in _bitmaps)
            {
                bitmap.Dispose();
            }

            _bitmaps.Clear();
        }
    }
}
