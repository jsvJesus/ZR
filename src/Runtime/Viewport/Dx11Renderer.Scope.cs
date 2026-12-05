using System.Diagnostics;
using Runtime.UI.Scope;
using ZoneReborn.World.Assets;

namespace Runtime.Viewport
{
    public sealed partial class Dx11Renderer
    {
        private ScopeHudRenderer? _scopeHud;

        private ScopeProfile? _activeScopeProfile;

        private float _scopeViewWeight;

        private bool _scopeRendererFailed;

        private bool HideFirstPersonForScope =>
            _activeScopeProfile?.UseScreenScope == true &&
            _scopeViewWeight >= 0.95f;

        internal bool SetScopeView(
            ScopeProfile? profile,
            float weight)
        {
            _activeScopeProfile = null;
            _scopeViewWeight = 0f;

            if (profile == null ||
                !float.IsFinite(weight) ||
                weight <= 0.01f ||
                _scopeRendererFailed)
            {
                return false;
            }

            try
            {
                _scopeHud ??=
                    new ScopeHudRenderer(
                        _device,
                        AssetPaths.FromApplication());

                if (!_scopeHud.TryPrepare(
                        _context,
                        profile))
                {
                    return false;
                }

                _activeScopeProfile = profile;

                _scopeViewWeight = Math.Clamp(
                    weight,
                    0f,
                    1f);

                return true;
            }
            catch (Exception exception)
            {
                _scopeRendererFailed = true;

                Trace.TraceWarning(
                    $"Scope renderer: {exception.Message}");

                return false;
            }
        }

        private void RenderScope()
        {
            if (_scopeHud == null ||
                _activeScopeProfile == null ||
                _backBufferTarget == null)
            {
                return;
            }

            _scopeHud.Render(
                _context,
                _backBufferTarget,
                _width,
                _height,
                _activeScopeProfile,
                _scopeViewWeight);
        }

        private void DisposeScope()
        {
            _scopeHud?.Dispose();

            _scopeHud = null;
            _activeScopeProfile = null;
            _scopeViewWeight = 0f;
            _scopeRendererFailed = false;
        }
    }
}
