using Avalonia.Interactivity;
using Editor.Items;

namespace Editor;

public sealed partial class MainWindow
{
    private async void ItemEditor_Click(object? sender, RoutedEventArgs e)
    {
        if (!CanSwitchWorkspace || Viewport.IsPlaying || Viewport.IsStarting)
        {
            StatusText.Text = "Завершите Play Mode перед открытием Item Editor.";
            return;
        }
        try
        {
            var window = new ItemEditorWindow(_workspace.Assets);
            await window.ShowDialog(this);
            await ActorsPanel.LoadCatalogAsync(reload: true);
        }
        catch (Exception exception)
        {
            StatusText.Text = $"Item Editor: {exception.Message}";
        }
    }
}
