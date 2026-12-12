using System.Runtime.InteropServices;
using System.Text.Json;
using CefSharp;
using CefSharp.OffScreen;
using Network.Messages;
using ZoneReborn.World.Assets;

namespace Runtime.UI.MainMenu
{
    public sealed record MainMenuState(
        string Language,
        bool Connected,
        int Ping,
        int ItemCount,
        int EquipmentCount,
        int SkinCount,
        string? Error,
        int? OnlinePlayers = null,
        MainMenuPlayer? Player = null,
        bool CharacterLoaded = false,
        bool CharacterPending = false,
        string? CharacterError = null,
        bool PreviewBusy = false,
        string? PreviewError = null,
        string? PreviewKey = null,
        long CharacterRevision = 0,
        object? CreationCatalog = null,
        AccountAccess? AccountAccess = null,
        IReadOnlyList<MainMenuChatMessage>? ChatMessages = null,
        long ChatRevision = 0,
        long ChatSendRevision = 0,
        string? ChatError = null,
        bool ChatAvailable = false,
        object? FaceCatalog = null,
        CharacterProfile? AppearanceProfile = null);

    public sealed record MainMenuChatMessage(string Author, string Text);

    // Player progression is optional until an authoritative profile is received.
    public sealed record MainMenuPlayer(
        string? Name = null,
        int? Level = null,
        long? Experience = null,
        long? ExperienceRequired = null,
        long? Silver = null,
        long? Gold = null,
        long? Scrap = null,
        string? ClanName = null,
        MainMenuFaction? Faction = null,
        MainMenuBattlePass? BattlePass = null,
        MainMenuTasks? Tasks = null);

    public sealed record MainMenuFaction(
        string? Name = null,
        string? Rank = null,
        int? Stage = null,
        long? Prestige = null,
        long? PrestigeRequired = null);

    public sealed record MainMenuBattlePass(
        int? Level = null,
        long? Experience = null,
        long? ExperienceRequired = null);

    public sealed record MainMenuTasks(
        string? CurrentTask = null,
        int? DailyCompleted = null,
        int? WeeklyCompleted = null,
        int? FactionCompleted = null);

    public sealed record MainMenuFrame(
        int Width,
        int Height,
        byte[] Pixels);

    public sealed class MainMenuBrowser : IDisposable
    {
        public const int Width = 1600;
        public const int Height = 900;

        public const int MaxWidth = 3840;
        public const int MaxHeight = 2160;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private readonly ChromiumWebBrowser _browser;

        private MainMenuFrame? _pendingFrame;

        private MainMenuState? _publishedState;

        private int _pageVersion;
        private int _publishedVersion = -1;
        private int _exitRequested;
        private int _ready;
        private int _disposed;

        private CharacterCreateRequest? _previewRequest;
        private CharacterCreateRequest? _createRequest;
        private int _clearPreview;
        private int _refreshCharacter;
        private string? _chatRequest;
        private int _sceneVisible = 1;

        public bool IsReady => Volatile.Read(ref _ready) == 1;
        public bool FaceFocus => Volatile.Read(ref _faceFocus) == 1;
        public bool SceneVisible => Volatile.Read(ref _sceneVisible) == 1;

        public MainMenuBrowser(AssetPaths assets)
        {
            string path = Path.Combine(
                assets.Root,
                "ui",
                "mainmenu",
                "index.html");

            if (!File.Exists(path))
            {
                throw new FileNotFoundException(
                    "Main menu HTML was not found.",
                    path);
            }

            string address = new Uri(
                Path.GetFullPath(path)).AbsoluteUri;

            _browser = new ChromiumWebBrowser(
                address,
                automaticallyCreateBrowser: false);

            try
            {
                _browser.Size = new System.Drawing.Size(
                    Width,
                    Height);

                _browser.DeviceScaleFactor = 1f;

                _browser.Paint += OnPaint;
                _browser.FrameLoadEnd += OnFrameLoadEnd;
                _browser.JavascriptMessageReceived += OnJavascriptMessage;

                _browser.CreateBrowser(
                    browserSettings: new BrowserSettings
                    {
                        BackgroundColor = 0x00000000,
                        WindowlessFrameRate = 30
                    });
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        private bool CanExecute =>
            Volatile.Read(ref _disposed) == 0 &&
            _browser.IsBrowserInitialized &&
            _browser.CanExecuteJavascriptInMainFrame;

        private void OnFrameLoadEnd(
            object? sender,
            FrameLoadEndEventArgs e)
        {
            if (e.Frame.IsMain)
            {
                Interlocked.Exchange(ref _faceFocus, 0);
                Interlocked.Exchange(ref _appearanceUpdateRequest, null);
                Interlocked.Exchange(ref _chatRequest, null);
                Interlocked.Exchange(ref _sceneVisible, 1);
                Interlocked.Exchange(ref _ready, 0);
                Interlocked.Increment(ref _pageVersion);
            }
        }

        private void OnJavascriptMessage(
            object? sender,
            JavascriptMessageReceivedEventArgs e)
        {
            if (Volatile.Read(ref _disposed) != 0 ||
                e.Message is not string message)
            {
                return;
            }

            if (message.StartsWith("menu:chat:", StringComparison.Ordinal))
            {
                // An empty request acknowledges invalid input on the UI thread too.
                // Bound both the JSON payload and the single pending-message mailbox.
                string text = string.Empty;
                if (message.Length <= 1024)
                {
                    try
                    {
                        using JsonDocument json = JsonDocument.Parse(message["menu:chat:".Length..]);
                        if (json.RootElement.ValueKind == JsonValueKind.Object &&
                            json.RootElement.TryGetProperty("text", out JsonElement value) &&
                            value.ValueKind == JsonValueKind.String)
                        {
                            text = value.GetString() ?? string.Empty;
                        }
                    }
                    catch (JsonException) { }
                }
                Interlocked.CompareExchange(ref _chatRequest, text, null);
                return;
            }

            if (message == "menu:clearPreview")
            {
                Interlocked.Exchange(ref _clearPreview, 1);
                Interlocked.Exchange(ref _previewRequest, null);
                return;
            }
            if (message == "menu:refreshCharacter")
            {
                Interlocked.Exchange(ref _refreshCharacter, 1);
                return;
            }
            if (message.StartsWith(
                    "menu:saveAppearance:",
                    StringComparison.Ordinal))
            {
                if (message.Length > 1024)
                {
                    return;
                }

                try
                {
                    CharacterCreateRequest? request =
                        JsonSerializer.Deserialize<CharacterCreateRequest>(
                            message["menu:saveAppearance:".Length..],
                            JsonOptions);

                    if (request is not null)
                    {
                        Interlocked.CompareExchange(
                            ref _appearanceUpdateRequest,
                            request,
                            null);
                    }
                }
                catch (JsonException)
                {
                }

                return;
            }
            bool preview = message.StartsWith("menu:preview:", StringComparison.Ordinal);
            if (preview || message.StartsWith("menu:create:", StringComparison.Ordinal))
            {
                if (message.Length > 1024) return;
                try
                {
                    var request = JsonSerializer.Deserialize<CharacterCreateRequest>(
                        message[(preview ? "menu:preview:".Length : "menu:create:".Length)..], JsonOptions);
                    if (request != null)
                    {
                        if (preview) Interlocked.Exchange(ref _previewRequest, request);
                        else Interlocked.CompareExchange(ref _createRequest, request, null);
                    }
                }
                catch (JsonException) { }
                return;
            }

            switch (message)
            {
                case "menu:scene:show":
                {
                    Interlocked.Exchange(ref _sceneVisible, 1);
                    break;
                }

                case "menu:scene:hide":
                {
                    Interlocked.Exchange(ref _sceneVisible, 0);
                    break;
                }

                case "menu:ready":
                {
                    Interlocked.Exchange(ref _ready, 1);
                    break;
                }

                case "menu:camera:face":
                {
                    Interlocked.Exchange(
                        ref _faceFocus,
                        1);

                    break;
                }

                case "menu:camera:body":
                {
                    Interlocked.Exchange(
                        ref _faceFocus,
                        0);

                    break;
                }

                case "menu:exit":
                {
                    Interlocked.Exchange(ref _exitRequested, 1);
                    break;
                }
            }
        }

        public void Publish(MainMenuState state)
        {
            int version = Volatile.Read(ref _pageVersion);

            if (version == 0 || !CanExecute)
            {
                return;
            }

            if (_publishedVersion == version &&
                _publishedState == state)
            {
                return;
            }

            string json = JsonSerializer.Serialize(
                state,
                JsonOptions);

            _browser.ExecuteScriptAsync(
                $"window.updateMainMenu?.({json});");

            _publishedState = state;
            _publishedVersion = version;
        }

        public void Back()
        {
            if (CanExecute)
            {
                _browser.ExecuteScriptAsync(
                    "window.menuBack?.();");
            }
        }

        public bool TakeExitRequest()
        {
            return Interlocked.Exchange(
                ref _exitRequested,
                0) == 1;
        }

        public void Resize(int width, int height)
        {
            if (Volatile.Read(ref _disposed) != 0)
            {
                return;
            }

            if (width is < 1 or > MaxWidth ||
                height is < 1 or > MaxHeight)
            {
                return;
            }

            var size = new System.Drawing.Size(
                width,
                height);

            if (_browser.Size == size)
            {
                return;
            }

            Interlocked.Exchange(
                ref _pendingFrame,
                null);

            _browser.Size = size;
        }

        public void MouseMove(
            int x,
            int y,
            bool pressed,
            bool leave = false)
        {
            if (Volatile.Read(ref _disposed) != 0 ||
                !_browser.IsBrowserInitialized)
            {
                return;
            }

            CefEventFlags modifiers = pressed
                ? CefEventFlags.LeftMouseButton
                : CefEventFlags.None;

            _browser.GetBrowserHost().SendMouseMoveEvent(
                new MouseEvent(x, y, modifiers),
                leave);
        }

        public void MouseClick(
            int x,
            int y,
            bool released)
        {
            if (Volatile.Read(ref _disposed) != 0 ||
                !_browser.IsBrowserInitialized)
            {
                return;
            }

            CefEventFlags modifiers = released
                ? CefEventFlags.None
                : CefEventFlags.LeftMouseButton;

            var host = _browser.GetBrowserHost();

            host.SetFocus(true);

            host.SendMouseClickEvent(
                new MouseEvent(x, y, modifiers),
                MouseButtonType.Left,
                released,
                1);
        }

        public void MouseWheel(
            int x,
            int y,
            int delta)
        {
            if (Volatile.Read(ref _disposed) != 0 ||
                !_browser.IsBrowserInitialized)
            {
                return;
            }

            _browser.GetBrowserHost().SendMouseWheelEvent(
                new MouseEvent(x, y, CefEventFlags.None),
                0,
                delta);
        }

        private void OnPaint(
            object? sender,
            OnPaintEventArgs e)
        {
            if (Volatile.Read(ref _disposed) != 0 ||
                e.IsPopup)
            {
                return;
            }

            e.Handled = true;

            if (e.Width is < 1 or > MaxWidth ||
                e.Height is < 1 or > MaxHeight)
            {
                return;
            }

            byte[] pixels = new byte[
                e.Width * e.Height * 4];

            Marshal.Copy(
                e.BufferHandle,
                pixels,
                0,
                pixels.Length);

            MainMenuFrame frame = new(
                e.Width,
                e.Height,
                pixels);

            Interlocked.Exchange(
                ref _pendingFrame,
                frame);
        }

        public MainMenuFrame? TakeFrame()
        {
            return Interlocked.Exchange(
                ref _pendingFrame,
                null);
        }

        public CharacterCreateRequest? TakeCharacterPreview() => Interlocked.Exchange(ref _previewRequest, null);
        public CharacterCreateRequest? TakeCharacterCreate() => Interlocked.Exchange(ref _createRequest, null);
        public CharacterCreateRequest? TakeAppearanceUpdate()
        {
            return Interlocked.Exchange(
                ref _appearanceUpdateRequest,
                null);
        }
        private CharacterCreateRequest? _appearanceUpdateRequest;
        private int _faceFocus;
        public bool TakePreviewClearRequest() => Interlocked.Exchange(ref _clearPreview, 0) != 0;
        public bool TakeCharacterRefreshRequest() => Interlocked.Exchange(ref _refreshCharacter, 0) != 0;
        public string? TakeChatRequest() => Interlocked.Exchange(ref _chatRequest, null);

        public void SendKey(int virtualKey, bool released, bool control, bool shift, bool alt)
        {
            if (!CanExecute) return;
            var modifiers = CefEventFlags.None;
            if (control) modifiers |= CefEventFlags.ControlDown;
            if (shift) modifiers |= CefEventFlags.ShiftDown;
            if (alt) modifiers |= CefEventFlags.AltDown;
            _browser.GetBrowserHost().SendKeyEvent(new KeyEvent
            {
                WindowsKeyCode = virtualKey,
                Type = released ? KeyEventType.KeyUp : KeyEventType.RawKeyDown,
                Modifiers = modifiers,
                IsSystemKey = alt
            });
        }

        public void SendText(string text)
        {
            if (!CanExecute) return;
            foreach (char character in text)
                _browser.GetBrowserHost().SendKeyEvent(new KeyEvent
                {
                    WindowsKeyCode = character,
                    Type = KeyEventType.Char
                });
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(
                    ref _disposed,
                    1) != 0)
            {
                return;
            }

            _browser.Paint -= OnPaint;
            _browser.FrameLoadEnd -= OnFrameLoadEnd;
            _browser.JavascriptMessageReceived -= OnJavascriptMessage;

            _browser.Dispose();

            Interlocked.Exchange( ref _appearanceUpdateRequest, null);
            Interlocked.Exchange(ref _previewRequest, null);
            Interlocked.Exchange(ref _createRequest, null);
            Interlocked.Exchange(ref _chatRequest, null);

            Interlocked.Exchange(
                ref _pendingFrame,
                null);
        }
    }
}
