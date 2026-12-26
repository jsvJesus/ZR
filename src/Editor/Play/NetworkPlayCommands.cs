using Avalonia.Interactivity;
using Runtime.UI.Networking;

namespace Editor
{
    public sealed partial class MainWindow
    {
        private NetworkSessionWindow? _networkPlayWindow;

        private void NetworkPlay_Click(
            object? sender,
            RoutedEventArgs e)
        {
            if (_isClosing ||
                IsLocalPlayActive ||
                CharacterPanel.IsActive ||
                Viewport.IsPlaying ||
                Viewport.IsStarting)
            {
                return;
            }

            if (_networkPlayWindow != null)
            {
                _networkPlayWindow.Activate();
                return;
            }

            var window = new NetworkSessionWindow();

            _networkPlayWindow = window;

            window.Closed += (_, _) =>
            {
                _networkPlayWindow = null;

                if (!_isClosing)
                {
                    UpdatePlayControls();
                }
            };

            window.Show(this);

            UpdatePlayControls();

            StatusText.Text =
                "Network Play: изолированное сетевое лобби.";
        }
    }
}
