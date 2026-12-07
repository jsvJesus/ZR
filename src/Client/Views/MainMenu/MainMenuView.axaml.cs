using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Client.Loading;
using Client.Localization;
using Network.Client;
using ZoneReborn.World.Assets;

namespace Client.Views.MainMenu
{
    public sealed partial class MainMenuView :
        UserControl,
        IDisposable
    {
        private enum Page
        {
            Home,
            Characters,
            Skills,
            Equipment,
            Shop,
            Play,
            Clan,
            Workshop,
            Achievements,
            Settings,
            Faction,
            Squad,
            Tasks,
            Friends,
            GlobalChat,
            ClanChat,
            SquadChat,
            Notifications
        }

        private readonly MainMenuAssets _assets;

        private readonly Canvas _canvas;

        private readonly Canvas _pageLayer = new();

        private readonly List<Action> _refreshNavigation = new();

        private readonly TextBlock _networkText = new()
        {
            FontSize = 14,
            TextAlignment = TextAlignment.Center,
            Foreground = new SolidColorBrush(
                Color.Parse("#A8BD70"))
        };

        private Control? _squadPanel;

        private Control? _tasksPanel;

        private Control? _sceneHint;

        private Page _currentPage = Page.Home;

        private int _equipmentTab;

        private readonly int _itemCount;

        private readonly int _equipmentCount;

        private readonly int _skinCount;

        private bool _connectionLost;

        private bool _disposed;

        public event Action? ExitRequested;

        public MainMenuView()
        {
            AvaloniaXamlLoader.Load(this);

            _canvas = this.FindControl<Canvas>("MenuCanvas")
                ?? throw new InvalidOperationException(
                    "Main menu canvas was not found.");

            _assets = new MainMenuAssets(
                AssetPaths.FromApplication());
        }

        internal MainMenuView(MenuResources resources)
            : this()
        {
            _itemCount = resources.Items.Count;
            _equipmentCount = resources.Equipment.Items.Count;
            _skinCount = resources.Skins.Skins.Count;

            try
            {
                BuildBackground();
                BuildNavigation();
                BuildServerPanel();
                BuildSidePanels();
                BuildFooter();

                Place(
                    _canvas,
                    _pageLayer,
                    205,
                    145,
                    1190,
                    665);

                OpenPage(Page.Home);
            }
            catch
            {
                Dispose();

                throw;
            }
        }

        private void BuildBackground()
        {
            Image background = new()
            {
                Source = _assets.GetBackground(),
                Stretch = Stretch.UniformToFill,
                IsHitTestVisible = false
            };

            Place(_canvas, background, 0, 0, 1600, 900);

            Place(
                _canvas,
                new Border
                {
                    Background = Brush("#40000000"),
                    IsHitTestVisible = false
                },
                0,
                0,
                1600,
                900);

            _sceneHint = Text(
                T(
                    "Character preview is not available yet",
                    "Предпросмотр персонажа пока недоступен"),
                15,
                "#AAA99E");

            Place(
                _canvas,
                _sceneHint,
                400,
                790,
                800,
                30);
        }

        private void BuildNavigation()
        {
            Place(
                _canvas,
                Texture("panels/navigation_background.png"),
                0,
                0,
                1600,
                94);

            AddNavigationButton(
                Page.Settings,
                "settings",
                6,
                48,
                iconOnly: true);

            BuildProfile();

            AddNavigationButton(
                Page.Skills,
                "skills",
                376,
                96);

            AddNavigationButton(
                Page.Equipment,
                "equipment",
                474,
                112);

            AddNavigationButton(
                Page.Shop,
                "shop",
                588,
                94);

            AddNavigationButton(
                Page.Play,
                null,
                684,
                206,
                play: true);

            AddNavigationButton(
                Page.Clan,
                "clan",
                892,
                96);

            AddNavigationButton(
                Page.Workshop,
                "workshop",
                990,
                112);

            AddNavigationButton(
                Page.Achievements,
                "achievements",
                1104,
                128);

            BuildFaction();

            Button exit = CreateButton(
                string.Empty,
                "exit",
                () => ExitRequested?.Invoke());

            ToolTip.SetTip(
                exit,
                T("Exit game", "Выйти из игры"));

            Place(_canvas, exit, 1546, 8, 48, 76);
        }

        private void BuildProfile()
        {
            Canvas profile = CreatePanel(
                "panels/panel_small.png",
                314,
                76);

            Button avatar = CreateButton(
                string.Empty,
                "friends",
                () => OpenPage(Page.Characters),
                avatar: true);

            ToolTip.SetTip(
                avatar,
                T("Select character", "Выбрать персонажа"));

            Place(profile, avatar, 6, 7, 62, 62);

            Place(
                profile,
                Text(
                    T("No character selected", "Персонаж не выбран"),
                    14,
                    "#E4E0D5",
                    center: false),
                77,
                10,
                148,
                23);

            Place(
                profile,
                Text(
                    T("Level —", "Уровень —"),
                    12,
                    "#A8A99F",
                    center: false),
                77,
                36,
                148,
                18);

            Place(
                profile,
                Texture("profile/experience_background.png"),
                77,
                58,
                145,
                7);

            Place(
                profile,
                Texture(
                    "currency/credits.png",
                    Stretch.Uniform),
                233,
                9,
                23,
                23);

            Place(
                profile,
                Text("—", 14, "#D6D4CA"),
                260,
                12,
                44,
                20);

            Place(
                profile,
                Texture(
                    "currency/gold.png",
                    Stretch.Uniform),
                233,
                40,
                23,
                23);

            Place(
                profile,
                Text("—", 14, "#D3A759"),
                260,
                43,
                44,
                20);

            Place(_canvas, profile, 58, 8, 314, 76);
        }

        private void BuildFaction()
        {
            Canvas faction = CreatePanel(
                "panels/panel_small.png",
                308,
                76);

            Button button = CreateButton(
                T("FACTION", "ГРУППИРОВКА"),
                "shield",
                () => OpenPage(Page.Faction),
                horizontal: true);

            Place(faction, button, 5, 6, 298, 42);

            Place(
                faction,
                Text(
                    T("No faction data", "Нет данных о группировке"),
                    12,
                    "#A9AA9E"),
                8,
                52,
                292,
                18);

            Place(_canvas, faction, 1234, 8, 308, 76);
        }

        private void BuildServerPanel()
        {
            Canvas panel = CreatePanel(
                "panels/panel_small.png",
                320,
                36);

            Place(panel, _networkText, 8, 9, 304, 23);

            Place(_canvas, panel, 640, 98, 320, 36);
        }

        private void BuildSidePanels()
        {
            _squadPanel = CreateSidePanel(
                T("SQUAD", "ОТРЯД"),
                "squad",
                Page.Squad);

            _tasksPanel = CreateSidePanel(
                T("TASKS", "ЗАДАНИЯ"),
                "achievements",
                Page.Tasks);

            Place(
                _canvas,
                _squadPanel,
                12,
                205,
                142,
                160);

            Place(
                _canvas,
                _tasksPanel,
                1446,
                205,
                142,
                160);
        }

        private Control CreateSidePanel(
            string title,
            string icon,
            Page page)
        {
            Canvas panel = CreatePanel(
                "panels/panel_frame.png",
                142,
                160);

            Place(
                panel,
                Text(title, 16, "#E1DED2", bold: true),
                8,
                16,
                126,
                25);

            Place(
                panel,
                CreateButton(
                    T("Open", "Открыть"),
                    icon,
                    () => OpenPage(page)),
                12,
                52,
                118,
                94);

            return panel;
        }

        private void BuildFooter()
        {
            Place(
                _canvas,
                Texture("panels/footer_background.png"),
                0,
                846,
                1600,
                54);

            AddFooterButton(
                Page.Friends,
                "friends",
                12,
                140);

            AddFooterButton(
                Page.GlobalChat,
                "chat",
                158,
                175);

            AddFooterButton(
                Page.ClanChat,
                "chat",
                339,
                175);

            AddFooterButton(
                Page.SquadChat,
                "chat",
                520,
                175);

            AddFooterButton(
                Page.Notifications,
                "notifications",
                1368,
                220);
        }

        private void AddNavigationButton(
            Page page,
            string? icon,
            double x,
            double width,
            bool play = false,
            bool iconOnly = false)
        {
            string title = PageTitle(page);

            Button button = CreateButton(
                iconOnly
                    ? string.Empty
                    : title.ToUpperInvariant(),
                icon,
                () => TogglePage(page),
                navigationPage: page,
                play: play);

            ToolTip.SetTip(button, title);

            Place(
                _canvas,
                button,
                x,
                8,
                width,
                76);
        }

        private void AddFooterButton(
            Page page,
            string icon,
            double x,
            double width)
        {
            Button button = CreateButton(
                PageTitle(page),
                icon,
                () => TogglePage(page),
                navigationPage: page,
                horizontal: true);

            Place(
                _canvas,
                button,
                x,
                853,
                width,
                40);
        }

        private Button CreateButton(
            string title,
            string? icon,
            Action action,
            Page? navigationPage = null,
            bool play = false,
            bool horizontal = false,
            bool selected = false,
            bool avatar = false)
        {
            string normalPath;
            string hoverPath;
            string pressedPath;
            string disabledPath;

            if (play)
            {
                normalPath = "buttons/play_normal.png";
                hoverPath = "buttons/play_hover.png";
                pressedPath = "buttons/play_pressed.png";
                disabledPath = "buttons/play_disabled.png";
            }
            else if (avatar)
            {
                normalPath = "profile/avatar_frame.png";
                hoverPath = "profile/avatar_frame_active.png";
                pressedPath = hoverPath;
                disabledPath = normalPath;
            }
            else
            {
                normalPath = "buttons/normal.png";
                hoverPath = "buttons/hover.png";
                pressedPath = "buttons/active.png";
                disabledPath = "buttons/disabled.png";
            }

            Bitmap normal = _assets.Get(normalPath);
            Bitmap hover = _assets.Get(hoverPath);
            Bitmap pressed = _assets.Get(pressedPath);
            Bitmap disabled = _assets.Get(disabledPath);

            Image texture = new()
            {
                Source = normal,
                Stretch = Stretch.Fill,
                IsHitTestVisible = false
            };

            Grid visual = new()
            {
                Background = Brushes.Transparent
            };

            visual.Children.Add(texture);

            StackPanel content = new()
            {
                Orientation = horizontal
                    ? Orientation.Horizontal
                    : Orientation.Vertical,

                HorizontalAlignment =
                    HorizontalAlignment.Center,

                VerticalAlignment =
                    VerticalAlignment.Center,

                Spacing = horizontal ? 8 : 5,

                IsHitTestVisible = false
            };

            Image? symbol = null;

            Bitmap? normalIcon = null;
            Bitmap? activeIcon = null;

            if (!string.IsNullOrWhiteSpace(icon))
            {
                normalIcon = _assets.Get(
                    $"icons/{icon}.png");

                activeIcon = icon == "shield"
                    ? normalIcon
                    : _assets.Get(
                        $"icons/{icon}_active.png");

                symbol = new Image
                {
                    Source = normalIcon,

                    Width = horizontal ? 21 : 31,
                    Height = horizontal ? 21 : 31,

                    Stretch = Stretch.Uniform,

                    HorizontalAlignment =
                        HorizontalAlignment.Center,

                    VerticalAlignment =
                        VerticalAlignment.Center
                };

                content.Children.Add(symbol);
            }

            if (!string.IsNullOrWhiteSpace(title))
            {
                content.Children.Add(
                    Text(
                        title,
                        play ? 30 : 14,
                        "#E3DED1",
                        bold: play));
            }

            visual.Children.Add(content);

            Button button = new()
            {
                Content = visual,
                Padding = new Thickness(0)
            };

            button.Classes.Add("menuButton");

            void Refresh()
            {
                if (_disposed)
                {
                    return;
                }

                bool enabled =
                    button.IsEffectivelyEnabled;

                bool active =
                    selected ||
                    (navigationPage.HasValue &&
                     navigationPage.Value == _currentPage);

                bool hovered =
                    button.IsPointerOver;

                texture.Source =
                    !enabled
                        ? disabled
                        : button.IsPressed || active
                            ? pressed
                            : hovered
                                ? hover
                                : normal;

                if (symbol is not null)
                {
                    symbol.Source =
                        enabled && (active || hovered)
                            ? activeIcon
                            : normalIcon;

                    symbol.Opacity = enabled
                        ? 1.0
                        : 0.45;
                }
            }

            button.PropertyChanged += (_, args) =>
            {
                if (args.Property ==
                        InputElement.IsPointerOverProperty ||
                    args.Property ==
                        InputElement.IsEffectivelyEnabledProperty ||
                    args.Property ==
                        Button.IsPressedProperty)
                {
                    Refresh();
                }
            };

            button.Click += (_, _) => action();

            if (navigationPage.HasValue)
            {
                _refreshNavigation.Add(Refresh);
            }

            Refresh();

            return button;
        }

        private void TogglePage(Page page)
        {
            OpenPage(
                _currentPage == page
                    ? Page.Home
                    : page);
        }

        private void OpenPage(Page page)
        {
            if (_disposed || _connectionLost)
            {
                return;
            }

            _currentPage = page;

            bool home = page == Page.Home;

            if (_squadPanel is not null)
            {
                _squadPanel.IsVisible = home;
            }

            if (_tasksPanel is not null)
            {
                _tasksPanel.IsVisible = home;
            }

            if (_sceneHint is not null)
            {
                _sceneHint.IsVisible = home;
            }

            _pageLayer.Children.Clear();
            _pageLayer.IsVisible = !home;

            foreach (Action refresh in _refreshNavigation)
            {
                refresh();
            }

            if (home)
            {
                return;
            }

            BuildPage(page);
        }

        private void BuildPage(Page page)
        {
            Canvas content = new();

            Border panel = new()
            {
                Background = Brush("#F0181917"),
                BorderBrush = Brush("#666257"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(3),
                Child = content
            };

            Place(
                _pageLayer,
                panel,
                0,
                0,
                1190,
                665);

            Place(
                content,
                Text(
                    PageTitle(page).ToUpperInvariant(),
                    24,
                    "#E5DCCB",
                    center: false,
                    bold: true),
                30,
                24,
                900,
                40);

            Place(
                content,
                CreateButton(
                    T("BACK", "НАЗАД"),
                    null,
                    () => OpenPage(Page.Home)),
                1000,
                19,
                160,
                44);

            Place(
                content,
                Texture("decor/divider.png"),
                25,
                76,
                1140,
                5);

            if (page == Page.Equipment)
            {
                BuildEquipmentPage(content);

                return;
            }

            Place(
                content,
                Text(
                    GetPageDescription(page),
                    20,
                    "#B4B4A9"),
                90,
                290,
                1010,
                110);
        }

        private void BuildEquipmentPage(Canvas content)
        {
            string[] tabs =
            [
                T("INVENTORY", "ИНВЕНТАРЬ"),
                T("EQUIPMENT", "ЭКИПИРОВКА"),
                T("STORAGE", "СКЛАД"),
                T("CUSTOMIZATION", "КАСТОМИЗАЦИЯ")
            ];

            for (int i = 0; i < tabs.Length; i++)
            {
                int tab = i;

                Button button = CreateButton(
                    tabs[tab],
                    null,
                    () =>
                    {
                        _equipmentTab = tab;

                        OpenPage(Page.Equipment);
                    },
                    selected: tab == _equipmentTab);

                Place(
                    content,
                    button,
                    30 + tab * 283,
                    99,
                    270,
                    48);
            }

            string description = _equipmentTab switch
            {
                0 => T(
                    "Select a character to view their inventory.",
                    "Выберите персонажа для просмотра инвентаря."),

                1 => T(
                    $"Equipment definitions loaded: {_equipmentCount}\nCharacter equipment is not available yet.",
                    $"Загружено определений экипировки: {_equipmentCount}\nЭкипировка персонажа пока недоступна."),

                2 => T(
                    $"Item catalog loaded: {_itemCount}\nServer storage is not available yet.",
                    $"Загружено предметов в каталоге: {_itemCount}\nСерверный склад пока недоступен."),

                3 => T(
                    $"Appearance options loaded: {_skinCount}\nCharacter customization is not available yet.",
                    $"Загружено вариантов внешности: {_skinCount}\nКастомизация персонажа пока недоступна."),

                _ => string.Empty
            };

            Place(
                content,
                Text(
                    description,
                    20,
                    "#B4B4A9"),
                90,
                300,
                1010,
                110);
        }

        private static string PageTitle(Page page)
        {
            return page switch
            {
                Page.Home => T("Main menu", "Главное меню"),
                Page.Characters => T("Characters", "Персонажи"),
                Page.Skills => T("Skills", "Умения"),
                Page.Equipment => T("Equipment", "Экипировка"),
                Page.Shop => T("Shop", "Магазин"),
                Page.Play => T("Play", "Играть"),
                Page.Clan => T("Clan", "Клан"),
                Page.Workshop => T("Workshop", "Мастерская"),
                Page.Achievements => T("Achievements", "Достижения"),
                Page.Settings => T("Settings", "Настройки"),
                Page.Faction => T("Faction", "Группировка"),
                Page.Squad => T("Squad", "Отряд"),
                Page.Tasks => T("Tasks", "Задания"),
                Page.Friends => T("Friends", "Друзья"),
                Page.GlobalChat => T("Global chat", "Общий чат"),
                Page.ClanChat => T("Clan chat", "Клановый чат"),
                Page.SquadChat => T("Squad chat", "Чат отряда"),
                Page.Notifications => T("Notifications", "Уведомления"),

                _ => string.Empty
            };
        }

        private static string GetPageDescription(Page page)
        {
            return page switch
            {
                Page.Characters => T(
                    "Character creation and selection are not available yet.",
                    "Создание и выбор персонажей пока недоступны."),

                Page.Play => T(
                    "Entry to the game world is not available yet.",
                    "Вход в игровой мир пока недоступен."),

                Page.Shop => T(
                    "The server shop is not available yet.",
                    "Серверный магазин пока недоступен."),

                Page.Squad => T(
                    "Squad management is not available yet.",
                    "Управление отрядом пока недоступно."),

                Page.GlobalChat or
                Page.ClanChat or
                Page.SquadChat => T(
                    "Chat interface is not connected yet.",
                    "Интерфейс чата пока не подключён."),

                Page.Settings => T(
                    "Game settings will be available in a later development stage.",
                    "Игровые настройки будут доступны на следующем этапе разработки настроек."),

                _ => T(
                    "This section is not available yet.",
                    "Этот раздел пока недоступен.")
            };
        }

        internal void UpdateConnection(
            ClientConnection connection)
        {
            if (_disposed || _connectionLost)
            {
                return;
            }

            string text = connection.IsConnected
                ? T(
                    $"SERVER ONLINE  |  {connection.Ping} ms",
                    $"СЕРВЕР ДОСТУПЕН  |  {connection.Ping} мс")
                : T(
                    "SERVER OFFLINE",
                    "СЕРВЕР НЕДОСТУПЕН");

            if (_networkText.Text != text)
            {
                _networkText.Text = text;
            }

            _networkText.Foreground = connection.IsConnected
                ? Brush("#A8BD70")
                : Brush("#D07D65");
        }

        internal void ShowConnectionLost(string message)
        {
            if (_disposed || _connectionLost)
            {
                return;
            }

            _connectionLost = true;

            _networkText.Text = T(
                "SERVER OFFLINE",
                "СЕРВЕР НЕДОСТУПЕН");

            _networkText.Foreground =
                Brush("#D07D65");

            Canvas overlay = new()
            {
                Background = Brush("#ED10110F")
            };

            Place(
                overlay,
                Text(
                    T(
                        "CONNECTION LOST",
                        "СОЕДИНЕНИЕ ПОТЕРЯНО"),
                    30,
                    "#D07D65",
                    bold: true),
                350,
                325,
                900,
                50);

            Place(
                overlay,
                Text(message, 17, "#D1CEC5"),
                300,
                395,
                1000,
                100);

            Place(
                overlay,
                CreateButton(
                    T("EXIT GAME", "ВЫЙТИ ИЗ ИГРЫ"),
                    null,
                    () => ExitRequested?.Invoke()),
                650,
                525,
                300,
                58);

            Place(
                _canvas,
                overlay,
                0,
                0,
                1600,
                900);
        }

        private Canvas CreatePanel(
            string texture,
            double width,
            double height)
        {
            Canvas panel = new()
            {
                Width = width,
                Height = height
            };

            Place(
                panel,
                Texture(texture),
                0,
                0,
                width,
                height);

            return panel;
        }

        private Image Texture(
            string relativePath,
            Stretch stretch = Stretch.Fill)
        {
            return new Image
            {
                Source = _assets.Get(relativePath),
                Stretch = stretch,
                IsHitTestVisible = false
            };
        }

        private static TextBlock Text(
            string value,
            double fontSize,
            string color,
            bool center = true,
            bool bold = false)
        {
            return new TextBlock
            {
                Text = value,
                FontSize = fontSize,
                Foreground = Brush(color),

                FontWeight = bold
                    ? FontWeight.Bold
                    : FontWeight.Normal,

                TextAlignment = center
                    ? TextAlignment.Center
                    : TextAlignment.Left,

                TextWrapping = TextWrapping.Wrap
            };
        }

        private static SolidColorBrush Brush(string color)
        {
            return new SolidColorBrush(
                Color.Parse(color));
        }

        private static string T(
            string english,
            string russian)
        {
            return ClientText.Get(
                english,
                russian);
        }

        private static void Place(
            Canvas canvas,
            Control control,
            double x,
            double y,
            double width,
            double height)
        {
            control.Width = width;
            control.Height = height;

            Canvas.SetLeft(control, x);
            Canvas.SetTop(control, y);

            canvas.Children.Add(control);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            _refreshNavigation.Clear();

            _pageLayer.Children.Clear();

            _canvas.Children.Clear();

            Content = null;

            ExitRequested = null;

            _assets.Dispose();
        }
    }
}
