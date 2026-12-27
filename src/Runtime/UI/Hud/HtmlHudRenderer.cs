using System.Runtime.InteropServices;
using Runtime.Rendering.Shaders;
using Runtime.Gameplay.Loot;
using SharpDX.Direct3D;
using SharpDX.Direct3D11;
using SharpDX.DXGI;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Characters.Stats;
using Device = SharpDX.Direct3D11.Device;

namespace Runtime.UI.Hud
{
    internal sealed class HtmlHudRenderer : IDisposable
    {
        private HudBrowser _browser = null!;

        private Texture2D _texture = null!;
        private ShaderResourceView _textureView = null!;

        private VertexShader _vertexShader = null!;
        private PixelShader _pixelShader = null!;
        private PixelShader _effectsPixelShader = null!;
        private PixelShader _compassPixelShader = null!;
        private PixelShader? _interactionPixelShader;

        private BlendState _blend = null!;
        private DepthStencilState _depth = null!;
        private RasterizerState _rasterizer = null!;
        private SamplerState _sampler = null!;

        private bool _hasFrame;
        private bool _disposed;

        public HtmlHudRenderer(
            Device device,
            AssetPaths assets)
        {
            try
            {
                Initialize(device, assets);

                _browser = new HudBrowser(
                    Path.Combine(
                        assets.Root,
                        "ui",
                        "hud",
                        "index.html"));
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
                "UI/Hud.hlsl",
                "VSMain",
                "vs_4_0");

            using var pixel = compiler.Compile(
                "UI/Hud.hlsl",
                "PSMain",
                "ps_4_0");

            _vertexShader = new VertexShader(
                device,
                vertex.Bytecode);

            _pixelShader = new PixelShader(
                device,
                pixel.Bytecode);

            using var effectsPixel = compiler.Compile(
                "UI/Hud.hlsl",
                "PSEffects",
                "ps_4_0");

            _effectsPixelShader = new PixelShader(
                device,
                effectsPixel.Bytecode);

            using var compassPixel = compiler.Compile(
                "UI/Hud.hlsl",
                "PSCompass",
                "ps_4_0");

            _compassPixelShader = new PixelShader(
                device,
                compassPixel.Bytecode);

            using var interactionPixel = compiler.Compile(
                "UI/Hud.hlsl",
                "PSInteraction",
                "ps_4_0");

            _interactionPixelShader = new PixelShader(
                device,
                interactionPixel.Bytecode);

            _texture = new Texture2D(
                device,
                new Texture2DDescription
                {
                    Width = HudBrowser.Width,
                    Height = HudBrowser.Height,
                    MipLevels = 1,
                    ArraySize = 1,
                    Format = Format.B8G8R8A8_UNorm,
                    SampleDescription = new SampleDescription(1, 0),
                    Usage = ResourceUsage.Dynamic,
                    BindFlags = BindFlags.ShaderResource,
                    CpuAccessFlags = CpuAccessFlags.Write,
                    OptionFlags = ResourceOptionFlags.None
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

            var depth = DepthStencilStateDescription.Default();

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

        private void UploadFrame(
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
                int stride = HudBrowser.Width * 4;

                for (int y = 0; y < HudBrowser.Height; y++)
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
            PlayerStatsSnapshot snapshot,
            string playerName,
            float cameraYaw,
            LootInteractionView? interaction)
        {
            if (_disposed ||
                screenWidth <= 24 ||
                screenHeight <= 24)
            {
                return;
            }

            _browser.Publish(
                snapshot,
                playerName,
                cameraYaw,
                interaction);

            byte[]? pixels = _browser.TakeFrame();

            if (pixels != null)
            {
                UploadFrame(
                    context,
                    pixels);
            }

            if (!_hasFrame)
            {
                return;
            }

            float scale = Math.Min(
                1f,
                Math.Min(
                    (screenWidth - 6f) / HudBrowser.Width,
                    (screenHeight - 6f) / HudBrowser.Height));

            int mainWidth = Math.Max(
                1,
                (int)(400f * scale));

            int regionHeight = Math.Max(
                1,
                (int)(64f * scale));

            int effectsWidth = Math.Max(
                1,
                (int)(192f * scale));

            int compassWidth = Math.Max(
                1,
                (int)(450f * scale));

            int compassHeight = Math.Max(
                1,
                (int)(96f * scale));

            int effectsX = Math.Max(
                3,
                (int)(screenWidth * 0.675f));

            effectsX = Math.Min(
                effectsX,
                screenWidth - effectsWidth - 3);

            int effectsY = Math.Max(
                0,
                (int)(screenHeight * 0.001f));

            if (effectsX < mainWidth + 3)
            {
                effectsX = 3;
                effectsY = regionHeight + 3;
            }

            int compassX = (screenWidth - compassWidth) / 2;
            int compassY = 3;

            if (compassX < mainWidth + 3)
            {
                compassY = Math.Max(
                    compassY,
                    regionHeight + 6);
            }

            if (compassX < effectsX + effectsWidth &&
                compassX + compassWidth > effectsX)
            {
                compassY = Math.Max(
                    compassY,
                    effectsY + regionHeight + 3);
            }

            compassY = Math.Clamp(
                compassY,
                0,
                screenHeight - compassHeight);

            context.ClearState();

            try
            {
                context.OutputMerger.SetRenderTargets(
                    null,
                    target);

                context.OutputMerger.SetBlendState(_blend);
                context.OutputMerger.SetDepthStencilState(_depth);

                context.Rasterizer.State = _rasterizer;

                context.InputAssembler.InputLayout = null;

                context.InputAssembler.PrimitiveTopology =
                    PrimitiveTopology.TriangleList;

                context.VertexShader.Set(_vertexShader);

                context.PixelShader.SetShaderResource(
                    0,
                    _textureView);

                context.PixelShader.SetSampler(
                    0,
                    _sampler);

                DrawRegion(
                    context,
                    _pixelShader,
                    3,
                    3,
                    mainWidth,
                    regionHeight);

                DrawRegion(
                    context,
                    _effectsPixelShader,
                    effectsX,
                    effectsY,
                    effectsWidth,
                    regionHeight);

                DrawRegion(
                    context,
                    _compassPixelShader,
                    compassX,
                    compassY,
                    compassWidth,
                    compassHeight);

                if (_interactionPixelShader != null)
                {
                    int interactionWidth = Math.Max(
                        1,
                        (int)(450f * scale));

                    int interactionHeight = Math.Max(
                        1,
                        (int)(64f * scale));

                    int interactionX =
                        (screenWidth - interactionWidth) / 2;

                    int interactionY = Math.Clamp(
                        screenHeight / 2 + (int)(28f * scale),
                        0,
                        screenHeight - interactionHeight);

                    DrawRegion(
                        context,
                        _interactionPixelShader,
                        interactionX,
                        interactionY,
                        interactionWidth,
                        interactionHeight);
                }
            }
            finally
            {
                context.ClearState();
            }
        }

        private static void DrawRegion(
            DeviceContext context,
            PixelShader shader,
            int x,
            int y,
            int width,
            int height)
        {
            context.Rasterizer.SetViewport(
                x,
                y,
                width,
                height);

            context.PixelShader.Set(shader);

            context.Draw(3, 0);
            Runtime.Viewport.FrameProfiler.Frame.Count(1);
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

            _compassPixelShader?.Dispose();
            _effectsPixelShader?.Dispose();
            _pixelShader?.Dispose();
            _vertexShader?.Dispose();
            _interactionPixelShader?.Dispose();

            _textureView?.Dispose();
            _texture?.Dispose();
        }
    }
}
