using System.IO;
using Avalonia.Interactivity;
using Editor.Play;
using ZoneReborn.World.Characters.Locomotion;

namespace Editor
{
    public sealed partial class MainWindow
    {
        private LocalPlayWindow? _localPlayWindow;

        private CancellationTokenSource? _localPlayCancellation;

        private bool IsLocalPlayActive =>
            _localPlayWindow != null ||
            _localPlayCancellation != null;

        private async void Play_Click(
            object? sender,
            RoutedEventArgs e)
        {
            if (IsLocalPlayActive)
            {
                StopLocalPlay();
                return;
            }

            if (!CanStartLocalPlay())
                return;

            await StartStandaloneLocalPlayAsync();
        }

        private bool CanStartLocalPlay()
        {
            return
                !_isClosing &&
                _level != null &&
                _networkPlayWindow == null &&
                _importCancellation == null &&
                !_levelOpening &&
                !_levelSaving &&
                !_savingChangesOnClose &&
                !CharacterPanel.IsActive &&
                !CharacterPanel.IsBusy &&
                !VegetationPanel.IsSaving &&
                !ObjectsPanel.IsBusy &&
                !TerrainEditorPanel.IsBusy &&
                !RoadsPanel.IsSaving &&
                !Viewport.IsPlaying &&
                !Viewport.IsStarting &&
                !Viewport.IsObjectDragging &&
                !Viewport.IsActorDragging;
        }

        private async Task StartStandaloneLocalPlayAsync()
        {
            var sourceLevel = _level;

            if (sourceLevel == null)
                return;

            var camera = Viewport.CameraPose;

            using var cancellation =
                new CancellationTokenSource();

            _localPlayCancellation = cancellation;

            CancellationToken token = cancellation.Token;

            UpdatePlayControls();

            try
            {
                StatusText.Text =
                    "Local Play: сохранение уровня...";

                await TerrainEditorPanel.SavePendingAsync();
                token.ThrowIfCancellationRequested();

                await VegetationPanel.SavePendingAsync();
                token.ThrowIfCancellationRequested();

                await ObjectsPanel.SavePendingAsync();
                token.ThrowIfCancellationRequested();

                await EnvironmentPanel.SavePendingAsync();
                token.ThrowIfCancellationRequested();

                await RoadsPanel.SavePendingAsync();
                token.ThrowIfCancellationRequested();

                await ActorsPanel.SavePendingAsync();
                token.ThrowIfCancellationRequested();

                if (_isClosing)
                    return;

                Viewport.SuspendRendering();

                LocalPlayPausedPanel.IsVisible = true;

                StatusText.Text =
                    "Local Play: загрузка игровой сцены...";

                string levelPath = Path.Combine(
                    sourceLevel.Directory,
                    "level.json");

                var playLevel = await _workspace.OpenAsync(
                    levelPath,
                    token);

                token.ThrowIfCancellationRequested();

                if (_isClosing)
                    return;

                var window = new LocalPlayWindow(
                    playLevel,
                    _workspace.Assets,
                    camera);

                _localPlayWindow = window;

                window.Closed += (_, _) =>
                {
                    if (!ReferenceEquals(
                        _localPlayWindow,
                        window))
                    {
                        return;
                    }

                    _localPlayWindow = null;

                    if (_isClosing)
                        return;

                    RestoreEditorViewport();

                    StatusText.Text =
                        window.FailureMessage == null
                            ? "Local Play завершён."
                            : $"Ошибка Local Play: {window.FailureMessage}";

                    UpdatePlayControls();
                };

                window.Show();

                StatusText.Text =
                    "Local Play запущен в отдельном окне.";

                UpdatePlayControls();
            }
            catch (OperationCanceledException)
                when (token.IsCancellationRequested)
            {
                if (!_isClosing)
                {
                    StatusText.Text =
                        "Запуск Local Play отменён.";
                }
            }
            catch (Exception exception)
            {
                if (!_isClosing)
                {
                    StatusText.Text =
                        $"Ошибка Local Play: {exception.Message}";
                }

                StopLocalPlay();
            }
            finally
            {
                if (ReferenceEquals(
                    _localPlayCancellation,
                    cancellation))
                {
                    _localPlayCancellation = null;
                }

                if (!_isClosing)
                {
                    if (_localPlayWindow == null)
                    {
                        RestoreEditorViewport();
                    }

                    UpdatePlayControls();
                }
            }
        }

        private void StopLocalPlay()
        {
            _localPlayCancellation?.Cancel();

            if (_localPlayWindow != null)
            {
                _localPlayWindow.Close();
                return;
            }

            if (!_isClosing &&
                _localPlayCancellation == null)
            {
                RestoreEditorViewport();
                UpdatePlayControls();
            }
        }

        private void RestoreEditorViewport()
        {
            LocalPlayPausedPanel.IsVisible = false;

            Viewport.ResumeRendering();
        }

        private void ActivateLocalPlay_Click(
            object? sender,
            RoutedEventArgs e)
        {
            if (_localPlayWindow == null)
                return;

            if (_localPlayWindow.WindowState ==
                Avalonia.Controls.WindowState.Minimized)
            {
                _localPlayWindow.WindowState =
                    Avalonia.Controls.WindowState.Normal;
            }

            _localPlayWindow.Activate();
        }

        private void StopLocalPlay_Click(
            object? sender,
            RoutedEventArgs e)
        {
            StopLocalPlay();
        }

        private void UpdatePlayControls()
        {
            if (_isClosing)
                return;

            bool localPlay = IsLocalPlayActive;

            bool active =
                localPlay ||
                Viewport.IsPlaying ||
                Viewport.IsStarting;

            PlayButton.Content = localPlay
                ? "■ Stop"
                : "▶ Local Play";

            NetworkPlayButton.IsEnabled =
                !active &&
                !CharacterPanel.IsActive;

            PlayHint.Text =
                CharacterPanel.IsActive
                    ? "Character Editor · ПКМ — осмотр"
                    : localPlay
                        ? "Local Play is running in a separate window"
                        : "Персонаж появится на Terrain под камерой";

            CameraSpeedSlider.IsEnabled =
                !active &&
                !Viewport.IsObjectDragging &&
                !Viewport.IsActorDragging;

            GridCheck.IsEnabled = !localPlay;

            PlayNavigationHints.IsVisible =
                false;

            InspectionNavigationHints.IsVisible =
                !localPlay &&
                Viewport.IsPlayInspecting &&
                !CharacterPanel.IsActive;

            FreeNavigationHints.IsVisible =
                !active &&
                !CharacterPanel.IsActive;

            AnimStateInfo.IsVisible =
                !localPlay &&
                active &&
                !CharacterPanel.IsActive;

            if (!active || localPlay)
            {
                AnimStateInfo.Text = string.Empty;
            }

            SetLevelCommandsBusy(
                _importCancellation != null);

            PlayButton.IsEnabled =
                localPlay || CanStartLocalPlay();
        }

        private void UpdateLocomotionInfo(
            LocomotionSnapshot snapshot)
        {
            if (IsLocalPlayActive)
                return;

            AnimStateInfo.Text =
                $"AnimState: {snapshot.State}\n" +
                $"{snapshot.Action}\n" +
                $"Кадр: {snapshot.Frame:F1} · " +
                $"{snapshot.Speed:F2} м/с\n" +
                (snapshot.Grounded
                    ? "На земле"
                    : "В воздухе");
        }
    }
}
