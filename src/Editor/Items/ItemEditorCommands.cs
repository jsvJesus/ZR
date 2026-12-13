using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using Editor.Items;

namespace Editor;

public sealed partial class MainWindow
{
    private async void ItemEditor_Click(
        object? sender,
        RoutedEventArgs e)
    {
        if (!CanSwitchWorkspace ||
            Viewport.IsPlaying ||
            Viewport.IsStarting)
        {
            StatusText.Text =
                "Завершите Play Mode перед открытием Item Editor.";

            return;
        }

        try
        {
            int mode = await PickItemCatalogModeAsync();

            if (mode == 0)
            {
                return;
            }

            string? directory = null;

            if (mode == 2)
            {
                var folders =
                    await StorageProvider.OpenFolderPickerAsync(
                        new FolderPickerOpenOptions
                        {
                            Title = "Выберите папку каталога V2",
                            AllowMultiple = false
                        });

                directory = folders
                    .FirstOrDefault()
                    ?.TryGetLocalPath();

                if (string.IsNullOrWhiteSpace(directory))
                {
                    return;
                }

                if (!File.Exists(
                        Path.Combine(directory, "manifest.json")))
                {
                    StatusText.Text =
                        "В выбранной папке отсутствует manifest.json.";

                    return;
                }
            }

            var window = new ItemEditorWindow(
                _workspace.Assets,
                directory);

            await window.ShowDialog(this);

            if (mode == 1)
            {
                await ActorsPanel.LoadCatalogAsync(reload: true);
            }
        }
        catch (Exception exception)
        {
            StatusText.Text =
                $"Item Editor: {exception.Message}";
        }
    }

    private Task<int> PickItemCatalogModeAsync()
    {
        var legacy = new Button
        {
            Content = "Открыть Catalog V1",
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        var current = new Button
        {
            Content = "Открыть Catalog V2",
            HorizontalAlignment = HorizontalAlignment.Stretch
        };

        var cancel = new Button
        {
            Content = "Отмена",
            HorizontalAlignment = HorizontalAlignment.Right
        };

        var panel = new StackPanel
        {
            Spacing = 12,
            Margin = new Thickness(18)
        };

        panel.Children.Add(new TextBlock
        {
            Text = "Выберите источник каталога предметов.",
            TextWrapping = Avalonia.Media.TextWrapping.Wrap
        });

        panel.Children.Add(legacy);
        panel.Children.Add(current);
        panel.Children.Add(cancel);

        var dialog = new Window
        {
            Title = "Item Editor — Catalog Source",
            Width = 420,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation =
                WindowStartupLocation.CenterOwner,
            Content = panel
        };

        legacy.Click += (_, _) => dialog.Close(1);
        current.Click += (_, _) => dialog.Close(2);
        cancel.Click += (_, _) => dialog.Close(0);

        return dialog.ShowDialog<int>(this);
    }
}
