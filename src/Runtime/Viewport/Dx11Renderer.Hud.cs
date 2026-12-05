using Runtime.UI.Hud;
using Runtime.Gameplay.Loot;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Characters.Stats;

namespace Runtime.Viewport
{
    public sealed partial class Dx11Renderer
    {
        private HtmlHudRenderer? _hud;

        private PlayerStatsSnapshot? _hudSnapshot;

        private string _hudPlayerName = string.Empty;

        private LootInteractionView? _hudInteraction;

        internal void SetInteractionSnapshot(
            LootInteractionView? interaction)
        {
            _hudInteraction = interaction;
        }

        public void SetHudSnapshot(
            PlayerStatsSnapshot? snapshot,
            string playerName)
        {
            if (snapshot == null &&
                _hudSnapshot != null)
            {
                DisposeHud();
            }

            _hudSnapshot = snapshot;
            _hudPlayerName = playerName;
        }

        private void RenderHud(
            FreeCamera camera)
        {
            if (_hudSnapshot is not { } snapshot ||
                _backBufferTarget == null)
            {
                return;
            }

            _hud ??= new HtmlHudRenderer(
                _device,
                AssetPaths.FromApplication());

            _hud.Render(
                _context,
                _backBufferTarget,
                _width,
                _height,
                snapshot,
                _hudPlayerName,
                camera.Yaw,
                _hudInteraction);
        }

        private void DisposeHud()
        {
            _hud?.Dispose();

            _hud = null;
            _hudSnapshot = null;
        }
    }
}
