using System.Diagnostics;
using System.Numerics;
using Runtime.Viewport.Characters;
using SharpDX.Direct3D11;
using SharpDX.DXGI;
using SharpDX.Mathematics.Interop;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Characters;
using Device = SharpDX.Direct3D11.Device;

namespace Runtime.UI.Inventory
{
    internal sealed class InventoryCharacterPreview : IDisposable
    {
        public const int UiX = 550;
        public const int UiY = 94;

        public const int UiWidth = 200;
        public const int UiHeight = 400;

        public const int CustomizationUiX = 440;
        public const int CustomizationUiY = 87;

        public const int CustomizationUiWidth = 418;
        public const int CustomizationUiHeight = 584;

        private const int RenderScale = 2;

        private readonly int Width;
        private readonly int Height;

        public static (int X, int Y, int Width, int Height)
            GetUiBounds(bool customization)
        {
            return customization
                ? (
                    CustomizationUiX,
                    CustomizationUiY,
                    CustomizationUiWidth,
                    CustomizationUiHeight)
                : (
                    UiX,
                    UiY,
                    UiWidth,
                    UiHeight);
        }

        private const float FieldOfView =
            32f * MathF.PI / 180f;

        private const double FrameInterval =
            1.0 / 30.0;

        private readonly Device _device;
        private readonly AssetPaths _assets;

        private readonly Stopwatch _clock =
            Stopwatch.StartNew();

        private Texture2D _colorTexture = null!;
        private RenderTargetView _colorTarget = null!;
        private ShaderResourceView _colorView = null!;

        private Texture2D _depthTexture = null!;
        private DepthStencilView _depthTarget = null!;

        private CharacterRenderer? _renderer;

        private CharacterAsset? _asset;

        private float _minimumY;
        private float _maximumY;
        private float _radius;

        private float _lastYaw;
        private float _lastZoom = 1f;
        private float _lastAspectRatio;

        private double _lastFrameTime =
            double.NegativeInfinity;

        private bool _dirty = true;
        private bool _disposed;

        public InventoryCharacterPreview(
            Device device,
            AssetPaths assets,
            bool customization = false)
        {
            _device = device;
            _assets = assets;

            var bounds = GetUiBounds(customization);

            Width = bounds.Width * RenderScale;
            Height = bounds.Height * RenderScale;

            try
            {
                CreateTargets();
            }
            catch
            {
                Dispose();

                throw;
            }
        }

        private void CreateTargets()
        {
            _colorTexture = new Texture2D(
                _device,
                new Texture2DDescription
                {
                    Width = Width,
                    Height = Height,

                    ArraySize = 1,
                    MipLevels = 1,

                    Format =
                        Format.R8G8B8A8_UNorm,

                    SampleDescription =
                        new SampleDescription(1, 0),

                    Usage =
                        ResourceUsage.Default,

                    BindFlags =
                        BindFlags.RenderTarget |
                        BindFlags.ShaderResource,

                    CpuAccessFlags =
                        CpuAccessFlags.None,

                    OptionFlags =
                        ResourceOptionFlags.None
                });

            _colorTarget = new RenderTargetView(
                _device,
                _colorTexture);

            _colorView = new ShaderResourceView(
                _device,
                _colorTexture);

            _depthTexture = new Texture2D(
                _device,
                new Texture2DDescription
                {
                    Width = Width,
                    Height = Height,

                    ArraySize = 1,
                    MipLevels = 1,

                    Format =
                        Format.D24_UNorm_S8_UInt,

                    SampleDescription =
                        new SampleDescription(1, 0),

                    Usage =
                        ResourceUsage.Default,

                    BindFlags =
                        BindFlags.DepthStencil,

                    CpuAccessFlags =
                        CpuAccessFlags.None,

                    OptionFlags =
                        ResourceOptionFlags.None
                });

            _depthTarget = new DepthStencilView(
                _device,
                _depthTexture);
        }

        private void SetCharacter(
            DeviceContext context,
            CharacterAsset asset)
        {
            if (ReferenceEquals(_asset, asset) &&
                _renderer != null)
            {
                return;
            }

            var replacement = new CharacterRenderer(
                _device,
                context,
                _assets,
                asset);

            (
                float minimumY,
                float maximumY,
                float radius) bounds;

            try
            {
                replacement.UpdateNpcPose(
                    Vector3.Zero,
                    0f,
                    _clock.Elapsed.TotalSeconds);

                bounds =
                    replacement.GetInventoryPreviewBounds();
            }
            catch
            {
                replacement.Dispose();

                throw;
            }

            context.ClearState();

            _renderer?.Dispose();

            _renderer = replacement;
            _asset = asset;

            _minimumY = bounds.minimumY;
            _maximumY = bounds.maximumY;
            _radius = bounds.radius;

            _dirty = true;
        }

        public ShaderResourceView Render(
            DeviceContext context,
            CharacterAsset asset,
            float yaw,
            float zoom,
            float aspectRatio)
        {
            ObjectDisposedException.ThrowIf(
                _disposed,
                this);

            SetCharacter(
                context,
                asset);

            yaw = float.IsFinite(yaw)
                ? MathF.IEEERemainder(
                    yaw,
                    MathF.Tau)
                : 0f;

            zoom = float.IsFinite(zoom)
                ? Math.Clamp(
                    zoom,
                    0.75f,
                    1.65f)
                : 1f;

            float aspect = float.IsFinite(aspectRatio) && aspectRatio > 0f
                ? aspectRatio
                : Width / (float)Height;

            double now =
                _clock.Elapsed.TotalSeconds;

            bool viewChanged =
                MathF.Abs(yaw - _lastYaw) > 0.0001f ||
                MathF.Abs(zoom - _lastZoom) > 0.0001f ||
                MathF.Abs(aspect - _lastAspectRatio) > 0.0001f;

            if (!_dirty &&
                !viewChanged &&
                now - _lastFrameTime < FrameInterval)
            {
                return _colorView;
            }

            _renderer!.UpdateNpcPose(
                Vector3.Zero,
                yaw,
                now);

            float centerY =
                (_minimumY + _maximumY) * 0.5f;

            float halfHeight =
                (_maximumY - _minimumY) * 0.5f;

            float tangentY =
                MathF.Tan(
                    FieldOfView * 0.5f);

            float tangentX =
                tangentY * aspect;

            float requiredDistance =
                MathF.Max(
                    halfHeight / tangentY,
                    _radius / tangentX);

            float distance =
                _radius +
                requiredDistance * 1.12f / zoom;

            var cameraPosition = new Vector3(
                0f,
                centerY,
                distance);

            var cameraTarget = new Vector3(
                0f,
                centerY,
                0f);

            Matrix4x4 view =
                CreateRelativeView(
                    cameraPosition,
                    cameraTarget);

            Matrix4x4 projection =
                CreateProjection(
                    FieldOfView,
                    aspect,
                    0.05f,
                    MathF.Max(50f, distance + 10f));

            context.ClearState();

            try
            {
                context.OutputMerger.SetRenderTargets(
                    _depthTarget,
                    _colorTarget);

                context.ClearRenderTargetView(
                    _colorTarget,
                    new RawColor4(
                        0f,
                        0f,
                        0f,
                        0f));

                context.ClearDepthStencilView(
                    _depthTarget,
                    DepthStencilClearFlags.Depth |
                    DepthStencilClearFlags.Stencil,
                    1f,
                    0);

                context.Rasterizer.SetViewport(
                    0,
                    0,
                    Width,
                    Height);

                _renderer.RenderInventoryPreview(
                    view * projection,
                    cameraPosition);
            }
            finally
            {
                context.ClearState();
            }

            _lastFrameTime = now;
            _lastYaw = yaw;
            _lastZoom = zoom;
            _lastAspectRatio = aspect;
            _dirty = false;

            return _colorView;
        }

        private static Matrix4x4 CreateRelativeView(
            Vector3 position,
            Vector3 target)
        {
            Vector3 forward =
                Vector3.Normalize(
                    target - position);

            Vector3 right =
                Vector3.Normalize(
                    Vector3.Cross(
                        Vector3.UnitY,
                        forward));

            Vector3 up =
                Vector3.Cross(
                    forward,
                    right);

            return new Matrix4x4
            {
                M11 = right.X,
                M12 = up.X,
                M13 = forward.X,

                M21 = right.Y,
                M22 = up.Y,
                M23 = forward.Y,

                M31 = right.Z,
                M32 = up.Z,
                M33 = forward.Z,

                M44 = 1f
            };
        }

        private static Matrix4x4 CreateProjection(
            float fieldOfView,
            float aspect,
            float nearPlane,
            float farPlane)
        {
            float scaleY =
                1f / MathF.Tan(
                    fieldOfView * 0.5f);

            float scaleX =
                scaleY / aspect;

            float depth =
                farPlane /
                (farPlane - nearPlane);

            return new Matrix4x4
            {
                M11 = scaleX,
                M22 = scaleY,

                M33 = depth,
                M34 = 1f,

                M43 = -nearPlane * depth
            };
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            _renderer?.Dispose();
            _renderer = null;

            _asset = null;

            _depthTarget?.Dispose();
            _depthTexture?.Dispose();

            _colorView?.Dispose();
            _colorTarget?.Dispose();
            _colorTexture?.Dispose();
        }
    }
}
