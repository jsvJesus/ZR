using System.Runtime.InteropServices;
using CefSharp;
using Runtime.Rendering.Shaders;
using SharpDX.Direct3D;
using SharpDX.Direct3D11;
using SharpDX.DXGI;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Items.Inventory;
using Device = SharpDX.Direct3D11.Device;

namespace Runtime.UI.Inventory
{
    internal sealed class HtmlInventoryRenderer : IDisposable
    {
        private InventoryBrowser _browser = null!;

        private Texture2D _texture = null!;
        private ShaderResourceView _textureView = null!;

        private VertexShader _vertexShader = null!;
        private PixelShader _pixelShader = null!;

        private BlendState _blend = null!;
        private DepthStencilState _depth = null!;
        private RasterizerState _rasterizer = null!;
        private SamplerState _sampler = null!;

        private bool _hasFrame;
        private bool _disposed;

        public HtmlInventoryRenderer(
            Device device,
            AssetPaths assets)
        {
            try
            {
                Initialize(device, assets);

                _browser =
                    new InventoryBrowser(assets);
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

            _texture = new Texture2D(
                device,
                new Texture2DDescription
                {
                    Width = InventoryBrowser.Width,
                    Height = InventoryBrowser.Height,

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
                device,
                _texture);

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
                    InventoryBrowser.Width * 4;

                for (int y = 0;
                     y < InventoryBrowser.Height;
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

        public void Render(
            DeviceContext context,
            RenderTargetView target,
            int screenWidth,
            int screenHeight,
            PlayerInventory inventory,
            string playerName,
            float maxWeight,
            Func< PlayerInventory, InventoryCommand, Task<InventoryCommandResult>> execute)
        {
            if (_disposed ||
                screenWidth < 1 ||
                screenHeight < 1)
            {
                return;
            }

            _browser.ProcessCommands( inventory, execute);

            _browser.Publish(
                inventory,
                playerName,
                maxWeight);

            byte[]? pixels =
                _browser.TakeFrame();

            if (pixels != null)
            {
                Upload(context, pixels);
            }

            if (!_hasFrame)
            {
                return;
            }

            var bounds = GetBounds(
                screenWidth,
                screenHeight);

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

                context.Rasterizer.SetViewport(
                    bounds.X,
                    bounds.Y,
                    bounds.Width,
                    bounds.Height);

                context.InputAssembler.InputLayout =
                    null;

                context.InputAssembler.PrimitiveTopology =
                    PrimitiveTopology.TriangleList;

                context.VertexShader.Set(
                    _vertexShader);

                context.PixelShader.Set(
                    _pixelShader);

                context.PixelShader.SetShaderResource(
                    0,
                    _textureView);

                context.PixelShader.SetSampler(
                    0,
                    _sampler);

                context.Draw(3, 0);
            }
            finally
            {
                context.ClearState();
            }
        }

        private static (
            int X,
            int Y,
            int Width,
            int Height) GetBounds(
                int screenWidth,
                int screenHeight)
        {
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
                screenHeight);

            int localX = (int)Math.Floor(
                (x - bounds.X) *
                (double)InventoryBrowser.Width /
                bounds.Width);

            int localY = (int)Math.Floor(
                (y - bounds.Y) *
                (double)InventoryBrowser.Height /
                bounds.Height);

            bool outside =
                localX < 0 ||
                localY < 0 ||
                localX >= InventoryBrowser.Width ||
                localY >= InventoryBrowser.Height;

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

        public void CancelInteraction()
        {
            _browser.CancelInteraction();
        }

        public bool TakeCloseRequest()
        {
            return _browser.TakeCloseRequest();
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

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
