using System.Runtime.InteropServices;
using System.Diagnostics;
using CefSharp;
using Runtime.Rendering.Shaders;
using Runtime.Gameplay.Loot;
using Runtime.Gameplay.Player;
using SharpDX.Direct3D;
using SharpDX.Direct3D11;
using SharpDX.DXGI;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Items.Inventory;
using ZoneReborn.World.Characters;
using ZoneReborn.World.Characters.Stats;
using Device = SharpDX.Direct3D11.Device;

namespace Runtime.UI.Inventory
{
    internal sealed class HtmlInventoryRenderer : IDisposable
    {
        private InventoryBrowser _browser = null!;

        private readonly Device _device;
        private readonly AssetPaths _assets;

        private InventoryCharacterPreview? _characterPreview;
        private bool _customizationPreview;

        private CharacterAsset? _failedPreviewAsset;

        private PixelShader _previewPixelShader = null!;

        private Texture2D _texture = null!;
        private ShaderResourceView _textureView = null!;

        private VertexShader _vertexShader = null!;
        private PixelShader _pixelShader = null!;

        private BlendState _blend = null!;
        private DepthStencilState _depth = null!;
        private RasterizerState _rasterizer = null!;
        private SamplerState _sampler = null!;

        private int _viewWidth = InventoryBrowser.Width;
        private int _viewHeight = InventoryBrowser.Height;
        private bool _hasFrame;
        private bool _disposed;

        public HtmlInventoryRenderer(
            Device device,
            AssetPaths assets,
            LocalPlayerProfile profile)
        {
            ArgumentNullException.ThrowIfNull(device);
            ArgumentNullException.ThrowIfNull(assets);
            ArgumentNullException.ThrowIfNull(profile);

            _device = device;
            _assets = assets;

            try
            {
                Initialize(
                    device,
                    assets);

                _browser = new InventoryBrowser(
                    assets,
                    profile);
            }
            catch
            {
                Dispose();

                throw;
            }
        }

        private void Initialize(
            Device device,
            AssetPaths assets)
        {
            var compiler = new ShaderCompiler(assets);

            using var vertex = compiler.Compile(
                "UI/Inventory.hlsl",
                "VSMain",
                "vs_4_0");

            using var pixel = compiler.Compile(
                "UI/Inventory.hlsl",
                "PSMain",
                "ps_4_0");

            _vertexShader = new VertexShader(
                device,
                vertex.Bytecode);

            _pixelShader = new PixelShader(
                device,
                pixel.Bytecode);

            using var previewPixel =
                compiler.Compile(
                    "UI/Inventory.hlsl",
                    "PSPreview",
                    "ps_4_0");

            _previewPixelShader = new PixelShader(
                device,
                previewPixel.Bytecode);

            CreateSurface(_viewWidth, _viewHeight);

            var blend = BlendStateDescription.Default();

            blend.RenderTarget[0].IsBlendEnabled = true;

            blend.RenderTarget[0].SourceBlend =
                BlendOption.One;

            blend.RenderTarget[0].DestinationBlend =
                BlendOption.InverseSourceAlpha;

            blend.RenderTarget[0].BlendOperation =
                BlendOperation.Add;

            blend.RenderTarget[0].SourceAlphaBlend =
                BlendOption.One;

            blend.RenderTarget[0].DestinationAlphaBlend =
                BlendOption.InverseSourceAlpha;

            blend.RenderTarget[0].AlphaBlendOperation =
                BlendOperation.Add;

            blend.RenderTarget[0].RenderTargetWriteMask =
                ColorWriteMaskFlags.All;

            _blend = new BlendState(
                device,
                blend);

            var depth =
                DepthStencilStateDescription.Default();

            depth.IsDepthEnabled = false;
            depth.DepthWriteMask = DepthWriteMask.Zero;
            depth.IsStencilEnabled = false;

            _depth = new DepthStencilState(
                device,
                depth);

            _rasterizer = new RasterizerState(
                device,
                new RasterizerStateDescription
                {
                    FillMode = FillMode.Solid,
                    CullMode = CullMode.None,
                    IsDepthClipEnabled = true
                });

            _sampler = new SamplerState(
                device,
                new SamplerStateDescription
                {
                    Filter = Filter.MinMagMipLinear,

                    AddressU = TextureAddressMode.Clamp,
                    AddressV = TextureAddressMode.Clamp,
                    AddressW = TextureAddressMode.Clamp,

                    ComparisonFunction = Comparison.Never,

                    MaximumAnisotropy = 1,
                    MinimumLod = 0f,
                    MaximumLod = float.MaxValue
                });
        }

        private void CreateSurface(int width, int height)
        {
            _texture = new Texture2D(
                _device,
                new Texture2DDescription
                {
                    Width = width,
                    Height = height,

                    MipLevels = 1,
                    ArraySize = 1,

                    Format = Format.B8G8R8A8_UNorm,

                    SampleDescription =
                        new SampleDescription(1, 0),

                    Usage = ResourceUsage.Dynamic,

                    BindFlags =
                        BindFlags.ShaderResource,

                    CpuAccessFlags =
                        CpuAccessFlags.Write,

                    OptionFlags =
                        ResourceOptionFlags.None
                });

            _textureView = new ShaderResourceView(
                _device,
                _texture);
        }

        private void ResizeSurface(int width, int height)
        {
            if (_viewWidth == width && _viewHeight == height)
                return;

            _hasFrame = false;
            _textureView.Dispose();
            _texture.Dispose();
            CreateSurface(width, height);
            _viewWidth = width;
            _viewHeight = height;
            _browser.Resize(width, height);
        }

        private void Upload(
            DeviceContext context,
            byte[] pixels)
        {
            var mapped = context.MapSubresource(
                _texture,
                0,
                MapMode.WriteDiscard,
                SharpDX.Direct3D11.MapFlags.None);

            try
            {
                int stride =
                    _viewWidth * 4;

                for (int y = 0;
                     y < _viewHeight;
                     y++)
                {
                    Marshal.Copy(
                        pixels,
                        y * stride,
                        IntPtr.Add(
                            mapped.DataPointer,
                            y * mapped.RowPitch),
                        stride);
                }
            }
            finally
            {
                context.UnmapSubresource(
                    _texture,
                    0);
            }

            _hasFrame = true;
        }

        private ShaderResourceView? PrepareCharacterPreview(
            DeviceContext context,
            CharacterAsset? asset,
            bool customization,
            float aspectRatio)
        {
            if (_customizationPreview != customization)
            {
                _characterPreview?.Dispose();
                _characterPreview = null;
                _failedPreviewAsset = null;

                _customizationPreview = customization;
            }

            if (asset == null)
            {
                _characterPreview?.Dispose();
                _characterPreview = null;
                _failedPreviewAsset = null;

                return null;
            }

            if (ReferenceEquals(
                    asset,
                    _failedPreviewAsset))
            {
                return null;
            }

            try
            {
                _characterPreview ??=
                    new InventoryCharacterPreview(
                        _device,
                        _assets,
                        customization);

                var view =
                    _browser.GetPreviewView();

                ShaderResourceView texture =
                    _characterPreview.Render(
                        context,
                        asset,
                        view.Yaw,
                        customization ? view.Zoom : 1f,
                        aspectRatio);

                _failedPreviewAsset = null;

                return texture;
            }
            catch (Exception exception)
            {
                Trace.WriteLine(
                    $"Inventory character preview: {exception}");

                context.ClearState();

                _characterPreview?.Dispose();
                _characterPreview = null;
                _failedPreviewAsset = asset;

                return null;
            }
        }

        public void Render(
            DeviceContext context,
            RenderTargetView target,
            int screenWidth,
            int screenHeight,
            PlayerInventory inventory,
            string playerName,
            float maxWeight,
            Func<
                PlayerInventory,
                InventoryCommand,
                Task<InventoryCommandResult>> execute,
            CharacterAsset? characterAsset,
            InventoryUsageView usage,
            PlayerStatsSnapshot? stats = null,
            LootNode? lootContainer = null)
        {
            if (_disposed ||
                screenWidth < 1 ||
                screenHeight < 1)
            {
                return;
            }

            // The standalone grid uses physical pixels. The HUD and equipment screen
            // keep their existing reference canvas and character preview coordinates.
            bool standalone = usage.Open && !usage.EquipmentOpen;
            ResizeSurface(standalone ? screenWidth : InventoryBrowser.Width,
                standalone ? screenHeight : InventoryBrowser.Height);

            _browser.PublishUsage(usage);

            _browser.ProcessCommands(
                inventory,
                execute);

            _browser.Publish(
                inventory,
                playerName,
                maxWeight);

            _browser.PublishLoot(
                inventory,
                usage.Open ? lootContainer : null);

            if (usage.EquipmentOpen)
            {
                _browser.PublishStats(stats);
            }

            byte[]? pixels =
                _browser.TakeFrame(_viewWidth, _viewHeight);

            if (pixels != null)
            {
                try
                {
                    Upload(context, pixels);
                }
                finally
                {
                    _browser.ReleaseFrame(pixels);
                }
            }

            if (!_hasFrame)
            {
                return;
            }

            var bounds = GetBounds(
                screenWidth,
                screenHeight,
                usage.Open);

            float scaleX = bounds.Width / (float)_viewWidth;
            float scaleY = bounds.Height / (float)_viewHeight;

            bool customization =
                usage.EquipmentOpen &&
                _browser.IsCustomizationPreview;

            var previewBounds =
                InventoryCharacterPreview.GetUiBounds(
                    customization);

            float previewAspectRatio =
                previewBounds.Width * scaleX /
                (previewBounds.Height * scaleY);

            ShaderResourceView? preview =
                PrepareCharacterPreview(
                    context,
                    characterAsset,
                    customization,
                    previewAspectRatio);

            _browser.SetPreviewAvailable(
                preview != null);

            context.ClearState();

            try
            {
                context.OutputMerger.SetRenderTargets(
                    null,
                    target);

                context.OutputMerger.SetBlendState(
                    _blend);

                context.OutputMerger.SetDepthStencilState(
                    _depth);

                context.Rasterizer.State =
                    _rasterizer;

                context.InputAssembler.InputLayout =
                    null;

                context.InputAssembler.PrimitiveTopology =
                    PrimitiveTopology.TriangleList;

                context.VertexShader.Set(
                    _vertexShader);

                context.PixelShader.SetSampler(
                    0,
                    _sampler);

                if (preview != null)
                {
                    const float previewOverscan = 2f;

                    float paddingX = Math.Max(
                        2f,
                        previewOverscan * scaleX);

                    float paddingY = Math.Max(
                        2f,
                        previewOverscan * scaleY);

                    float left = MathF.Floor(
                        bounds.X +
                        previewBounds.X * scaleX -
                        paddingX);

                    float top = MathF.Floor(
                        bounds.Y +
                        previewBounds.Y * scaleY -
                        paddingY);

                    float right = MathF.Ceiling(
                        bounds.X +
                        (previewBounds.X + previewBounds.Width) *
                        scaleX +
                        paddingX);

                    float bottom = MathF.Ceiling(
                        bounds.Y +
                        (previewBounds.Y + previewBounds.Height) *
                        scaleY +
                        paddingY);

                    context.Rasterizer.SetViewport(
                        left,
                        top,
                        right - left,
                        bottom - top);

                    context.PixelShader.Set(
                        _previewPixelShader);

                    context.PixelShader.SetShaderResource(
                        0,
                        preview);

                    context.Draw(3, 0);

                    context.PixelShader.SetShaderResource(
                        0,
                        null);
                }

                context.Rasterizer.SetViewport(
                    bounds.X,
                    bounds.Y,
                    bounds.Width,
                    bounds.Height);

                context.PixelShader.Set(
                    _pixelShader);

                context.PixelShader.SetShaderResource(
                    0,
                    _textureView);

                context.Draw(
                    3,
                    0);
            }
            finally
            {
                context.ClearState();
            }
        }

        private static (int X, int Y, int Width, int Height) GetBounds(
            int screenWidth,
            int screenHeight,
            bool inventoryOpen)
        {
            if (inventoryOpen)
            {
                return (0, 0, screenWidth, screenHeight);
            }

            float scale = Math.Min(
                screenWidth /
                (float)InventoryBrowser.Width,

                screenHeight /
                (float)InventoryBrowser.Height);

            int width = Math.Max(
                1,
                (int)(InventoryBrowser.Width * scale));

            int height = Math.Max(
                1,
                (int)(InventoryBrowser.Height * scale));

            return (
                (screenWidth - width) / 2,
                (screenHeight - height) / 2,
                width,
                height);
        }

        public void SendMouse(
            uint message,
            int x,
            int y,
            int screenWidth,
            int screenHeight,
            int wheelDelta,
            int buttons)
        {
            if (_disposed ||
                screenWidth < 1 ||
                screenHeight < 1)
            {
                return;
            }

            var bounds = GetBounds(
                screenWidth,
                screenHeight,
                inventoryOpen: true);

            int localX = (int)Math.Floor(
                (x - bounds.X) *
                (double)_viewWidth /
                bounds.Width);

            int localY = (int)Math.Floor(
                (y - bounds.Y) *
                (double)_viewHeight /
                bounds.Height);

            bool outside =
                localX < 0 ||
                localY < 0 ||
                localX >= _viewWidth ||
                localY >= _viewHeight;

            CefEventFlags flags =
                CefEventFlags.None;

            if ((buttons & 0x0001) != 0)
            {
                flags |=
                    CefEventFlags.LeftMouseButton;
            }

            if ((buttons & 0x0002) != 0)
            {
                flags |=
                    CefEventFlags.RightMouseButton;
            }

            if ((buttons & 0x0004) != 0)
            {
                flags |=
                    CefEventFlags.ShiftDown;
            }

            if ((buttons & 0x0008) != 0)
            {
                flags |=
                    CefEventFlags.ControlDown;
            }

            switch (message)
            {
                case 0x0200:
                    _browser.MouseMove(
                        localX,
                        localY,
                        outside,
                        flags);

                    break;

                case 0x0201:
                case 0x0202:
                case 0x0204:
                case 0x0205:
                    if (!outside ||
                        message is 0x0202 or 0x0205)
                    {
                        _browser.MouseClick(
                            localX,
                            localY,
                            message is 0x0204 or 0x0205,
                            message is 0x0202 or 0x0205,
                            flags);
                    }

                    break;

                case 0x020A:
                    if (!outside)
                    {
                        _browser.MouseWheel(
                            localX,
                            localY,
                            wheelDelta,
                            flags);
                    }

                    break;
            }
        }

        public void RotateDraggedItem() => _browser.RotateDraggedItem();

        public void CancelInteraction()
        {
            _browser.CancelInteraction();
        }

        public bool TakeCloseRequest()
        {
            return _browser.TakeCloseRequest();
        }

        public void CloseWindow()
        {
            if (_disposed)
            {
                return;
            }

            _browser.ResetCustomizationPreview();
            _browser.SetCommandInputEnabled(false);
            _browser.CancelInteraction();
            _browser.SetPreviewAvailable(false);
            _characterPreview?.Dispose();
            _characterPreview = null;
            _failedPreviewAsset = null;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            _characterPreview?.Dispose();
            _characterPreview = null;

            _failedPreviewAsset = null;

            _previewPixelShader?.Dispose();

            _browser?.Dispose();

            _sampler?.Dispose();
            _rasterizer?.Dispose();
            _depth?.Dispose();
            _blend?.Dispose();

            _pixelShader?.Dispose();
            _vertexShader?.Dispose();

            _textureView?.Dispose();
            _texture?.Dispose();
        }
    }
}
