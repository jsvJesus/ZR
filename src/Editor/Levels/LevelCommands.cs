using Editor.Levels;
using ZoneReborn.World.Levels.Models;

namespace Editor
{
    public sealed partial class MainWindow
    {
        private readonly LevelWorkspace _workspace = new();

        private LoadedLevel? _level;

        private CancellationTokenSource? _importCancellation;

        private bool _isClosing;
        private bool _levelOpening;
        private bool _levelSaving;

        private void SetLevelCommandsBusy(bool busy)
        {
            bool localPlay = IsLocalPlayActive;

            bool saving =
                _levelSaving ||
                _savingChangesOnClose ||
                VegetationPanel.IsSaving ||
                ObjectsPanel.IsBusy ||
                TerrainEditorPanel.IsBusy ||
                RoadsPanel.IsSaving;

            bool baseLocked =
                busy ||
                localPlay ||
                _levelOpening ||
                saving ||
                Viewport.IsPlaying ||
                Viewport.IsStarting ||
                CharacterPanel.IsBusy;

            bool dragging =
                Viewport.IsObjectDragging ||
                Viewport.IsActorDragging;

            bool locked = baseLocked || dragging;

            ImportLevelMenu.IsEnabled = !locked;
            NewLevelMenu.IsEnabled = !locked;
            NewLevelToolbarButton.IsEnabled = !locked;

            ImportAllLevelsMenu.IsEnabled = !locked;

            OpenLevelMenu.IsEnabled = !locked;
            SaveLevelMenu.IsEnabled = !locked;

            OpenToolbarButton.IsEnabled = !locked;
            SaveToolbarButton.IsEnabled = !locked;

            PlayButton.IsEnabled =
                localPlay || CanStartLocalPlay();

            NetworkPlayButton.IsEnabled =
                !localPlay &&
                !Viewport.IsPlaying &&
                !Viewport.IsStarting &&
                !CharacterPanel.IsActive;

            CharacterEditorMenu.IsEnabled =
                !localPlay &&
                !busy &&
                !_levelOpening &&
                !saving &&
                !dragging;

            LevelEditorMenu.IsEnabled =
                CanSwitchWorkspace;

            SceneEditorMenu.IsEnabled =
                CanSwitchWorkspace;

            ObjectsEditorMenu.IsEnabled =
                CanSwitchWorkspace;

            WorkspaceNavigation.IsEnabled =
                CanSwitchWorkspace;

            TerrainEditorPanel.IsEnabled = !locked;

            EnvironmentPanel.IsEnabled =
                !localPlay &&
                !busy &&
                !_levelOpening &&
                !saving;

            CharacterPanel.IsEnabled =
                !localPlay && !dragging;

            VegetationPanel.IsEnabled = !locked;

            RoadsPanel.IsEnabled = !locked;

            ActorsPanel.IsEnabled = !baseLocked;

            ActorsPanel.BrowserContent.IsEnabled =
                !locked;

            ObjectsPanel.IsEnabled = !baseLocked;

            CancelImportMenu.IsEnabled = busy;

            TerrainEditorPanel.RefreshMode();
            VegetationPanel.RefreshMode();
            ActorsPanel.RefreshMode();
            ObjectsPanel.RefreshMode();

            UpdateHistoryButtons();
        }
    }
}
