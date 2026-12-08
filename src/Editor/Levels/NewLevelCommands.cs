using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using ZoneReborn.World.Levels.Storage;

namespace Editor;

public sealed partial class MainWindow
{
    private async void NewLevel_Click(object? sender, RoutedEventArgs e)
    {
        if (!CanSwitchWorkspace || Viewport.IsPlaying || Viewport.IsStarting)
            return;

        _levelOpening = true;
        UpdatePlayControls();
        try
        {
            string? name = await AskEmptyLevelNameAsync();
            if (name == null || _isClosing) return;

            StatusText.Text = $"Создание пустого уровня: {name}…";
            string path = await _workspace.CreateEmptyAsync(name);
            if (_isClosing) return;

            // OpenLevelAsync takes over the same command lock without yielding to other commands.
            _levelOpening = false;
            await OpenLevelAsync(path);
            if (_isClosing) return;

            ObjectsPlace_Click(this, new RoutedEventArgs());
            GridCheck.IsChecked = true;
            StatusText.Text = $"Создан пустой уровень {name}. Выберите модель и задайте координаты размещения.";
        }
        catch (Exception exception)
        {
            if (!_isClosing) StatusText.Text = $"Ошибка создания уровня: {exception.Message}";
        }
        finally
        {
            _levelOpening = false;
            if (!_isClosing) UpdatePlayControls();
        }
    }

    private Task<string?> AskEmptyLevelNameAsync()
    {
        var input = new TextBox { Text = "mainmenu", PlaceholderText = "Имя уровня" };
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.OrangeRed };
        var root = new StackPanel { Spacing = 12, Margin = new Thickness(20) };
        root.Children.Add(new TextBlock { Text = "Новый пустой уровень", FontWeight = FontWeight.Bold });
        root.Children.Add(new TextBlock
        {
            Text = "Без Terrain и объектов. Модели можно добавлять по координатам, а освещение и камеру — настроить в редакторе.",
            TextWrapping = TextWrapping.Wrap
        });
        root.Children.Add(input);
        root.Children.Add(new TextBlock
        {
            Text = "Сохранение: packs/levels/<имя>/level.json. Существующие уровни не перезаписываются.",
            TextWrapping = TextWrapping.Wrap
        });
        root.Children.Add(error);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        var accept = new Button { Content = "Создать" };
        var cancel = new Button { Content = "Отмена" };
        buttons.Children.Add(accept);
        buttons.Children.Add(cancel);
        root.Children.Add(buttons);
        var dialog = new Window
        {
            Title = "Создать пустой уровень",
            Width = 470,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = root
        };
        accept.Click += (_, _) =>
        {
            try
            {
                string name = (input.Text ?? "").Trim();
                EmptyLevelStorage.ValidateName(name);
                string path = Path.Combine(_workspace.Assets.Levels, name);
                if (Directory.Exists(path) || File.Exists(path))
                    throw new IOException("Это имя уже занято. Укажите другое имя уровня.");
                dialog.Close(name);
            }
            catch (Exception exception) { error.Text = exception.Message; }
        };
        cancel.Click += (_, _) => dialog.Close(null);
        dialog.Opened += (_, _) => { input.Focus(); input.SelectAll(); };
        return dialog.ShowDialog<string?>(this);
    }
}
