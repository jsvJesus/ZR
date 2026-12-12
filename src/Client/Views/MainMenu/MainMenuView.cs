using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Client.Loading;
using Client.Localization;
using Network.Client;
using Network.Messages;
using Runtime.UI.MainMenu;

namespace Client.Views.MainMenu
{
    internal sealed partial class MainMenuView :
        UserControl,
        IDisposable
    {
        private const int MaxRenderWidth = 2560;
        private const int MaxRenderHeight = 1440;

        private readonly MainMenuBrowser _browser;

        private readonly MainMenuSceneRenderer _sceneRenderer;

        private WriteableBitmap _bitmap;

        private WriteableBitmap _sceneBitmap;

        private readonly Image _image;

        private readonly Image _sceneImage;

        private readonly TextBlock _status;

        private readonly Stopwatch _startup =
            Stopwatch.StartNew();

        private readonly DispatcherTimer _timer = new()
        {
            Interval = TimeSpan.FromMilliseconds(33)
        };

        private MainMenuState _state;

        private bool _pressed;
        private bool _hasFrame;
        private bool _hasSceneFrame;
        private bool _startupFailed;
        private bool _disposed;

        private int _mouseX;
        private int _mouseY;

        private int _renderWidth = MainMenuBrowser.Width;
        private int _renderHeight = MainMenuBrowser.Height;

        public event Action? ExitRequested;

        public MainMenuView(MenuResources resources)
        {
            _resources = resources;
            Focusable = true;

            Background = Brushes.Black;

            _state = new MainMenuState(
                ClientText.Language,
                false,
                0,
                resources.Items.Count,
                resources.Equipment.Items.Count,
                resources.Skins.Skins.Count,
                null,
                CreationCatalog: _creationCatalog,
                FaceCatalog: CharacterFaceCatalog.Build());

            _bitmap = new WriteableBitmap(
                new PixelSize(
                    MainMenuBrowser.Width,
                    MainMenuBrowser.Height),
                new Vector(96, 96),
                PixelFormat.Bgra8888,
                AlphaFormat.Premul);

            _image = new Image
            {
                Source = _bitmap,
                Stretch = Stretch.Fill,

                HorizontalAlignment =
                    HorizontalAlignment.Stretch,

                VerticalAlignment =
                    VerticalAlignment.Stretch
            };

            _sceneBitmap = new WriteableBitmap(
                new PixelSize(MainMenuBrowser.Width, MainMenuBrowser.Height),
                new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);

            _sceneImage = new Image
            {
                Source = _sceneBitmap,
                Stretch = Stretch.Fill,
                IsHitTestVisible = false,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch
            };

            _status = new TextBlock
            {
                Text = ClientText.Get(
                    "Initializing main menu...",
                    "Инициализация главного меню..."),

                FontSize = 20,

                Foreground = Brushes.White,

                HorizontalAlignment =
                    HorizontalAlignment.Center,

                VerticalAlignment =
                    VerticalAlignment.Center,

                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                IsHitTestVisible = false
            };

            Grid root = new()
            {
                Background = Brushes.Black
            };

            root.Children.Add(_sceneImage);
            root.Children.Add(_image);
            root.Children.Add(_status);

            Content = root;

            try
            {
                _sceneRenderer = new MainMenuSceneRenderer(
                    resources.Assets, resources.MainMenuScene, character: null);

                _browser = new MainMenuBrowser(
                    resources.Assets);
            }
            catch
            {
                _sceneRenderer?.Dispose();
                _sceneImage.Source = null;
                _sceneBitmap.Dispose();
                _image.Source = null;
                _bitmap.Dispose();

                throw;
            }

            _image.PointerMoved += OnPointerMoved;
            _image.PointerPressed += OnPointerPressed;
            _image.PointerReleased += OnPointerReleased;
            _image.PointerExited += OnPointerExited;
            _image.PointerWheelChanged += OnPointerWheel;
            _image.PointerCaptureLost += OnPointerCaptureLost;

            KeyDown += OnKeyDown;
            KeyUp += OnKeyUp;
            TextInput += OnTextInput;

            AttachedToVisualTree += (_, _) =>
            {
                Dispatcher.UIThread.Post(() =>
                {
                    if (!_disposed)
                    {
                        Focus();
                    }
                });
            };

            _timer.Tick += OnFrame;
            _timer.Start();
        }

        private void UpdateRenderSize()
        {
            double dpi = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1.0;

            if (!double.IsFinite(dpi) || dpi <= 0.0)
            {
                dpi = 1.0;
            }

            double width = Bounds.Width * dpi;
            double height = Bounds.Height * dpi;

            if (!double.IsFinite(width) ||
                !double.IsFinite(height) ||
                width < 1.0 ||
                height < 1.0)
            {
                return;
            }

            double scale = Math.Min(
                1.0,
                Math.Min(
                    MaxRenderWidth / width,
                    MaxRenderHeight / height));

            int renderWidth = Math.Clamp(
                (int)Math.Round(width * scale),
                1,
                MaxRenderWidth);

            int renderHeight = Math.Clamp(
                (int)Math.Round(height * scale),
                1,
                MaxRenderHeight);

            if (_renderWidth == renderWidth &&
                _renderHeight == renderHeight)
            {
                return;
            }

            ReleaseMouse();

            _renderWidth = renderWidth;
            _renderHeight = renderHeight;

            _hasFrame = false;
            _hasSceneFrame = false;

            _startup.Restart();

            _browser.Resize(
                _renderWidth,
                _renderHeight);
        }

        internal void UpdateConnection(
            ClientConnection connection)
        {
            if (_disposed || _state.Error is not null)
            {
                return;
            }

            _state = _state with
            {
                Connected = connection.IsConnected,

                Ping = connection.Ping,

                OnlinePlayers = connection.IsConnected
                    ? connection.ConnectedSessions
                    : null,

                AccountAccess = connection.IsConnected
                    ? connection.AccountAccess
                    : null
            };

            SynchronizeChat(connection);
            SynchronizeCharacter(connection);
        }

        internal void ShowConnectionLost(string message)
        {
            if (_disposed)
            {
                return;
            }

            _connection = null;
            _knownCharacter = null;
            ClearChatState();

            CancelAppearanceBuild();

            _appearanceKey = null;

            _sceneRenderer.SetCharacter(null);

            _state = _state with
            {
                Connected = false,
                Ping = 0,
                OnlinePlayers = null,

                Player = null,
                AppearanceProfile = null,
                AccountAccess = null,

                CharacterLoaded = false,
                CharacterPending = false,
                CharacterError = null,

                CharacterRevision =
                _state.CharacterRevision + 1,

                PreviewBusy = false,
                PreviewError = null,
                PreviewKey = null,

                Error = message
            };
        }

        private void OnFrame(object? sender, EventArgs e)
        {
            if (_disposed)
            {
                return;
            }

            if (TopLevel.GetTopLevel(this) is Window
                {
                    WindowState: WindowState.Minimized
                })
            {
                return;
            }

            if (Bounds.Width < 1.0 ||
                Bounds.Height < 1.0)
            {
                return;
            }

            try
            {
                UpdateRenderSize();

                ProcessCharacterCommands();

                SynchronizeChat(_connection);
                ProcessChatCommands();

                UpdateSceneVisibility();

                _browser.Publish(_state);

                MainMenuFrame? frame = _browser.TakeFrame();

                if (frame is not null &&
                    frame.Width == _renderWidth &&
                    frame.Height == _renderHeight)
                {
                    // A show command can arrive between the first visibility check
                    // and the browser paint. Restore the scene before that UI frame.
                    if (_browser.SceneVisible && !_sceneImage.IsVisible)
                    {
                        UpdateSceneVisibility();
                    }
                    UploadFrame(frame);

                    _hasFrame = true;
                }

                if (_hasFrame &&
                    (!_browser.SceneVisible || _hasSceneFrame) &&
                    _browser.IsReady)
                {
                    _status.IsVisible = false;
                    _startupFailed = false;
                }
                else if (_startup.Elapsed.TotalSeconds >= 15)
                {
                    ShowStartupError();
                }

                if (_browser.TakeExitRequest())
                {
                    ExitRequested?.Invoke();
                }
            }
            catch (Exception exception)
            {
                Trace.TraceError(
                    $"Main menu rendering failed: {exception}");

                ShowStartupError();

                _timer.Stop();
            }
        }

        private void UploadFrame(MainMenuFrame source)
        {
            int stride = source.Width * 4;

            if (source.Pixels.Length !=
                stride * source.Height)
            {
                return;
            }

            if (_bitmap.PixelSize.Width != source.Width ||
                _bitmap.PixelSize.Height != source.Height)
            {
                WriteableBitmap previous = _bitmap;

                _bitmap = new WriteableBitmap(
                    new PixelSize(
                        source.Width,
                        source.Height),
                    new Vector(96, 96),
                    PixelFormat.Bgra8888,
                    AlphaFormat.Premul);

                _image.Source = _bitmap;

                previous.Dispose();
            }

            using (ILockedFramebuffer frame = _bitmap.Lock())
            {
                for (int y = 0; y < source.Height; y++)
                {
                    Marshal.Copy(
                        source.Pixels,
                        y * stride,
                        IntPtr.Add(
                            frame.Address,
                            y * frame.RowBytes),
                        stride);
                }
            }

            _image.InvalidateVisual();
        }

        private void RenderSceneFrame()
        {
            if (_sceneBitmap.PixelSize.Width != _renderWidth || _sceneBitmap.PixelSize.Height != _renderHeight)
            {
                WriteableBitmap previous = _sceneBitmap;
                _sceneBitmap = new WriteableBitmap(
                    new PixelSize(_renderWidth, _renderHeight),
                    new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
                _sceneImage.Source = _sceneBitmap;
                previous.Dispose();
            }
            using (ILockedFramebuffer frame = _sceneBitmap.Lock())
            {
                _sceneRenderer.Render(_renderWidth, _renderHeight, frame.Address, frame.RowBytes);
            }
            _sceneImage.InvalidateVisual();
            _hasSceneFrame = true;
        }

        private void UpdateSceneVisibility()
        {
            if (!_browser.SceneVisible)
            {
                _sceneImage.IsVisible = false;

                return;
            }

            _sceneRenderer.SetFaceFocus(
                _browser.FaceFocus);

            RenderSceneFrame();

            _sceneImage.IsVisible = true;
        }

        private void ShowStartupError()
        {
            _startupFailed = true;

            _status.IsVisible = true;

            _status.Foreground = Brushes.IndianRed;

            _status.Text = ClientText.Get(
                "Main menu failed to initialize.\nPress Esc to exit.",
                "Не удалось инициализировать главное меню.\nНажмите Esc для выхода.");
        }

        private void UpdatePointer(PointerEventArgs e)
        {
            Point position = e.GetPosition(_image);

            double width = Math.Max(
                1.0,
                _image.Bounds.Width);

            double height = Math.Max(
                1.0,
                _image.Bounds.Height);

            _mouseX = (int)Math.Floor(
                position.X / width * _renderWidth);

            _mouseY = (int)Math.Floor(
                position.Y / height * _renderHeight);
        }

        private void OnPointerMoved(
            object? sender,
            PointerEventArgs e)
        {
            if (_disposed || !_hasFrame)
            {
                return;
            }

            UpdatePointer(e);

            _browser.MouseMove(
                _mouseX,
                _mouseY,
                _pressed);
        }

        private void OnPointerPressed(
            object? sender,
            PointerPressedEventArgs e)
        {
            if (_disposed || !_hasFrame)
            {
                return;
            }

            if (!e.GetCurrentPoint(_image)
                    .Properties.IsLeftButtonPressed)
            {
                return;
            }

            Focus();

            UpdatePointer(e);

            _pressed = true;

            e.Pointer.Capture(_image);

            _browser.MouseClick(
                _mouseX,
                _mouseY,
                released: false);

            e.Handled = true;
        }

        private void OnPointerReleased(
            object? sender,
            PointerReleasedEventArgs e)
        {
            if (_pressed)
            {
                UpdatePointer(e);

                ReleaseMouse();

                e.Handled = true;
            }

            if (e.Pointer.Captured == _image)
            {
                e.Pointer.Capture(null);
            }
        }

        private void OnPointerCaptureLost(
            object? sender,
            PointerCaptureLostEventArgs e)
        {
            ReleaseMouse();
        }

        private void ReleaseMouse()
        {
            if (!_pressed)
            {
                return;
            }

            _pressed = false;

            _browser.MouseClick(
                _mouseX,
                _mouseY,
                released: true);
        }

        private void OnPointerExited(
            object? sender,
            PointerEventArgs e)
        {
            UpdatePointer(e);

            _browser.MouseMove(
                _mouseX,
                _mouseY,
                _pressed,
                leave: true);
        }

        private void OnPointerWheel(
            object? sender,
            PointerWheelEventArgs e)
        {
            if (_disposed || !_hasFrame)
            {
                return;
            }

            UpdatePointer(e);

            _browser.MouseWheel(
                _mouseX,
                _mouseY,
                (int)(e.Delta.Y * 120));

            e.Handled = true;
        }

        private void OnKeyDown(
            object? sender,
            KeyEventArgs e)
        {
            if (e.Key != Key.Escape)
            {
                SendKeyboardEvent(e, released: false);
                return;
            }

            if (_startupFailed)
            {
                ExitRequested?.Invoke();
            }
            else
            {
                _browser.Back();
            }

            e.Handled = true;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            _timer.Stop();
            _timer.Tick -= OnFrame;

            _image.PointerMoved -= OnPointerMoved;
            _image.PointerPressed -= OnPointerPressed;
            _image.PointerReleased -= OnPointerReleased;
            _image.PointerExited -= OnPointerExited;
            _image.PointerWheelChanged -= OnPointerWheel;
            _image.PointerCaptureLost -= OnPointerCaptureLost;

            KeyDown -= OnKeyDown;
            KeyUp -= OnKeyUp;
            TextInput -= OnTextInput;
            CancelAppearanceBuild();

            _image.Source = null;
            _sceneImage.Source = null;
            Content = null;

            _browser.Dispose();
            ClearChatState();
            _sceneRenderer.Dispose();
            _bitmap.Dispose();
            _sceneBitmap.Dispose();

            ExitRequested = null;
        }
    }
}
