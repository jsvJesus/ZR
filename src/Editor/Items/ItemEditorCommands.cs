using Avalonia.Interactivity;
using Editor.Items;

namespace Editor;

public sealed partial class MainWindow
{
    private async void ItemEditor_Click(object? sender, RoutedEventArgs e)
    {
        if (!CanSwitchWorkspace || (Viewport.IsPlaying && !Viewport.IsCharacterEditing) || Viewport.IsStarting)
        {
            StatusText.Text = "Завершите Play Mode перед открытием Item Editor.";
            return;
        }
        try
        {
            bool resumeCharacter = Viewport.IsCharacterEditing && Viewport.IsPlaying;
            bool weaponHeld = Viewport.CharacterWeaponRequestedHeld;
            if (resumeCharacter) Viewport.ExitCharacterEditor();
            var window = new ItemEditorWindow(_workspace.Assets);
            await window.ShowDialog(this);
            if (_isClosing) return;
            Viewport.InvalidateItemCatalog(_workspace.Assets);
            await Task.WhenAll(ActorsPanel.LoadCatalogAsync(reload: true), CharacterPanel.ReloadCatalogAsync());
            if (resumeCharacter && CharacterPanel.IsActive && Viewport.HasLoadedLevel)
            {
                await CharacterPanel.ActivateAsync();
                Viewport.SetCharacterWeaponInHands(weaponHeld);
            }
        }
        catch (Exception exception)
        {
            StatusText.Text = $"Item Editor: {exception.Message}";
        }
    }
}
