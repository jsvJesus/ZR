using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Runtime.Viewport;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Levels.Models;

namespace Editor.Play
{
    internal sealed class LocalPlayWindow : Window
    {
        private readonly DxViewportHost _viewport;
        private readonly Border _loadingPanel;
        private readonly TextBlock _loadingText;

        private readonly CancellationTokenSource _lifetime = new();

        private bool _initialized;
        private bool _closing;
        private bool _starting;

        public string? FailureMessage { get; private set; }

        public LocalPlayWindow(
            LoadedLevel level,
            AssetPaths assets,
            CameraPose camera)
        {
            Title = $"Local Play — {level.Manifest.Name}";

            Width = 1280;
            Height = 720;

            MinWidth = 640;
            MinHeight = 480;

            CanResize = true;

            WindowStartupLocation =
                WindowStartupLocation.CenterScreen;

            Background = new SolidColorBrush(
                Color.Parse("#101318"));

            _viewport = new DxViewportHost
            {
                ManagePlayWindow = true,
                ShowGrid = false,
                HorizontalAlignment =
                    HorizontalAlignment.Stretch,
                VerticalAlignment =
                    VerticalAlignment.Stretch,
                OutfitStore =
                    new Characters.CharacterOutfitStore()
            };

            _loadingText = new TextBlock
            {
                Text = "Loading game world...",
                FontSize = 18,
                Foreground = Brushes.White,
                HorizontalAlignment =
                    HorizontalAlignment.Center,
                VerticalAlignment =
                    VerticalAlignment.Center
            };

            _loadingPanel = new Border
            {
                Background = new SolidColorBrush(
                    Color.Parse("#101318")),
                Child = _loadingText
            };

            var root = new Grid();

            root.Children.Add(_viewport);
            root.Children.Add(_loadingPanel);

            Content = root;

            _viewport.RendererError += OnRendererError;
            _viewport.PlayStateChanged += OnPlayStateChanged;

            Opened += async (_, _) =>
            {
                if (_initialized)
                    return;

                _initialized = true;

                await InitializeSessionAsync(
                    level,
                    assets,
                    camera);
            };

            Closing += (_, _) =>
            {
                _closing = true;

                _lifetime.Cancel();

                _viewport.StopPlay();
            };

            Closed += (_, _) =>
            {
                _viewport.RendererError -= OnRendererError;
                _viewport.PlayStateChanged -= OnPlayStateChanged;

                if (!_starting)
                {
                    _lifetime.Dispose();
                }
            };
        }

        private async Task InitializeSessionAsync(
            LoadedLevel level,
            AssetPaths assets,
            CameraPose camera)
        {
            _starting = true;

            CancellationToken token = _lifetime.Token;

            try
            {
                await WaitForRendererAsync(token);

                token.ThrowIfCancellationRequested();

                _loadingText.Text = "Loading character...";

                _viewport.SetLevel(level, assets);

                _viewport.SetEnvironment(
                    EnvironmentSettings.Load(
                        level.Directory,
                        assets));

                _viewport.SetCamera(camera);

                await _viewport.StartLocalPlayAsync();

                token.ThrowIfCancellationRequested();

                if (!_viewport.IsPlaying)
                {
                    throw new InvalidOperationException(
                        "Local Play failed to start.");
                }

                _loadingPanel.IsVisible = false;

                Activate();
            }
            catch (OperationCanceledException)
                when (token.IsCancellationRequested)
            {
            }
            catch (Exception exception)
            {
                FailureMessage = exception.Message;

                if (!_closing)
                {
                    Close();
                }
            }
            finally
            {
                _starting = false;

                if (_closing)
                {
                    _lifetime.Dispose();
                }
            }
        }

        private async Task WaitForRendererAsync(
            CancellationToken token)
        {
            for (int attempt = 0; attempt < 200; attempt++)
            {
                token.ThrowIfCancellationRequested();

                if (_viewport.IsRendererReady)
                    return;

                await Task.Delay(50, token);
            }

            throw new TimeoutException(
                "DirectX viewport initialization timed out.");
        }

        private void OnPlayStateChanged()
        {
            if (_closing || _starting)
                return;

            if (!_viewport.IsPlaying &&
                !_viewport.IsStarting)
            {
                Dispatcher.UIThread.Post(() =>
                {
                    if (!_closing)
                    {
                        Close();
                    }
                });
            }
        }

        private void OnRendererError(string message)
        {
            FailureMessage = message;

            Dispatcher.UIThread.Post(() =>
            {
                if (!_closing)
                {
                    Close();
                }
            });
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.Handled)
                return;

            if (e.Key == Key.Escape &&
                _viewport.IsStarting)
            {
                e.Handled = true;
                Close();
            }
        }
    }
}
