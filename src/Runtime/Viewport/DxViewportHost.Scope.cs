using Runtime.UI.Scope;
using ZoneReborn.World.Characters.Locomotion;

namespace Runtime.Viewport
{
    public sealed partial class DxViewportHost
    {
        private ScopeCatalog? _scopeCatalog;

        private string? _scopeCatalogRoot;

        private Guid? _scopeWeaponId;

        private string _scopeType = string.Empty;

        private int _scopeZoomIndex;

        private float _scopeWorldZoom = 1f;

        private ScopeProfile? ResolveScopeProfile()
        {
            if (_assets == null ||
                _inventory == null ||
                _activeInventoryWeaponId is not Guid weaponId)
            {
                ResetScopeSelection();

                return null;
            }

            if (_scopeCatalog == null ||
                !string.Equals(
                    _scopeCatalogRoot,
                    _assets.Root,
                    StringComparison.OrdinalIgnoreCase))
            {
                _scopeCatalog =
                    new ScopeCatalog(_assets);

                _scopeCatalogRoot =
                    _assets.Root;

                ResetScopeSelection();
            }

            string scopeType =
                ActiveWeaponStats?.ScopeType ??
                string.Empty;

            ScopeProfile? profile =
                _scopeCatalog.Find(scopeType);

            if (profile == null)
            {
                ResetScopeSelection();

                return null;
            }

            if (_scopeWeaponId != weaponId ||
                _scopeType != scopeType)
            {
                _scopeWeaponId = weaponId;
                _scopeType = scopeType;
                _scopeZoomIndex = 0;
                _scopeWorldZoom = profile.Zoom[0];
            }

            return profile;
        }

        private void ResetScopeSelection()
        {
            _scopeWeaponId = null;
            _scopeType = string.Empty;
            _scopeZoomIndex = 0;
            _scopeWorldZoom = 1f;
        }

        private bool CanUseScope()
        {
            return IsPlaying &&
                   !IsStarting &&
                   !HasInteractiveWidgets &&
                   !IsCharacterEditing &&
                   !IsPlayInspecting &&
                   !IsWeaponReloading &&
                   !IsUsingItem &&
                   !IsEquipmentChanging &&
                   _playerStats?.IsAlive == true &&
                   _player?.Weapon.State ==
                       CharacterWeaponState.Held &&
                   _orbit != null;
        }

        private bool TryChangeScopeZoom(int wheelDelta)
        {
            if (!CanUseScope() ||
                _player?.IsAiming != true ||
                wheelDelta == 0)
            {
                return false;
            }

            ScopeProfile? profile =
                ResolveScopeProfile();

            if (profile == null)
            {
                return false;
            }

            int steps =
                Math.Sign(wheelDelta) *
                Math.Max(
                    1,
                    Math.Abs(wheelDelta) / 120);

            _scopeZoomIndex = Math.Clamp(
                _scopeZoomIndex + steps,
                0,
                profile.Zoom.Length - 1);

            return true;
        }

        private void UpdateScopeZoom(float deltaTime)
        {
            ScopeProfile? profile =
                ResolveScopeProfile();

            if (profile == null)
            {
                return;
            }

            float target =
                profile.Zoom[_scopeZoomIndex];

            float blend =
                1f - MathF.Exp(
                    -12f * Math.Clamp(deltaTime, 0f, 0.1f));

            _scopeWorldZoom +=
                (target - _scopeWorldZoom) * blend;
        }

        private float UpdateScopeCamera(float baseFov)
        {
            if (_renderer == null)
            {
                return baseFov;
            }

            if (!CanUseScope() || _orbit == null)
            {
                _renderer.SetScopeView(null, 0f);

                return baseFov;
            }

            ScopeProfile? profile =
                ResolveScopeProfile();

            if (profile == null)
            {
                _renderer.SetScopeView(null, 0f);

                return baseFov;
            }

            float aimWeight = Math.Clamp(
                _orbit.AimBlend *
                _orbit.FirstPersonBlend,
                0f,
                1f);

            float start = profile.UseScreenScope
                ? 0.75f
                : 0.90f;

            float end = 0.99f;

            float weight = Math.Clamp(
                (aimWeight - start) /
                (end - start),
                0f,
                1f);

            weight =
                weight * weight *
                (3f - 2f * weight);

            if (weight <= 0.01f ||
                !_renderer.SetScopeView(
                    profile,
                    weight))
            {
                _renderer.SetScopeView(null, 0f);

                return baseFov;
            }

            float zoom =
                1f +
                (_scopeWorldZoom - 1f) *
                weight;

            return 2f * MathF.Atan(
                MathF.Tan(baseFov * 0.5f) /
                Math.Max(1f, zoom));
        }
    }
}
