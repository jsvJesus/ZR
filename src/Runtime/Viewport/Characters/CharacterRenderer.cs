using System.Numerics;
using System.Runtime.InteropServices;
using Runtime.Rendering.Shaders;
using Runtime.Viewport.Terrain;
using SharpDX;
using SharpDX.Direct3D;
using SharpDX.Direct3D11;
using SharpDX.DXGI;
using ZoneReborn.World.Assets;
using ZoneReborn.World.Characters;
using ZoneReborn.World.Characters.Locomotion;
using ZoneReborn.World.Textures.Dds;
using Buffer = SharpDX.Direct3D11.Buffer;
using Device = SharpDX.Direct3D11.Device;
using Vector3 = System.Numerics.Vector3;
using Vector4 = System.Numerics.Vector4;

namespace Runtime.Viewport.Characters;

internal sealed partial class CharacterRenderer : IDisposable
{
    private const float HideDistance = 0.85f;
    private const float ShowDistance = 1.65f;
    private const float ViewSwitchThreshold = 0.8f;
    private const float ViewTransitionEpsilon = 0.001f;

    private readonly DeviceContext _context;
    private readonly CharacterPose _pose;
    private readonly CharacterAsset _asset;
    private readonly CharacterLocomotion? _locomotion;

    private Vector3 _npcPosition;
    private float _npcYaw;

    private readonly List<(
        Buffer Vertices,
        Buffer Indices,
        TerrainTexture Texture,
        TerrainTexture DiffuseMask,
        TerrainTexture ColourMask,
        TerrainTexture OpacityMask,
        TerrainTexture Normal,
        TerrainTexture Correction,
        Vector3 Centre)> _meshes = [];

    private readonly Dictionary<string, TerrainTexture> _textures =
        new(StringComparer.OrdinalIgnoreCase);

    private TerrainTexture? _white;
    private VertexShader _vertex = null!;
    private PixelShader _pixel = null!;
    private InputLayout _layout = null!;
    private Buffer _constants = null!;
    private SamplerState _sampler = null!;
    private RasterizerState _rasterizer = null!;
    private RasterizerState _doubleSided = null!;
    private DepthStencilState _depth = null!;
    private DepthStencilState _transparentDepth = null!;
    private BlendState _alpha = null!;

    public Vector3 Position => _locomotion?.Position ?? _npcPosition;
    public float Yaw => _locomotion?.Yaw ?? _npcYaw;

    public CharacterRenderer(
        Device device,
        DeviceContext context,
        AssetPaths assets,
        CharacterAsset asset,
        CharacterLocomotion locomotion,
        CharacterPose? preparedPose = null)
        : this(
            device,
            context,
            assets,
            asset,
            preparedPose ?? locomotion.Animator.Pose,
            locomotion)
    {
    }

    public CharacterRenderer(
        Device device,
        DeviceContext context,
        AssetPaths assets,
        CharacterAsset asset)
        : this(
            device,
            context,
            assets,
            asset,
            new CharacterPose(asset),
            null)
    {
    }

    private CharacterRenderer(
        Device device,
        DeviceContext context,
        AssetPaths assets,
        CharacterAsset asset,
        CharacterPose pose,
        CharacterLocomotion? locomotion)
    {
        _context = context;
        _asset = asset;
        _locomotion = locomotion;
        _pose = pose;

        try
        {
            var compiler = new ShaderCompiler(assets);

            using var vs = compiler.Compile(
                "Characters/Character.hlsl",
                "VSMain",
                "vs_4_0"
            );

            using var ps = compiler.Compile(
                "Characters/Character.hlsl",
                "PSMain",
                "ps_5_0");

            _vertex = new(device, vs.Bytecode);
            _pixel = new(device, ps.Bytecode);

            _layout = new(device, vs.Bytecode,
            [
                new InputElement(
                    "POSITION", 0, Format.R32G32B32_Float, 0, 0
                ),
                new InputElement(
                    "NORMAL", 0, Format.R32G32B32_Float, 12, 0
                ),
                new InputElement(
                    "TEXCOORD", 0, Format.R32G32_Float, 24, 0
                ),
                new InputElement(
                    "TEXCOORD", 1, Format.R32G32_Float, 32, 0
                )
            ]);

            _constants = new(
                device,
                Utilities.SizeOf<Constants>(),
                ResourceUsage.Default,
                BindFlags.ConstantBuffer,
                CpuAccessFlags.None,
                ResourceOptionFlags.None,
                0
            );

            _sampler = new(device, new SamplerStateDescription
            {
                Filter = Filter.Anisotropic,
                AddressU = TextureAddressMode.Wrap,
                AddressV = TextureAddressMode.Wrap,
                AddressW = TextureAddressMode.Wrap,
                MinimumLod = 0,
                MaximumLod = float.MaxValue,
                MaximumAnisotropy = 16,
                ComparisonFunction = Comparison.Never
            });

            _rasterizer = new(device, new RasterizerStateDescription
            {
                FillMode = FillMode.Solid,
                CullMode = CullMode.Back,
                IsDepthClipEnabled = true
            });

            _doubleSided = new(device, new RasterizerStateDescription
            {
                FillMode = FillMode.Solid,
                CullMode = CullMode.None,
                IsDepthClipEnabled = true
            });

            _depth = new(device, DepthStencilStateDescription.Default());

            var transparentDepth = DepthStencilStateDescription.Default();
            transparentDepth.DepthWriteMask = DepthWriteMask.Zero;
            _transparentDepth = new(device, transparentDepth);

            var blend = BlendStateDescription.Default();

            blend.RenderTarget[0].IsBlendEnabled = true;
            blend.RenderTarget[0].SourceBlend = BlendOption.SourceAlpha;
            blend.RenderTarget[0].DestinationBlend =
                BlendOption.InverseSourceAlpha;
            blend.RenderTarget[0].BlendOperation = BlendOperation.Add;
            blend.RenderTarget[0].SourceAlphaBlend = BlendOption.One;
            blend.RenderTarget[0].DestinationAlphaBlend =
                BlendOption.InverseSourceAlpha;
            blend.RenderTarget[0].AlphaBlendOperation = BlendOperation.Add;
            blend.RenderTarget[0].RenderTargetWriteMask =
                ColorWriteMaskFlags.All;

            _alpha = new(device, blend);
            _white = TerrainTexture.Solid(device, 255, 255, 255);

            TerrainTexture Texture(string? path)
            {
                if (path == null)
                {
                    return _white!;
                }

                if (!_textures.TryGetValue(path, out var texture))
                {
                    texture = new TerrainTexture(
                        device,
                        DdsReader.Read(path)
                    );

                    _textures.Add(path, texture);
                }

                return texture;
            }

            for (int i = 0; i < asset.Meshes.Length; i++)
            {
                Buffer? vertices = null;
                Buffer? indices = null;

                try
                {
                    vertices = Buffer.Create(
                        device,
                        BindFlags.VertexBuffer,
                        _pose.Vertices[i]
                    );

                    indices = Buffer.Create(
                        device,
                        BindFlags.IndexBuffer,
                        asset.Meshes[i].Indices
                    );

                    var source = asset.Meshes[i];

                    var centre = _pose.Vertices[i].Length == 0
                        ? Vector3.Zero
                        : _pose.Vertices[i]
                            .Aggregate(
                                Vector3.Zero,
                                (sum, vertex) => sum + vertex.Position
                            ) / _pose.Vertices[i].Length;

                    _meshes.Add((
                        vertices,
                        indices,
                        Texture(source.DiffusePath),
                        Texture(source.Surface.DiffuseMaskPath),
                        Texture(source.Surface.ColourMaskPath),
                        Texture(source.Surface.OpacityMaskPath),
                        Texture(source.Surface.XRay is { BumpPath.Length: > 0 } xray ? xray.BumpPath : source.Surface.NormalPath),
                        Texture(source.Surface.XRay?.CorrectionPath is { Length: > 0 } correction ? correction : null),
                        centre
                    ));
                }
                catch
                {
                    indices?.Dispose();
                    vertices?.Dispose();
                    throw;
                }
            }
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public void UpdateNpcPose(
        Vector3 position,
        float yaw,
        double animationTime)
    {
        if (_locomotion != null)
        {
            return;
        }

        _npcPosition = position;
        _npcYaw = yaw;

        _pose.Update(animationTime);
    }

    public void Render(
        Matrix4x4 relativeViewProjection,
        Vector3 cameraPosition,
        float firstPersonBlend = 0)
    {
        BeginVelocityColorFrame();

        float blend = Math.Clamp(firstPersonBlend, 0f, 1f);

        // FPS meshes are rendered by RenderFirstPerson.
        // Never crossfade full-body clothing between views.
        if (blend >= ViewSwitchThreshold)
        {
            return;
        }

        // Distance fading is reserved for normal TPS.
        // During an intentional camera transition, keep
        // character materials fully opaque.
        float visibility = blend > ViewTransitionEpsilon
            ? 1f
            : CalculateVisibility(cameraPosition);

        RenderMeshes(
            relativeViewProjection,
            cameraPosition,
            visibility,
            firstPerson: false
        );
    }

    internal ZoneReborn.World.Scene.SceneBounds GetItemIconBounds()
    {
        var minimum = new Vector3(float.PositiveInfinity);
        var maximum = new Vector3(float.NegativeInfinity);
        foreach (var mesh in _pose.Vertices)
        foreach (var vertex in mesh)
        {
            minimum = Vector3.Min(minimum, vertex.Position);
            maximum = Vector3.Max(maximum, vertex.Position);
        }

        return new(minimum, maximum);
    }

    internal void RenderItemIcon(Vector3 cameraPosition, Matrix4x4 viewProjection,
        Matrix4x4 modelTransform, float exposure)
    {
        RenderMeshes(Matrix4x4.CreateTranslation(cameraPosition) * viewProjection,
            cameraPosition, 1f, firstPerson: false, preview: true,
            iconTransform: modelTransform, exposure: exposure);
    }

    private void RenderMeshes(
        Matrix4x4 relativeViewProjection,
        Vector3 cameraPosition,
        float visibility,
        bool firstPerson,
        RasterizerState? shadowRasterizer = null,
        bool preview = false,
        Matrix4x4? iconTransform = null,
        float exposure = 1f)
    {
        if (visibility <= 0.001f)
        {
            return;
        }

        bool fading = visibility < 0.999f;

        var relativeWorld = iconTransform is { } model
            ? model * Matrix4x4.CreateTranslation(-cameraPosition)
            : Matrix4x4.CreateRotationY(Yaw) * Matrix4x4.CreateTranslation(
                Position - cameraPosition + new Vector3(0f, _pose.FloorOffset, 0f));

        var constants = new Constants
        {
            World = relativeWorld,
            ViewProjection = relativeViewProjection
        };

        _context.InputAssembler.InputLayout = _layout;
        _context.InputAssembler.PrimitiveTopology =
            PrimitiveTopology.TriangleList;

        _context.VertexShader.Set(_vertex);
        _context.PixelShader.Set(_pixel);

        _context.VertexShader.SetConstantBuffer(0, _constants);
        _context.PixelShader.SetConstantBuffer(0, _constants);
        _context.PixelShader.SetSampler(0, _sampler);

        float MeshDistance(int index)
        {
            return Vector3.Transform(_meshes[index].Centre, relativeWorld).LengthSquared();
        }

        IEnumerable<int> orderedMeshes = Enumerable.Range(
            0,
            _meshes.Count
        );

        orderedMeshes = fading
            ? orderedMeshes.OrderByDescending(MeshDistance)
            : orderedMeshes
                .OrderBy(i => _asset.Meshes[i].Alpha)
                .ThenByDescending(i =>
                    _asset.Meshes[i].Alpha ? MeshDistance(i) : 0f
                );

        foreach (int i in orderedMeshes)
        {
            var mesh = _meshes[i];
            var source = _asset.Meshes[i];
            if (firstPerson &&
                !source.FirstPersonVisible &&
                source.Attachment?.Weapon == null)
            {
                continue;
            }
            var surface = source.Surface;

            constants.DiffuseColor = source.DiffuseColor;

            constants.ColourR = surface.ColourR;
            constants.ColourG = surface.ColourG;
            constants.ColourB = surface.ColourB;
            constants.ColourA = surface.ColourA;

            constants.PatternScaleShift = surface.PatternScaleShift;

            float patternMode = 0f;

            if (surface.UseIrisTint &&
                surface.DiffuseMaskPath is not null)
            {
                patternMode = 3f;
            }
            else if (surface.ColourMaskPath is not null &&
                     surface.DiffuseMaskPath is not null)
            {
                patternMode = surface.UseCamouflageBackground
                    ? 2f
                    : 1f;
            }

            constants.PatternOptions = new Vector4(
                surface.PatternRotation.X,
                surface.PatternRotation.Y,
                surface.ColourByUv2 ? 1f : 0f,
                patternMode);

            constants.OpacityScaleShift = surface.OpacityScaleShift;

            constants.SurfaceOptions = new Vector4(
                surface.UsesAlpha ? 1f : 0f,
                surface.AlphaCutoff,
                visibility,
                preview ? (source.Alpha ? 2f : 1f) : 0f
            );
            var xray = surface.XRay;
            bool xrayNormal = xray is { BumpPath.Length: > 0 };
            constants.NormalOptions = new Vector4(xrayNormal || surface.NormalPath != null ? 1 : 0, 0, exposure, 0);
            constants.XRayParameters = xray?.ShaderParameters(xrayNormal, xray.CorrectionPath.Length > 0) ?? Vector4.Zero;

            _context.UpdateSubresource(ref constants, _constants);
            _context.UpdateSubresource(_pose.Vertices[i], mesh.Vertices);

            _context.InputAssembler.SetVertexBuffers(
                0,
                new VertexBufferBinding(
                    mesh.Vertices,
                    Utilities.SizeOf<SkinnedVertex>(),
                    0
                )
            );

            _context.InputAssembler.SetIndexBuffer(
                mesh.Indices,
                Format.R32_UInt,
                0
            );

            _context.PixelShader.SetShaderResource(
                0,
                mesh.Texture.View
            );

            _context.PixelShader.SetShaderResource(
                1,
                mesh.DiffuseMask.View
            );

            _context.PixelShader.SetShaderResource(
                2,
                mesh.ColourMask.View
            );

            _context.PixelShader.SetShaderResource(
                3,
                mesh.OpacityMask.View
            );
            _context.PixelShader.SetShaderResource(4, mesh.Normal.View);
            _context.PixelShader.SetShaderResource(5, mesh.Correction.View);

            _context.Rasterizer.State = shadowRasterizer ?? (surface.DoubleSided
                ? _doubleSided
                : _rasterizer);

            bool transparent = shadowRasterizer == null && (source.Alpha || fading);

            _context.OutputMerger.SetDepthStencilState(
                transparent ? _transparentDepth : _depth
            );

            _context.OutputMerger.SetBlendState(
                transparent ? _alpha : null
            );

            if (shadowRasterizer == null && !preview)
            {
                _velocityColorMeshes[i] = relativeViewProjection;
            }

            _context.DrawIndexed(
                source.Indices.Length,
                0,
                0
            );
            FrameProfiler.Frame.Count(source.Indices.Length / 3);
        }

        for (int slot = 0; slot < 6; slot++)
        {
            _context.PixelShader.SetShaderResource(slot, null);
        }

        _context.OutputMerger.SetBlendState(null);
        _context.OutputMerger.SetDepthStencilState(null);
        _context.Rasterizer.State = null;
    }

    private float CalculateVisibility(
        Vector3 cameraPosition)
    {
        if (_locomotion == null)
        {
            return 1f;
        }

        Vector3 pivot = _locomotion.CameraAnchor +
                        new Vector3(
                            0f,
                            _locomotion.CameraHeight,
                            0f);

        float distance = Vector3.Distance(
            cameraPosition,
            pivot);

        float visibility = Math.Clamp(
            (distance - HideDistance) /
            (ShowDistance - HideDistance),
            0f,
            1f);

        return visibility *
               visibility *
               (3f - 2f * visibility);
    }

    public void Dispose()
    {
        DisposeVelocity();

        foreach (var mesh in _meshes)
        {
            mesh.Indices.Dispose();
            mesh.Vertices.Dispose();
        }

        _meshes.Clear();

        foreach (var texture in _textures.Values)
        {
            texture.Dispose();
        }

        _textures.Clear();

        _white?.Dispose();
        _alpha?.Dispose();
        _depth?.Dispose();
        _rasterizer?.Dispose();
        _sampler?.Dispose();
        _transparentDepth?.Dispose();
        _doubleSided?.Dispose();
        _constants?.Dispose();
        _layout?.Dispose();
        _pixel?.Dispose();
        _vertex?.Dispose();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Constants
    {
        public Matrix4x4 World;
        public Matrix4x4 ViewProjection;
        public Vector4 DiffuseColor;
        public Vector4 ColourR;
        public Vector4 ColourG;
        public Vector4 ColourB;
        public Vector4 ColourA;
        public Vector4 PatternScaleShift;
        public Vector4 PatternOptions;
        public Vector4 OpacityScaleShift;
        public Vector4 SurfaceOptions;
        public Vector4 NormalOptions;
        public Vector4 XRayParameters;
    }
}
