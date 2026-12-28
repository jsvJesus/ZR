using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;

namespace Runtime.Viewport;

public sealed partial class DxViewportHost
{
    public bool ManagePlayWindow { get; init; }
    private GraphicsSettings? _graphics;
    private bool _windowSettingsApplied;
    private Window? _graphicsWindow;
    private Window? _diagnosticsOwner;
    private string? _originalTitle;

    private void UpdateGraphics()
    {
        if (!IsPlaying)
        {
            StopDiagnostics();
            _graphicsWindow?.Close();
            _renderer!.Graphics = null;
            if (_timer.Interval.TotalMilliseconds != 16) _timer.Interval = TimeSpan.FromMilliseconds(16);
            return;
        }

        _graphics ??= GraphicsSettings.Load();
        if (ManagePlayWindow && !_windowSettingsApplied && TopLevel.GetTopLevel(this) is Window owner)
        {
            owner.WindowState = _graphics.Fullscreen ? WindowState.FullScreen : WindowState.Normal;
            if (!_graphics.Fullscreen && _graphics.WindowWidth > 0)
            {
                owner.Width = _graphics.WindowWidth / owner.RenderScaling;
                owner.Height = _graphics.WindowWidth * 9.0 / 16 / owner.RenderScaling;
            }
            _windowSettingsApplied = true;
        }
        _renderer!.Graphics = _graphics;
        var interval = TimeSpan.FromMilliseconds(_graphics.FrameLimit == 0 ? 1 : 1000.0 / _graphics.FrameLimit);
        if (_timer.Interval != interval) _timer.Interval = interval;
        if (_diagnosticsOwner != null && _renderer.Diagnostics is { } stats && _diagnosticsOwner.Title != stats)
        {
            _diagnosticsOwner.Title = stats;
        }
    }

    private void StopDiagnostics()
    {
        if (_diagnosticsOwner != null)
        {
            _diagnosticsOwner.Title = _originalTitle;
            _diagnosticsOwner = null;
        }

        _renderer?.SetDiagnostics(false);
    }

    private void ToggleDiagnostics()
    {
        if (_diagnosticsOwner != null)
        {
            StopDiagnostics();
            return;
        }

        if (TopLevel.GetTopLevel(this) is Window owner && _renderer != null)
        {
            _originalTitle = owner.Title;
            _diagnosticsOwner = owner;
            _renderer.SetDiagnostics(true);
        }
    }

    private void ShowGraphics()
    {
        if (!IsPlaying || _graphicsWindow != null || TopLevel.GetTopLevel(this) is not Window owner)
        {
            return;
        }

        bool russian = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru";
        string Text(string ru, string en) => russian ? ru : en;
        var panel = new StackPanel { Spacing = 9, Margin = new Thickness(20) };
        var dialog = new Window
        {
            Title = Text("Графика", "Graphics"),
            Width = 430,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = panel
        };

        ComboBox Choice(string label, params string[] values)
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,170") };
            row.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
            var choice = new ComboBox { ItemsSource = values, HorizontalAlignment = HorizontalAlignment.Stretch };
            Grid.SetColumn(choice, 1);
            row.Children.Add(choice);
            panel.Children.Add(row);
            return choice;
        }

        int[] widths = [0, 1280, 1600, 1920, 2560];
        ComboBox? resolution = null;
        ComboBox? mode = null;
        if (ManagePlayWindow)
        {
            resolution = Choice(Text("Размер окна", "Window size"), [Text("Текущий", "Current"),
                .. widths.Skip(1).Select(w => $"{w}×{w * 9 / 16}")]);
            mode = Choice(Text("Режим", "Display mode"), Text("Окно", "Windowed"), Text("Полный экран", "Fullscreen"));
            resolution.SelectedIndex = Array.IndexOf(widths, _graphics?.WindowWidth ?? 0);
            mode.SelectedIndex = _graphics?.Fullscreen == true ? 1 : 0;
            resolution.IsEnabled = mode.SelectedIndex == 0;
            mode.SelectionChanged += (_, _) => resolution.IsEnabled = mode.SelectedIndex == 0;
        }
        var preset = Choice(Text("Качество", "Quality"), Text("Низкое", "Low"),
            Text("Среднее", "Medium"), Text("Высокое", "High"), Text("Ультра", "Ultra"),
            Text("Своё", "Custom"));
        string off = Text("Выкл.", "Off");
        var shadows = Choice(Text("Тени", "Shadows"), off, "1024²", "2048²");
        int[] distances = [10, 20, 30, 35, 40, 50, 60, 70, 80, 90, 100];
        string[] meters = distances.Select(d => d + Text(" м", " m")).ToArray();
        var shadowDistance = Choice(Text("Дальность теней", "Shadow distance"), meters);
        var grass = Choice(Text("Дальность травы", "Grass distance"), [off, .. meters]);
        var ao = Choice("GTAO", off, "1", "2", "3");
        var reflections = Choice(Text("Отражения", "Reflections"), off, Text("Средние", "Medium"), Text("Высокие", "High"));
        var taa = Choice("TAA", off, Text("Вкл.", "On"));
        var bloom = Choice(Text("Свечение", "Bloom"), off, Text("Вкл.", "On"));
        var vsync = Choice(Text("Вертикальная синхронизация", "VSync"), off, Text("Вкл.", "On"));
        int[] limits = [0, 30, 60, 90, 120, 144];
        var limit = Choice(Text("Лимит FPS", "FPS limit"), [off, .. limits.Skip(1).Select(n => n.ToString())]);
        if (_renderer?.Diagnostics is { } diagnostics)
        {
            panel.Children.Add(new TextBlock
            {
                Text = diagnostics,
                TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                FontSize = 12
            });
        }
        var error = new TextBlock { TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        panel.Children.Add(error);
        var apply = new Button { Content = Text("Применить", "Apply"), HorizontalAlignment = HorizontalAlignment.Right };
        panel.Children.Add(apply);

        bool updating = false;
        void Display(GraphicsSettings settings)
        {
            updating = true;
            shadows.SelectedIndex = settings.ShadowSize / 1024;
            shadowDistance.SelectedIndex = Array.IndexOf(distances, settings.ShadowDistance);
            grass.SelectedIndex = settings.GrassDistance == 0 ? 0 : Array.IndexOf(distances, settings.GrassDistance) + 1;
            ao.SelectedIndex = settings.AmbientOcclusion;
            reflections.SelectedIndex = settings.Reflections;
            taa.SelectedIndex = settings.Taa ? 1 : 0;
            bloom.SelectedIndex = settings.Bloom ? 1 : 0;
            vsync.SelectedIndex = settings.VSync ? 1 : 0;
            limit.SelectedIndex = Array.IndexOf(limits, settings.FrameLimit);
            int index = Array.IndexOf(GraphicsSettings.Presets, settings with { WindowWidth = 0, Fullscreen = false });
            preset.SelectedIndex = index < 0 ? 4 : index;
            updating = false;
        }

        Display(_graphics ?? GraphicsSettings.Load());
        preset.SelectionChanged += (_, _) =>
        {
            if (!updating && preset.SelectedIndex is >= 0 and < 4)
            {
                Display(GraphicsSettings.Presets[preset.SelectedIndex]);
            }
        };
        foreach (var choice in new[] { shadows, shadowDistance, grass, ao, reflections, taa, bloom, vsync, limit })
        {
            choice.SelectionChanged += (_, _) =>
            {
                if (!updating) preset.SelectedIndex = 4;
            };
        }

        apply.Click += (_, _) =>
        {
            var settings = new GraphicsSettings
            {
                WindowWidth = resolution == null ? _graphics?.WindowWidth ?? 0 : widths[resolution.SelectedIndex],
                Fullscreen = mode == null ? _graphics?.Fullscreen == true : mode.SelectedIndex == 1,
                ShadowSize = shadows.SelectedIndex * 1024,
                ShadowDistance = distances[shadowDistance.SelectedIndex],
                GrassDistance = grass.SelectedIndex == 0 ? 0 : distances[grass.SelectedIndex - 1],
                AmbientOcclusion = ao.SelectedIndex,
                Reflections = reflections.SelectedIndex,
                Taa = taa.SelectedIndex == 1,
                Bloom = bloom.SelectedIndex == 1,
                VSync = vsync.SelectedIndex == 1,
                FrameLimit = limits[limit.SelectedIndex]
            };
            try
            {
                settings.Save();
                _graphics = settings;
                _windowSettingsApplied = false;
                dialog.Close();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                error.Text = Text("Ошибка сохранения", "Save failed") + " — " + ex.Message;
            }
        };

        dialog.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) dialog.Close();
        };
        dialog.Closed += (_, _) =>
        {
            _graphicsWindow = null;
            if (IsPlaying && _windowHandle != nint.Zero) SetFocus(_windowHandle);
        };
        _graphicsWindow = dialog;
        ReleasePlayMouse(false);
        _ = dialog.ShowDialog(owner);
    }
}
