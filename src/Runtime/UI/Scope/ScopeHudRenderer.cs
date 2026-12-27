using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using Runtime.Rendering.Shaders;
using Runtime.Viewport.Scene;
using SharpDX.Direct3D;
using SharpDX.Direct3D11;
using SharpDX.DXGI;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Textures.Dds;
using Buffer = SharpDX.Direct3D11.Buffer;
using Device = SharpDX.Direct3D11.Device;

namespace Runtime.UI.Scope
{
    internal sealed class ScopeHudRenderer : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct ScopeConstants
        {
            public Vector4 Screen;
            public Vector4 Settings;
            public Vector4 ReticleColor;
        }

        private readonly Device _device;
        private readonly AssetPaths _assets;

        private readonly Dictionary<string, ShaderResourceView> _textures =
            new(StringComparer.OrdinalIgnoreCase);

        private readonly HashSet<string> _failedTextures =
            new(StringComparer.OrdinalIgnoreCase);

        private VertexShader _vertexShader = null!;
        private PixelShader _pixelShader = null!;
        private Buffer _constants = null!;

        private BlendState _blend = null!;
        private DepthStencilState _depth = null!;
        private RasterizerState _rasterizer = null!;
        private SamplerState _sampler = null!;

        private bool _disposed;

        public ScopeHudRenderer(
            Device device,
            AssetPaths assets)
        {
            _device = device;
            _assets = assets;

            try
            {
                Initialize();
            }
            catch
            {
                Dispose();

                throw;
            }
        }

        private void Initialize()
        {
            var compiler =
                new ShaderCompiler(_assets);

            using var vertex = compiler.Compile(
                "UI/Scope.hlsl",
                "VSMain",
                "vs_4_0");

            using var pixel = compiler.Compile(
                "UI/Scope.hlsl",
                "PSMain",
                "ps_4_0");

            _vertexShader = new VertexShader(
                _device,
                vertex.Bytecode);

            _pixelShader = new PixelShader(
                _device,
                pixel.Bytecode);

            _constants = new Buffer(
                _device,
                Marshal.SizeOf<ScopeConstants>(),
                ResourceUsage.Default,
                BindFlags.ConstantBuffer,
                CpuAccessFlags.None,
                ResourceOptionFlags.None,
                0);

            var blend =
                BlendStateDescription.Default();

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
                _device,
                blend);

            var depth =
                DepthStencilStateDescription.Default();

            depth.IsDepthEnabled = false;
            depth.DepthWriteMask = DepthWriteMask.Zero;
            depth.IsStencilEnabled = false;

            _depth = new DepthStencilState(
                _device,
                depth);

            _rasterizer = new RasterizerState(
                _device,
                new RasterizerStateDescription
                {
                    FillMode = FillMode.Solid,
                    CullMode = CullMode.None,
                    IsDepthClipEnabled = true
                });

            _sampler = new SamplerState(
                _device,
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

        public bool TryPrepare(
            DeviceContext context,
            ScopeProfile profile)
        {
            if (_disposed)
            {
                return false;
            }

            if (_textures.ContainsKey(profile.Texture))
            {
                return true;
            }

            if (_failedTextures.Contains(profile.Texture))
            {
                return false;
            }

            try
            {
                ShaderResourceView texture =
                    LoadTexture(
                        context,
                        profile.Texture);

                _textures.Add(
                    profile.Texture,
                    texture);

                return true;
            }
            catch (Exception exception)
            {
                _failedTextures.Add(profile.Texture);

                Trace.TraceWarning(
                    $"Scope texture {profile.Texture}: " +
                    exception.Message);

                return false;
            }
        }

        private ShaderResourceView LoadTexture(
            DeviceContext context,
            string relativePath)
        {
            string path = AssetPathResolver.Resolve(
                _assets.Root,
                relativePath);

            DdsImage image =
                DdsReader.Read(path);

            byte[] pixels =
                SceneTextureMips.DecodeTopLevel(image)
                    .ToArray();

            PrepareReticleMask(
                pixels,
                image.Width,
                image.Height);

            using var texture = new Texture2D(
                _device,
                new Texture2DDescription
                {
                    Width = image.Width,
                    Height = image.Height,
                    MipLevels = 1,
                    ArraySize = 1,
                    Format = Format.R8G8B8A8_UNorm,
                    SampleDescription =
                        new SampleDescription(1, 0),
                    Usage = ResourceUsage.Dynamic,
                    BindFlags = BindFlags.ShaderResource,
                    CpuAccessFlags = CpuAccessFlags.Write,
                    OptionFlags = ResourceOptionFlags.None
                });

            var mapped = context.MapSubresource(
                texture,
                0,
                MapMode.WriteDiscard,
                SharpDX.Direct3D11.MapFlags.None);

            try
            {
                int stride =
                    image.Width * 4;

                for (int y = 0; y < image.Height; y++)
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
                    texture,
                    0);
            }

            return new ShaderResourceView(
                _device,
                texture);
        }

        private static void PrepareReticleMask(
            byte[] pixels,
            int width,
            int height)
        {
            byte minAlpha = 255;
            byte maxAlpha = 0;

            for (int i = 3; i < pixels.Length; i += 4)
            {
                minAlpha = Math.Min(
                    minAlpha,
                    pixels[i]);

                maxAlpha = Math.Max(
                    maxAlpha,
                    pixels[i]);
            }

            bool hasAlpha =
                minAlpha != maxAlpha;

            int[] corners =
            [
                0,
                (width - 1) * 4,
                (height - 1) * width * 4,
                (width * height - 1) * 4
            ];

            float background =
                corners.Average(index =>
                    (pixels[index] +
                     pixels[index + 1] +
                     pixels[index + 2]) / 3f);

            bool invert =
                background > 127f;

            for (int i = 0; i < pixels.Length; i += 4)
            {
                if (!hasAlpha)
                {
                    float brightness =
                        pixels[i] * 0.2126f +
                        pixels[i + 1] * 0.7152f +
                        pixels[i + 2] * 0.0722f;

                    if (invert)
                    {
                        brightness =
                            255f - brightness;
                    }

                    pixels[i + 3] =
                        (byte)Math.Clamp(
                            brightness,
                            0f,
                            255f);
                }

                pixels[i] = 255;
                pixels[i + 1] = 255;
                pixels[i + 2] = 255;
            }
        }

        public void Render(
            DeviceContext context,
            RenderTargetView target,
            int width,
            int height,
            ScopeProfile profile,
            float opacity)
        {
            if (_disposed ||
                width <= 0 ||
                height <= 0 ||
                opacity <= 0.01f ||
                !_textures.TryGetValue(
                    profile.Texture,
                    out ShaderResourceView? texture))
            {
                return;
            }

            float screenSize =
                Math.Min(width, height);

            float lensRadius =
                screenSize * Math.Clamp(
                    0.43f *
                    profile.Radius / 0.0153f,
                    0.32f,
                    0.48f);

            float reticleSize =
                profile.UseScreenScope
                    ? lensRadius * 2f *
                      Math.Clamp(
                          60f / profile.ReticleScale,
                          0.4f,
                          1.2f)
                    : screenSize * 0.10f *
                      Math.Clamp(
                          270f / profile.ReticleScale,
                          0.5f,
                          1.8f);

            var constants = new ScopeConstants
            {
                Screen = new Vector4(
                    width,
                    height,
                    0f,
                    0f),

                Settings = new Vector4(
                    lensRadius,
                    reticleSize,
                    Math.Clamp(opacity, 0f, 1f),
                    profile.UseScreenScope ? 1f : 0f),

                ReticleColor = new Vector4(
                    profile.Color[0],
                    profile.Color[1],
                    profile.Color[2],
                    profile.Color[3])
            };

            context.ClearState();

            try
            {
                context.UpdateSubresource(
                    ref constants,
                    _constants);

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
                    0,
                    0,
                    width,
                    height);

                context.InputAssembler.InputLayout =
                    null;

                context.InputAssembler.PrimitiveTopology =
                    PrimitiveTopology.TriangleList;

                context.VertexShader.Set(
                    _vertexShader);

                context.PixelShader.Set(
                    _pixelShader);

                context.PixelShader.SetConstantBuffer(
                    0,
                    _constants);

                context.PixelShader.SetShaderResource(
                    0,
                    texture);

                context.PixelShader.SetSampler(
                    0,
                    _sampler);

                context.Draw(3, 0);
                Runtime.Viewport.FrameProfiler.Frame.Count(1);
            }
            finally
            {
                context.ClearState();
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            foreach (ShaderResourceView texture in
                     _textures.Values)
            {
                texture.Dispose();
            }

            _textures.Clear();
            _failedTextures.Clear();

            _sampler?.Dispose();
            _rasterizer?.Dispose();
            _depth?.Dispose();
            _blend?.Dispose();
            _constants?.Dispose();

            _pixelShader?.Dispose();
            _vertexShader?.Dispose();
        }
    }
}
